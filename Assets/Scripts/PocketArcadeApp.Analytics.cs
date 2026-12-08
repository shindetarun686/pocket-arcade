using System;
using UnityEngine;

namespace PocketArcade
{
    // Unity wiring for GA4 gameplay analytics (added 2026-12-03). Event logic,
    // duplicate protection and durations live in GameAnalyticsModels.cs; this
    // file only translates app navigation into tracker calls. Every hook is
    // observation-only: no gameplay, UI, scoring, reward or navigation change.
    //
    // Shared hooks: launcher tap (select_content), setup PLAY (game_start and
    // the first level_start), BackToLobby / ShowLobby / ShowLauncher
    // (game_exit), ShowHowToPlay / ShowHelp (tutorial_begin), ShowResult win,
    // ShowLevelPraise and the final LEVEL FAILED stage (level_end), and the
    // continue actions of those screens (next level_start).
    // Per-game hooks call the Analytics* methods below with their game id; a
    // call for a game that does not own the active session is ignored, so
    // capture tours, stale coroutines and older screens cannot leak events.
    public sealed partial class PocketArcadeApp
    {
        private string _analyticsPendingMode;
        private bool _analyticsAppPaused, _analyticsAppUnfocused;

        private static GameSessionTracker Analytics { get { return PocketArcadeAnalytics.Tracker; } }

        // Installs the Firebase sink in Android players built with the Firebase
        // SDK (PocketArcadeApp.Firebase.cs, POCKET_ARCADE_FIREBASE). Everywhere
        // else (Editor, WebGL, Windows, tests) this is a no-op and events go to
        // the discarding sink or a test's recording sink.
        partial void ConfigureFirebaseAnalytics();

        // ---- Shared navigation hooks ------------------------------------

        private static void AnalyticsSelectGame(string id) { Analytics.SelectContent(id); }

        private static void AnalyticsTutorial(string id) { if (id != null) Analytics.TutorialBegin(id); }

        // PLAY VS. BOT / PLAY VS. FRIEND; plain PLAY keeps the catalog default.
        private void AnalyticsChooseMode(string mode) { _analyticsPendingMode = mode; }

        // Opens a game screen inside a new analytics session. game_start is
        // logged before the screen builds; the first level_start after it, so
        // the level comes from the restored model.
        private void OpenGameWithAnalytics(PlayableGame game)
        {
            string mode = _analyticsPendingMode;
            _analyticsPendingMode = null;
            // Yatzy's solo setting turns PLAY VS. BOT into a one-player game.
            if (game.Id == "71_YAZY" && mode == AnalyticsModes.VsBot && SaveStore.GetInt(YatzySettingSolo, 0) != 0) mode = AnalyticsModes.Single;
            Analytics.StartGame(game.Id, AnalyticsDifficulties.ForTier(ReferenceDifficultyFor(game.Id)), mode, AnalyticsLevelFor(game.Id));
            HomeRememberPlay(game.Id);
            game.Open();
            if (Analytics.IsActive(game.Id)) Analytics.StartLevel(AnalyticsLevelFor(game.Id));
        }

        private static void AnalyticsExit(string reason) { Analytics.ExitGame(reason); }

        // ---- Shared result hooks -----------------------------------------

        private static void AnalyticsSharedLevelEnd(GameOutcome outcome)
        {
            if (Analytics.HasActiveSession) Analytics.EndLevel(outcome, null, null);
        }

        // Wraps a result screen's continue action (next level, play again):
        // once it has rebuilt the board, the next attempt starts. Actions that
        // leave the game close the session first, so nothing is logged then.
        private Action AnalyticsContinueAfter(Action action)
        {
            if (action == null) return null;
            return () =>
            {
                string id = Analytics.ActiveGameId;
                action();
                if (id != null) AnalyticsNextLevel(id);
            };
        }

        // ---- Per-game hooks ----------------------------------------------

        private void AnalyticsLevelEnd(string id, GameOutcome outcome, int? score = null, int? level = null)
        {
            if (Analytics.IsActive(id)) Analytics.EndLevel(outcome, score, level);
        }

        private void AnalyticsWin(string id, int? score = null, int? level = null) { AnalyticsLevelEnd(id, GameOutcome.Win, score, level); }
        private void AnalyticsLoss(string id, int? score = null, int? level = null) { AnalyticsLevelEnd(id, GameOutcome.Loss, score, level); }
        private void AnalyticsDraw(string id, int? score = null, int? level = null) { AnalyticsLevelEnd(id, GameOutcome.Draw, score, level); }

        // A new attempt after a finished one (next level, play again, new
        // deal). Ignored while an attempt is still in progress.
        private void AnalyticsNextLevel(string id, int? level = null)
        {
            if (Analytics.IsActive(id) && !Analytics.LevelActive)
            {
                Analytics.StartLevel(level ?? AnalyticsLevelFor(id));
                AdsOnBreak(); // the break between two attempts may show an interstitial
            }
        }

        // Player-confirmed restart of the current attempt.
        private void AnalyticsRestart(string id, int? level = null)
        {
            if (Analytics.IsActive(id)) Analytics.Restart(level ?? AnalyticsLevelFor(id));
        }

        // Call only when a hint was actually given (not when none was available).
        private void AnalyticsHint(string id) { if (Analytics.IsActive(id)) Analytics.HintUsed(); }

        // Latest score of the current attempt, used by level_end, post_score
        // and game_exit when the end hook itself has no score.
        private void AnalyticsScore(string id, int score) { if (Analytics.IsActive(id)) Analytics.ReportScore(score); }

        // ---- Levels --------------------------------------------------------

        // The level number each level-based game shows; null for games
        // without levels. Read after the game screen has restored its model.
        private int? AnalyticsLevelFor(string id)
        {
            var info = GameAnalyticsCatalog.Find(id);
            if (info == null || !info.HasLevels) return null;
            try
            {
                int level = AnalyticsGameLevel(id);
                return level > 0 ? (int?)level : null;
            }
            catch (Exception) { return null; }
        }

        private int AnalyticsGameLevel(string id)
        {
            switch (id)
            {
                // Sort games: Level(id) is the highest level across tiers;
                // the screen shows the current tier track's level.
                case "99_WATERSORT":
                case "118_RINGSORT":
                {
                    int tier = Mathf.Clamp(SaveStore.GetInt("sortdiff." + id, 0), 0, 4);
                    ColorSortBoard sort = id == "118_RINGSORT" ? (ColorSortBoard)_nutsSortBoard : _waterSortBoard;
                    return sort != null && sort.Level > 0 ? sort.Level - SortDifficultyOffsets[tier] : Level(SortTrack(id, tier));
                }
                case "152_MATCHINGNUMBERS": return _matchingRef != null ? _matchingRef.Stage : Level(id);
                // Word Finder keeps its level in its own per-tier save model.
                case "75_WORDFINDER": return _wordFinderRef != null ? _wordFinderRef.Level : 0;
                default: return Level(id);
            }
        }

        // ---- Application lifecycle -----------------------------------------

        // Session and level durations count only time in the foreground:
        // Android pause, focus loss and a hidden or unfocused browser tab
        // (WebGL reports focus, not pause) all stop the clocks.
        private void AnalyticsApplicationPause(bool paused) { _analyticsAppPaused = paused; AnalyticsSyncPause(); }

        private void OnApplicationFocus(bool focused) { _analyticsAppUnfocused = !focused; AnalyticsSyncPause(); }

        private void AnalyticsSyncPause() { Analytics.SetPaused(_analyticsAppPaused || _analyticsAppUnfocused); }
    }
}
