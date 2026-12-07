$ErrorActionPreference = 'Stop'
# Compiles the Firebase-independent analytics core (GameAnalyticsModels.cs and
# FirebaseAnalyticsSink.cs) with Windows PowerShell's C# 5 compiler and checks
# it with the Recording analytics sink and a manual clock: event order,
# required parameters, win / loss / draw / restart / hint / exit, duplicate
# protection (multi-stage failure, multi-round matches, repeated callbacks),
# pause-aware durations, session identifiers, the 60-game catalog against
# PocketArcadeApp.Catalog.cs and the original GameInfo flags, and the
# Firebase parameter normalisation and queue. No Unity or Firebase is used.
$projectRoot = Split-Path $PSScriptRoot -Parent
$scripts = Join-Path $projectRoot 'Assets\Scripts'
$usings = New-Object 'System.Collections.Generic.SortedSet[string]'
$bodies = @()
foreach ($name in @('GameAnalyticsModels.cs', 'FirebaseAnalyticsSink.cs')) {
    $text = Get-Content -Raw -LiteralPath (Join-Path $scripts $name)
    foreach ($match in [regex]::Matches($text, '(?m)^using [A-Za-z0-9_.]+;\s*$')) { [void]$usings.Add($match.Value.Trim()) }
    $bodies += [regex]::Replace($text, '(?m)^using [A-Za-z0-9_.]+;\s*$', '')
}
$source = (@($usings) -join "`n") + "`n" + ($bodies -join "`n")

# Executable catalog (ids and stored titles) and the original GameInfo flags.
$catalogText = Get-Content -Raw -LiteralPath (Join-Path $scripts 'PocketArcadeApp.Catalog.cs')
$entries = [regex]::Matches($catalogText, 'new PlayableGame\("([^"]+)",\s*"([^"]+)"')
$catalogIds = @($entries | ForEach-Object { $_.Groups[1].Value })
$catalogTitles = @($entries | ForEach-Object { $_.Groups[2].Value })
$original = Get-Content -Raw -LiteralPath (Join-Path $projectRoot '..\analysis-input\reference\resources\catalog-gameinfo-config.json') | ConvertFrom-Json
$multiplayerIds = @(); $levelBasedIds = @()
foreach ($game in $original.games) {
    $d = $game.static_declarations
    if ($d.includeInRelease -ne 1) { continue }
    if ($d.isTwoPlayer -eq 1 -or $d.isFourPlayer -eq 1) { $multiplayerIds += $d.id }
    if ($d.isLevelBased -eq 1) { $levelBasedIds += $d.id }
}

$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    public sealed class ThrowingSink : IAnalyticsSink
    {
        public int Calls;
        public void LogEvent(string name, IDictionary<string, object> parameters) { Calls++; throw new InvalidOperationException("sink failure"); }
    }

    public static class AnalyticsChecks
    {
        public static int Assertions, EventsChecked, GamesChecked;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static readonly string[] SessionKeys = { "game_id", "game_name", "game_category", "difficulty", "mode", "game_session_id" };

        static GameSessionTracker NewTracker(out RecordingAnalyticsSink sink, out ManualAnalyticsClock clock)
        {
            sink = new RecordingAnalyticsSink(); clock = new ManualAnalyticsClock();
            return new GameSessionTracker(sink, clock, "test");
        }

        static string Join(string[] names) { return string.Join(",", names); }

        static void Sequence(RecordingAnalyticsSink sink, string expected, string context)
        {
            Check(Join(sink.Names()) == expected, context + ": expected " + expected + " but got " + Join(sink.Names()));
        }

        // Required parameters per event, plus GA4 / Firebase collection limits.
        static void RequireValid(AnalyticsEvent e, GameAnalyticsInfo game)
        {
            EventsChecked++;
            Check(Array.IndexOf(AnalyticsEventNames.All, e.Name) >= 0, "Unexpected event: " + e.Name);
            Check(FirebaseAnalyticsSink.IsValidName(e.Name), "Invalid event name: " + e.Name);
            Check(e.Parameters.Count <= FirebaseAnalyticsSink.MaxParameters, "Too many parameters: " + e);
            foreach (var pair in e.Parameters)
            {
                Check(FirebaseAnalyticsSink.IsValidName(pair.Key), "Invalid parameter name " + pair.Key + " in " + e.Name);
                Check(pair.Value != null, "Null parameter " + pair.Key + " in " + e.Name);
                var text = pair.Value as string;
                if (text != null) Check(text.Length > 0 && text.Length <= FirebaseAnalyticsSink.MaxStringValueLength, "Bad string value " + pair.Key + " in " + e);
            }
            Check(e.GetString("game_id") == game.Id, "game_id mismatch in " + e);
            Check(e.GetString("game_name") == game.Name, "game_name mismatch in " + e);
            Check(e.GetString("game_category") == game.Category, "game_category mismatch in " + e);
            bool session = e.Name != AnalyticsEventNames.SelectContent && e.Name != AnalyticsEventNames.TutorialBegin;
            if (e.Name == AnalyticsEventNames.SelectContent)
            {
                Check(e.GetString("content_type") == "game" && e.GetString("item_id") == game.Id, "select_content needs content_type/item_id: " + e);
                Check(!e.Has("game_session_id"), "select_content must not carry a session: " + e);
            }
            if (!session) return;
            foreach (var key in SessionKeys) Check(e.Has(key) && e.GetString(key).Length > 0, "Missing " + key + " in " + e);
            Check(Array.IndexOf(AnalyticsDifficulties.Names, e.GetString("difficulty")) >= 0, "Unknown difficulty in " + e);
            string mode = e.GetString("mode");
            Check(mode == AnalyticsModes.Single || mode == AnalyticsModes.VsBot || mode == AnalyticsModes.VsFriend, "Unknown mode in " + e);
            Check(e.Has("level") == game.HasLevels, "level presence must follow HasLevels for " + game.Id + ": " + e);
            if (e.Has("level")) Check(e.GetLong("level", 0) >= 1, "Level must be positive: " + e);
            if (e.Name == AnalyticsEventNames.LevelEnd)
            {
                Check(e.GetBool("success").HasValue, "level_end needs success: " + e);
                string outcome = e.GetString("outcome");
                Check(outcome == "win" || outcome == "loss" || outcome == "draw", "level_end needs outcome: " + e);
                Check(e.GetBool("success").Value == (outcome == "win"), "success must equal outcome win: " + e);
                Check(e.Has("duration_seconds") && e.GetLong("duration_seconds", -1) >= 0, "level_end needs duration: " + e);
            }
            if (e.Name == AnalyticsEventNames.PostScore) Check(e.Has("score"), "post_score needs score: " + e);
            if (e.Name == AnalyticsEventNames.GameRestart) Check(e.GetLong("duration_seconds", -1) >= 0, "game_restart needs duration: " + e);
            if (e.Name == AnalyticsEventNames.GameExit)
                Check(e.GetLong("duration_seconds", -1) >= 0 && e.Has("exit_reason"), "game_exit needs duration and exit_reason: " + e);
            if (e.Name == AnalyticsEventNames.GamePlayTime)
            {
                long seconds = e.GetLong("duration_seconds", -1);
                Check(seconds >= 0 && e.Get("duration_minutes") is double, "game_play_time needs duration_seconds and duration_minutes: " + e);
                Check(Math.Abs((double)e.Get("duration_minutes") - Math.Round(seconds / 60.0, 2, MidpointRounding.AwayFromZero)) < 1e-9, "duration_minutes must match duration_seconds: " + e);
                string outcome = e.GetString("outcome");
                Check(outcome == "win" || outcome == "loss" || outcome == "draw" || outcome == "exit", "game_play_time outcome: " + e);
                Check(!e.Has("success") && !e.Has("exit_reason"), "game_play_time carries outcome only: " + e);
            }
            else Check(!e.Has("duration_minutes"), "Only game_play_time carries minutes: " + e);
            if (e.Name != AnalyticsEventNames.LevelEnd && e.Name != AnalyticsEventNames.GameExit && e.Name != AnalyticsEventNames.GameRestart && e.Name != AnalyticsEventNames.GamePlayTime)
                Check(!e.Has("duration_seconds"), "Only level_end / game_restart / game_play_time / game_exit carry durations: " + e);
        }

        static void CatalogChecks(string[] ids, string[] titles, string[] multiplayer, string[] levelBased)
        {
            Check(ids.Length == 60 && titles.Length == 60, "PocketArcadeApp.Catalog.cs must register 60 games, found " + ids.Length);
            Check(GameAnalyticsCatalog.All.Count == 60, "Analytics catalog must map 60 games.");
            var seen = new HashSet<string>();
            var categories = new Dictionary<string, int>();
            foreach (var game in GameAnalyticsCatalog.All)
            {
                Check(seen.Add(game.Id), "Duplicate analytics id: " + game.Id);
                int index = Array.IndexOf(ids, game.Id);
                Check(index >= 0, "Analytics game missing from the executable catalog: " + game.Id);
                Check(titles[index] == game.Name, "game_name must be the catalog title for " + game.Id);
                Check(Array.IndexOf(GameAnalyticsCatalog.Categories, game.Category) >= 0, "Unknown category for " + game.Id);
                Check(GameAnalyticsCatalog.Find(game.Id) == game, "Find failed: " + game.Id);
                bool duel = Array.IndexOf(multiplayer, game.Id) >= 0;
                Check(game.DefaultMode == (duel ? AnalyticsModes.VsBot : AnalyticsModes.Single), "Default mode must follow the original two/four-player flag: " + game.Id);
                if (Array.IndexOf(levelBased, game.Id) >= 0) Check(game.HasLevels, "Original level-based game must report levels: " + game.Id);
                if (duel) Check(!game.HasLevels, "Duels report matches, not levels: " + game.Id);
                int count; categories.TryGetValue(game.Category, out count); categories[game.Category] = count + 1;
            }
            foreach (var id in ids) Check(GameAnalyticsCatalog.Find(id) != null, "Executable game without analytics mapping: " + id);
            foreach (var category in GameAnalyticsCatalog.Categories) Check(categories.ContainsKey(category), "Empty category: " + category);
            // Taxonomy spot checks (one or more per category).
            string[,] expected = {
                { "59_SUDOKU", "puzzle" }, { "99_WATERSORT", "puzzle" }, { "81_CHESSPUZZLE", "puzzle" },
                { "73_2048", "number" }, { "111_NUMBERSUMS", "number" }, { "62_BLOCKPUZZLE", "block" }, { "95_WATERMELON", "block" },
                { "66_CHESS2", "board" }, { "71_YAZY", "board" }, { "84_BATTLESHIP", "board" }, { "98_HEARTS", "card" }, { "58_SOLITAIRE", "card" },
                { "74_WORDLE", "word" }, { "75_WORDFINDER", "word" }, { "79_SNAKE2", "arcade" }, { "128_ANIMALTOWER", "arcade" },
                { "3_POOL", "sports" }, { "1_PINGPONG", "sports" }, { "49_MEMORY", "memory" }, { "78_SIMON", "memory" } };
            for (int i = 0; i < expected.GetLength(0); i++)
                Check(GameAnalyticsCatalog.Find(expected[i, 0]).Category == expected[i, 1], "Category spot check failed: " + expected[i, 0]);
            Check(GameAnalyticsCatalog.Find(null) == null && GameAnalyticsCatalog.Find("NOPE") == null, "Unknown ids must not resolve.");
        }

        static void OrderingAndWin()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("118_RINGSORT");
            Check(t.SelectContent(game.Id) && t.TutorialBegin(game.Id), "Menu events failed.");
            Check(t.StartGame(game.Id, "hard", null, 7) && t.StartLevel(7), "Start failed.");
            clock.Advance(12.4); Check(t.HintUsed(), "Hint failed.");
            clock.Advance(3); Check(t.EndLevel(GameOutcome.Win, null, null), "Win failed.");
            Check(t.StartLevel(8), "Next level failed.");
            clock.Advance(5); Check(t.ExitGame("back"), "Exit failed.");
            Sequence(sink, "select_content,tutorial_begin,game_start,level_start,hint_used,level_end,level_start,game_play_time,game_exit", "Win order");
            foreach (var e in sink.Events) RequireValid(e, game);
            var start = sink.Last("game_start");
            Check(start.GetString("difficulty") == "hard" && start.GetString("mode") == "single" && start.GetLong("level", 0) == 7, "game_start parameters: " + start);
            var end = sink.Named("level_end")[0];
            Check(end.GetBool("success") == true && end.GetString("outcome") == "win" && end.GetLong("duration_seconds", -1) == 15 && end.GetLong("level", 0) == 7, "Win level_end: " + end);
            Check(sink.Named("level_start")[1].GetLong("level", 0) == 8, "Next level number.");
            var exit = sink.Last("game_exit");
            Check(exit.GetLong("duration_seconds", -1) == 20 && exit.GetString("exit_reason") == "back" && exit.GetLong("level", 0) == 8, "game_exit: " + exit);
            Check(sink.Count("post_score") == 0, "No post_score without a score.");
            string sessionId = start.GetString("game_session_id");
            foreach (var e in sink.Events)
                if (e.Name != "select_content" && e.Name != "tutorial_begin") Check(e.GetString("game_session_id") == sessionId, "One session id per session.");
            Check(!t.HasActiveSession && !t.LevelActive && t.ActiveGameId == null, "Session must close on exit.");
        }

        static void LossWithScore()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("73_2048");
            t.StartGame(game.Id, "medium", null, 3); t.StartLevel(null);
            t.ReportScore(800); clock.Advance(40); t.ReportScore(1200);
            Check(t.EndLevel(GameOutcome.Loss, 1500, null), "Loss failed.");
            Sequence(sink, "game_start,level_start,level_end,post_score", "Loss order");
            foreach (var e in sink.Events) RequireValid(e, game);
            var end = sink.Last("level_end");
            Check(end.GetBool("success") == false && end.GetString("outcome") == "loss" && end.GetLong("score", 0) == 1500 && end.GetLong("duration_seconds", -1) == 40, "Loss level_end: " + end);
            Check(!end.Has("level") && !sink.Last("game_start").Has("level"), "Games without levels never send level.");
            Check(sink.Last("post_score").GetLong("score", 0) == 1500, "post_score carries the final score.");
            // Score reported during play is used when the end hook has none.
            t.StartLevel(null); t.ReportScore(64); t.EndLevel(GameOutcome.Loss, null, null);
            Check(sink.Last("level_end").GetLong("score", 0) == 64 && sink.Last("post_score").GetLong("score", 0) == 64, "Running score used at level end.");
            // A new attempt starts without the previous score.
            t.StartLevel(null);
            Check(!sink.Last("level_start").Has("score"), "level_start must not inherit the previous score.");
            t.EndLevel(GameOutcome.Loss, null, null);
            Check(!sink.Last("level_end").Has("score") && sink.Count("post_score") == 2, "No score, no post_score.");
            t.ExitGame("menu");
            Check(sink.Last("game_exit").GetString("exit_reason") == "menu", "Exit reason passes through.");
        }

        static void DrawAndModes()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("4_TRIS");
            t.SelectContent(game.Id);
            t.StartGame(game.Id, "medium", AnalyticsModes.VsFriend, null); t.StartLevel(null);
            clock.Advance(9); t.EndLevel(GameOutcome.Draw, null, null);
            t.StartLevel(null); clock.Advance(6); t.EndLevel(GameOutcome.Win, null, null);
            t.ExitGame("back");
            Sequence(sink, "select_content,game_start,level_start,level_end,level_start,level_end,game_play_time,game_exit", "Draw order");
            foreach (var e in sink.Events) RequireValid(e, game);
            var draw = sink.Named("level_end")[0];
            Check(draw.GetBool("success") == false && draw.GetString("outcome") == "draw" && draw.GetLong("duration_seconds", -1) == 9, "Draw: " + draw);
            Check(draw.GetString("mode") == "vs_friend", "Chosen mode is reported.");
            Check(sink.Named("level_end")[1].GetString("outcome") == "win", "Rematch win.");
            // Duels default to a bot opponent when the setup has only PLAY.
            t.StartGame("98_HEARTS", "easy", null, null);
            Check(t.ActiveMode == AnalyticsModes.VsBot, "Hearts defaults to vs_bot.");
            t.StartGame("59_SUDOKU", "", "", null);
            Check(t.ActiveMode == AnalyticsModes.Single && t.ActiveDifficulty == "easy", "Empty mode/difficulty fall back to defaults.");
            Check(sink.Last("game_exit").GetString("exit_reason") == "replaced" && sink.Last("game_exit").GetString("game_id") == "98_HEARTS", "Replaced session is closed.");
        }

        static void RestartAndHint()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("158_SHIKAKU");
            t.StartGame(game.Id, "extra_hard", null, 3); t.StartLevel(3);
            clock.Advance(4); t.HintUsed(); t.HintUsed();
            clock.Advance(2); Check(t.Restart(3), "Restart failed.");
            clock.Advance(7); t.EndLevel(GameOutcome.Win, null, null);
            Check(t.Restart(4), "Restart after a finished level failed.");
            t.ExitGame("back");
            Sequence(sink, "game_start,level_start,hint_used,hint_used,game_restart,level_start,level_end,game_restart,level_start,game_play_time,game_exit", "Restart order");
            foreach (var e in sink.Events) RequireValid(e, game);
            var restart = sink.Named("game_restart")[0];
            Check(restart.GetLong("duration_seconds", -1) == 6 && restart.GetLong("level", 0) == 3, "Restart reports the abandoned attempt: " + restart);
            Check(sink.Last("level_end").GetLong("duration_seconds", -1) == 7, "The level timer restarts with the attempt.");
            Check(sink.Named("game_restart")[1].GetLong("duration_seconds", -1) == 0, "Restart after an ended level has no running attempt.");
            Check(sink.Named("level_start")[2].GetLong("level", 0) == 4, "Restart may move to the level shown afterwards.");
            Check(sink.Named("hint_used")[0].GetLong("level", 0) == 3 && sink.Count("hint_used") == 2, "Each provided hint is counted.");
        }

        static void DuplicatePrevention()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("62_BLOCKPUZZLE");
            t.StartGame(game.Id, "easy", null, null);
            Check(t.StartLevel(null) && !t.StartLevel(null), "A second level_start during an attempt must be ignored.");
            Check(t.EndLevel(GameOutcome.Loss, 300, null), "First end counts.");
            Check(!t.EndLevel(GameOutcome.Loss, 300, null) && !t.EndLevel(GameOutcome.Win, 999, null), "Repeated ends (game-over coroutine, shared screen) must be ignored.");
            Check(sink.Count("level_end") == 1 && sink.Count("post_score") == 1, "Exactly one level_end and post_score.");
            Check(sink.Last("level_end").GetString("outcome") == "loss" && sink.Last("level_end").GetLong("score", 0) == 300, "The first, precise outcome wins.");
            Check(t.ExitGame("back") && !t.ExitGame("back") && !t.ExitGame("menu"), "game_exit only once (BackToLobby then ShowLauncher).");
            Check(sink.Count("game_exit") == 1, "Exactly one game_exit.");
            Check(!t.HintUsed() && !t.Restart(null) && !t.StartLevel(null) && !t.EndLevel(GameOutcome.Win, null, null), "No session events after exit.");
            Check(sink.Events.Count == 6, "No stray events: " + Join(sink.Names()));
        }

        // Shared LEVEL FAILED flow: offer (SAVE ME / NO THANKS), then final.
        static void MultiStageFailure()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("111_NUMBERSUMS");
            t.StartGame(game.Id, "easy", null, 12); t.StartLevel(12);
            // First failure: offer stage only, player takes SAVE ME -> same attempt continues.
            clock.Advance(30);
            Check(t.LevelActive && sink.Count("level_end") == 0, "The offer stage does not end the attempt.");
            // Second failure: NO THANKS -> final stage ends the attempt once,
            // even if the final screen is rebuilt or Back repeats it.
            clock.Advance(10);
            Check(t.EndLevel(GameOutcome.Loss, null, null), "Final stage ends the attempt.");
            Check(!t.EndLevel(GameOutcome.Loss, null, null), "A repeated final stage is ignored.");
            // PLAY AGAIN: the wrapped continue action starts the next attempt.
            Check(t.StartLevel(12), "Play again starts a new attempt.");
            t.ExitGame("back");
            Sequence(sink, "game_start,level_start,level_end,level_start,game_play_time,game_exit", "Multi-stage failure");
            foreach (var e in sink.Events) RequireValid(e, game);
            Check(sink.Last("level_end").GetLong("duration_seconds", -1) == 40, "SAVE ME keeps the attempt clock.");
        }

        // Rounds, hands and legs inside one match end the attempt only once.
        static void MultiRound()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("107_DOMINO");
            t.StartGame(game.Id, "hard", null, null); t.StartLevel(null);
            int[] roundScores = { 35, 70, 105, 150 };
            foreach (int score in roundScores) { clock.Advance(60); t.ReportScore(score); }
            Check(sink.Count("level_end") == 0, "Rounds are not levels.");
            t.EndLevel(GameOutcome.Win, 150, null);
            t.EndLevel(GameOutcome.Win, 150, null);
            Check(sink.Count("level_end") == 1 && sink.Count("post_score") == 1, "One result per match.");
            var end = sink.Last("level_end");
            Check(end.GetLong("score", 0) == 150 && end.GetLong("duration_seconds", -1) == 240 && end.GetString("mode") == "vs_bot", "Match result: " + end);
            foreach (var e in sink.Events) RequireValid(e, game);
        }

        static void PauseDurations()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("80_MINESWEEPER");
            t.StartGame(game.Id, "easy", null, null); t.StartLevel(null);
            clock.Advance(10);
            t.SetPaused(true); clock.Advance(100); t.SetPaused(true); clock.Advance(50);
            Check(t.IsPaused, "Pause state.");
            Check(Math.Abs(t.SessionSeconds - 10) < 1e-9 && Math.Abs(t.LevelSeconds - 10) < 1e-9, "Paused time must not count.");
            t.SetPaused(false); t.SetPaused(false); clock.Advance(5);
            t.EndLevel(GameOutcome.Win, null, null);
            Check(sink.Last("level_end").GetLong("duration_seconds", -1) == 15, "Level duration excludes the pause.");
            clock.Advance(2); t.ExitGame("back");
            Check(sink.Last("game_exit").GetLong("duration_seconds", -1) == 17, "Session duration excludes the pause.");
            // A session that starts while the app is paused counts only after resume.
            t.SetPaused(true);
            t.StartGame(game.Id, "easy", null, null); t.StartLevel(null);
            clock.Advance(30); t.SetPaused(false); clock.Advance(4);
            t.Restart(null);
            Check(sink.Last("game_restart").GetLong("duration_seconds", -1) == 4, "Restart duration excludes the pause.");
            clock.Advance(3.6); t.ExitGame("app_quit");
            Check(sink.Last("game_exit").GetLong("duration_seconds", -1) == 8, "Durations round to whole seconds (7.6 -> 8).");
            // Pauses with no session have no effect.
            t.SetPaused(true); clock.Advance(1000); t.SetPaused(false);
            t.StartGame(game.Id, "easy", null, null); clock.Advance(1); t.ExitGame("back");
            Check(sink.Last("game_exit").GetLong("duration_seconds", -1) == 1, "Idle pauses do not leak into the next session.");
            var timer = new ActiveTimer(); timer.Start(0, false); timer.Pause(5); timer.Pause(9); timer.Resume(20); timer.Resume(25);
            Check(Math.Abs(timer.Elapsed(30) - 15) < 1e-9, "ActiveTimer pause/resume idempotence.");
        }

        static void SessionIdentifiers()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var ids = new HashSet<string>();
            for (int i = 0; i < 5; i++)
            {
                t.StartGame("44_CONNECT4", "easy", null, null);
                Check(ids.Add(t.ActiveSessionId), "Session ids must be unique.");
                Check(t.ActiveSessionId == "test-" + (i + 1), "Session ids are tracker-owned counters: " + t.ActiveSessionId);
                t.ExitGame("back");
            }
            var a = new GameSessionTracker(new RecordingAnalyticsSink(), new ManualAnalyticsClock());
            var b = new GameSessionTracker(new RecordingAnalyticsSink(), new ManualAnalyticsClock());
            a.StartGame("4_TRIS", "easy", null, null); b.StartGame("4_TRIS", "easy", null, null);
            Check(a.ActiveSessionId != b.ActiveSessionId, "Default prefixes differ per tracker (app launch).");
        }

        static void InactiveAndUnknown()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            Check(!t.StartGame("NOPE", "easy", null, null) && !t.SelectContent("NOPE") && !t.TutorialBegin(null) && !t.SelectContent(null), "Unknown games are ignored.");
            Check(!t.StartLevel(1) && !t.EndLevel(GameOutcome.Win, 1, 1) && !t.Restart(1) && !t.HintUsed() && !t.ExitGame("back"), "No session, no events.");
            t.ReportScore(5);
            Check(sink.Events.Count == 0 && t.CurrentScore == null, "Nothing recorded without a session.");
            t.StartGame("59_SUDOKU", "easy", null, 9);
            Check(!sink.Last("game_start").Has("level") && t.CurrentLevel == null, "Level is ignored for games without levels.");
            Check(t.IsActive("59_SUDOKU") && !t.IsActive("73_2048"), "IsActive guards other games' hooks.");
            t.TutorialBegin("59_SUDOKU");
            Check(sink.Last("tutorial_begin").Has("game_session_id") && sink.Last("tutorial_begin").GetString("difficulty") == "easy", "In-game tutorial carries the session.");
            t.TutorialBegin("73_2048");
            Check(!sink.Last("tutorial_begin").Has("game_session_id"), "Another game's tutorial does not borrow the session.");
            // A failing sink never breaks the tracker.
            var throwing = new ThrowingSink();
            var safe = new GameSessionTracker(throwing, new ManualAnalyticsClock(), "x");
            Check(safe.StartGame("4_TRIS", "easy", null, null) && safe.StartLevel(null) && safe.EndLevel(GameOutcome.Win, null, null) && safe.ExitGame("back"), "Tracker survives sink failures.");
            Check(throwing.Calls == 5 && !safe.HasActiveSession, "State advances even when the sink throws.");
        }

        // Every catalog game: full lifecycle with win, loss, draw, restart, hint, exit.
        static void AllGames()
        {
            int tier = 0;
            foreach (var game in GameAnalyticsCatalog.All)
            {
                RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
                var t = NewTracker(out sink, out clock);
                int? level = game.HasLevels ? (int?)(tier + 1) : null;
                string difficulty = AnalyticsDifficulties.ForTier(tier++ % 5);
                Check(t.SelectContent(game.Id), "select_content " + game.Id);
                Check(t.TutorialBegin(game.Id), "tutorial_begin " + game.Id);
                Check(t.StartGame(game.Id, difficulty, null, level), "game_start " + game.Id);
                Check(t.StartLevel(level), "level_start " + game.Id);
                clock.Advance(3); Check(t.HintUsed(), "hint " + game.Id);
                Check(t.EndLevel(GameOutcome.Win, 10, null), "win " + game.Id);
                Check(!t.EndLevel(GameOutcome.Win, 10, null), "duplicate win " + game.Id);
                Check(t.StartLevel(level.HasValue ? level + 1 : null), "next " + game.Id);
                clock.Advance(2); Check(t.Restart(null), "restart " + game.Id);
                Check(t.EndLevel(GameOutcome.Loss, null, null), "loss " + game.Id);
                Check(t.StartLevel(null), "play again " + game.Id);
                Check(t.EndLevel(GameOutcome.Draw, 4, null), "draw " + game.Id);
                Check(t.ExitGame("back") && !t.ExitGame("menu"), "exit " + game.Id);
                // The restarted attempt has no score, so its loss has no post_score.
                Sequence(sink, "select_content,tutorial_begin,game_start,level_start,hint_used,level_end,post_score,level_start,game_restart,level_start,level_end,level_start,level_end,post_score,game_play_time,game_exit", "Lifecycle " + game.Id);
                foreach (var e in sink.Events)
                {
                    RequireValid(e, game);
                    if (e.Has("game_session_id")) Check(e.GetString("mode") == game.DefaultMode && e.GetString("difficulty") == difficulty, "Session context " + game.Id);
                }
                var ends = sink.Named("level_end");
                Check(ends[0].GetString("outcome") == "win" && ends[1].GetString("outcome") == "loss" && ends[2].GetString("outcome") == "draw", "Outcomes " + game.Id);
                if (game.HasLevels)
                    Check(ends[0].GetLong("level", 0) == level.Value && ends[1].GetLong("level", 0) == level.Value + 1, "Level numbers " + game.Id);
                Check(sink.Last("game_exit").GetLong("duration_seconds", -1) == 5, "Session duration " + game.Id);
                // One game_play_time per session: all three attempts and the
                // restart counted once; the final attempt was a draw.
                PlayTimeIs(sink, 5, "draw", "Play time " + game.Id);
                var gamePlay = sink.Last("game_play_time");
                Check(gamePlay.GetString("difficulty") == difficulty && gamePlay.GetString("mode") == game.DefaultMode, "Play time context " + game.Id);
                // Per outcome: a restarted attempt (7 s kept), background time
                // (excluded), and launcher time after the exit (excluded) = 15 s.
                foreach (string expected in new[] { "win", "loss", "draw", "exit" })
                {
                    sink.Clear();
                    t.StartGame(game.Id, difficulty, null, level); t.StartLevel(level);
                    clock.Advance(7); t.Restart(level);
                    clock.Advance(4); t.SetPaused(true); clock.Advance(120); t.SetPaused(false); clock.Advance(3);
                    if (expected == "win") t.EndLevel(GameOutcome.Win, null, null);
                    else if (expected == "loss") t.EndLevel(GameOutcome.Loss, null, null);
                    else if (expected == "draw") t.EndLevel(GameOutcome.Draw, null, null);
                    clock.Advance(1); t.ExitGame("back"); clock.Advance(30);
                    PlayTimeIs(sink, 15, expected, "Play time " + expected + " " + game.Id);
                    if (expected != "exit") Check(sink.Last("level_end").GetLong("duration_seconds", -1) == 7, "level_end keeps per-attempt time " + game.Id);
                }
                GamesChecked++;
            }
            Check(GamesChecked == 60, "All 60 games checked.");
        }

        static void FirebaseSinkChecks()
        {
            Check(FirebaseAnalyticsSink.IsValidName("level_end") && FirebaseAnalyticsSink.IsValidName("a") && FirebaseAnalyticsSink.IsValidName(new string('a', 40)), "Valid names.");
            Check(!FirebaseAnalyticsSink.IsValidName(null) && !FirebaseAnalyticsSink.IsValidName("") && !FirebaseAnalyticsSink.IsValidName(new string('a', 41)), "Length rules.");
            Check(!FirebaseAnalyticsSink.IsValidName("1level") && !FirebaseAnalyticsSink.IsValidName("level-end") && !FirebaseAnalyticsSink.IsValidName("_x") && !FirebaseAnalyticsSink.IsValidName("lével"), "Character rules.");
            Check(!FirebaseAnalyticsSink.IsValidName("firebase_x") && !FirebaseAnalyticsSink.IsValidName("google_x") && !FirebaseAnalyticsSink.IsValidName("ga_x"), "Reserved prefixes.");
            var raw = new Dictionary<string, object>();
            raw["success"] = true; raw["fail"] = false; raw["level"] = 7; raw["score"] = 9000000000L; raw["ratio"] = 1.5f;
            raw["name"] = new string('x', 150); raw["empty"] = null; raw["bad-key"] = "v"; raw["nan"] = double.NaN; raw["outcome"] = GameOutcome.Draw;
            var normalized = FirebaseAnalyticsSink.Normalize(raw);
            var map = new Dictionary<string, object>();
            foreach (var pair in normalized) map[pair.Key] = pair.Value;
            Check(map["success"] is long && (long)map["success"] == 1 && (long)map["fail"] == 0, "Booleans become 1/0 longs.");
            Check(map["level"] is long && (long)map["level"] == 7 && (long)map["score"] == 9000000000L, "Integers become longs.");
            Check(map["ratio"] is double && Math.Abs((double)map["ratio"] - 1.5) < 1e-9, "Reals become doubles.");
            Check(((string)map["name"]).Length == 100, "Strings are cut to 100 characters.");
            Check((string)map["outcome"] == "Draw", "Enums become strings.");
            Check(!map.ContainsKey("empty") && !map.ContainsKey("bad-key") && !map.ContainsKey("nan"), "Nulls, invalid names and NaN are dropped.");
            for (int i = 1; i < normalized.Count; i++) Check(string.CompareOrdinal(normalized[i - 1].Key, normalized[i].Key) < 0, "Deterministic order.");
            var many = new Dictionary<string, object>();
            for (int i = 0; i < 40; i++) many["p" + i.ToString("00", CultureInfo.InvariantCulture)] = i;
            Check(FirebaseAnalyticsSink.Normalize(many).Count == 25 && FirebaseAnalyticsSink.Normalize(null).Count == 0, "At most 25 parameters.");

            // Queue before Firebase is ready, flush in order on Attach.
            var sink = new FirebaseAnalyticsSink(3);
            var delivered = new List<string>();
            var deliveredParameters = new List<IList<KeyValuePair<string, object>>>();
            for (int i = 0; i < 5; i++) sink.LogEvent("e" + i, null);
            sink.LogEvent("bad name", null);
            Check(sink.PendingCount == 3 && sink.DroppedCount == 2 && sink.RejectedCount == 1 && !sink.IsAttached, "Bounded queue drops the oldest.");
            sink.Attach(delegate (string name, IList<KeyValuePair<string, object>> p) { delivered.Add(name); deliveredParameters.Add(p); });
            Check(Join(delivered.ToArray()) == "e2,e3,e4" && sink.PendingCount == 0, "Queued events flush in order: " + Join(delivered.ToArray()));
            sink.LogEvent("e5", null);
            Check(delivered.Count == 4 && delivered[3] == "e5", "Attached sink dispatches immediately.");
            sink.Detach(); sink.LogEvent("e6", null);
            Check(sink.PendingCount == 1 && delivered.Count == 4, "Detached sink queues again.");
            var failing = new FirebaseAnalyticsSink();
            failing.Attach(delegate (string name, IList<KeyValuePair<string, object>> p) { throw new InvalidOperationException("dispatch"); });
            failing.LogEvent("level_end", null);
            Check(failing.PendingCount == 0, "Dispatcher failures never reach gameplay.");
            var none = new FirebaseAnalyticsSink(0); none.LogEvent("x", null);
            Check(none.DroppedCount == 1 && none.PendingCount == 0, "Zero queue drops.");

            // Tracker -> Firebase sink end to end: only string, long and double values.
            var firebase = new FirebaseAnalyticsSink();
            var clock = new ManualAnalyticsClock();
            var t = new GameSessionTracker(firebase, clock, "fb");
            t.SelectContent("141_ARROWS"); t.StartGame("141_ARROWS", "hard", null, 4); t.StartLevel(4);
            clock.Advance(8); t.HintUsed(); t.EndLevel(GameOutcome.Win, 120, null); t.ExitGame("back");
            delivered.Clear(); deliveredParameters.Clear();
            firebase.Attach(delegate (string name, IList<KeyValuePair<string, object>> p) { delivered.Add(name); deliveredParameters.Add(p); });
            Check(Join(delivered.ToArray()) == "select_content,game_start,level_start,hint_used,level_end,post_score,game_play_time,game_exit", "Firebase receives the tracker events: " + Join(delivered.ToArray()));
            foreach (var list in deliveredParameters)
                foreach (var pair in list)
                    Check(pair.Value is string || pair.Value is long || pair.Value is double, "Firebase value type for " + pair.Key);
            foreach (var pair in deliveredParameters[4])
                if (pair.Key == "success") Check((long)pair.Value == 1, "success is sent as 1.");
        }

        static void FacadeChecks()
        {
            PocketArcadeAnalytics.Reset();
            Check(PocketArcadeAnalytics.Sink is NullAnalyticsSink, "Default sink discards events.");
            var tracker = PocketArcadeAnalytics.Tracker;
            Check(tracker != null && tracker == PocketArcadeAnalytics.Tracker, "Tracker is a stable singleton.");
            Check(tracker.StartGame("4_TRIS", "easy", null, null) && tracker.ExitGame("back"), "Null sink still tracks state.");
            var clock = new ManualAnalyticsClock();
            var sink = PocketArcadeAnalytics.UseRecordingSink(clock);
            Check(PocketArcadeAnalytics.Sink == sink && PocketArcadeAnalytics.Tracker != tracker, "Recording sink installs a fresh tracker.");
            PocketArcadeAnalytics.Tracker.StartGame("49_MEMORY", "easy", AnalyticsModes.VsFriend, null);
            clock.Advance(2); PocketArcadeAnalytics.Tracker.ExitGame("back");
            Check(sink.Count("game_start") == 1 && sink.Last("game_exit").GetLong("duration_seconds", -1) == 2, "Facade uses the configured clock.");
            PocketArcadeAnalytics.Configure(null);
            Check(PocketArcadeAnalytics.Sink is NullAnalyticsSink, "Null configuration falls back to the null sink.");
            PocketArcadeAnalytics.Reset();
            Check(AnalyticsDifficulties.ForTier(-3) == "easy" && AnalyticsDifficulties.ForTier(2) == "hard" && AnalyticsDifficulties.ForTier(9) == "ultra_hard", "Tier names clamp.");
            NullAnalyticsSink.Instance.LogEvent("x", null);
        }

        static void PlayTimeIs(RecordingAnalyticsSink sink, long seconds, string outcome, string context)
        {
            Check(sink.Count("game_play_time") == 1 && sink.Count("game_exit") == 1, context + ": exactly one game_play_time and game_exit, got " + Join(sink.Names()));
            var play = sink.Last("game_play_time"); var exit = sink.Last("game_exit");
            Check(play.GetLong("duration_seconds", -1) == seconds, context + ": duration_seconds " + play);
            Check(Math.Abs((double)play.Get("duration_minutes") - Math.Round(seconds / 60.0, 2, MidpointRounding.AwayFromZero)) < 1e-9, context + ": duration_minutes " + play);
            Check(play.GetString("outcome") == outcome, context + ": outcome " + play);
            Check(exit.Sequence == play.Sequence + 1 && exit.GetLong("duration_seconds", -1) == seconds && exit.GetString("game_session_id") == play.GetString("game_session_id"),
                context + ": game_exit must follow with the same session time");
            RequireValid(play, GameAnalyticsCatalog.Find(play.GetString("game_id")));
        }

        // game_play_time: one per session, read from the same session timer as game_exit.
        static void PlayTime()
        {
            RecordingAnalyticsSink sink; ManualAnalyticsClock clock;
            var t = NewTracker(out sink, out clock);
            var game = GameAnalyticsCatalog.Find("99_WATERSORT");

            // Win. Launcher/setup time before game_start and after game_exit is excluded;
            // time on the in-game result screen counts.
            t.SelectContent(game.Id); clock.Advance(40);
            t.StartGame(game.Id, "medium", null, 2); t.StartLevel(2);
            clock.Advance(61.2); t.EndLevel(GameOutcome.Win, null, null); clock.Advance(3.3);
            t.ExitGame("back"); clock.Advance(500);
            PlayTimeIs(sink, 65, "win", "Win");
            var play = sink.Last("game_play_time");
            Check(play.GetString("game_id") == game.Id && play.GetString("game_name") == "Water Sort" && play.GetString("game_category") == "puzzle" &&
                play.GetString("difficulty") == "medium" && play.GetString("mode") == "single" && play.GetLong("level", 0) == 2, "Play time context: " + play);
            Check(Math.Abs((double)play.Get("duration_minutes") - 1.08) < 1e-9, "65 s = 1.08 min.");

            // Loss with a score.
            sink.Clear();
            t.StartGame("73_2048", "hard", null, null); t.StartLevel(null);
            clock.Advance(30); t.EndLevel(GameOutcome.Loss, 120, null); t.ExitGame("back");
            PlayTimeIs(sink, 30, "loss", "Loss");
            Check(sink.Last("game_play_time").GetLong("score", 0) == 120, "Score of the final attempt is kept.");

            // Draw, two-player mode.
            sink.Clear();
            t.StartGame("4_TRIS", "easy", AnalyticsModes.VsFriend, null); t.StartLevel(null);
            clock.Advance(14); t.EndLevel(GameOutcome.Draw, null, null); clock.Advance(1); t.ExitGame("back");
            PlayTimeIs(sink, 15, "draw", "Draw");
            Check(sink.Last("game_play_time").GetString("mode") == "vs_friend", "Mode is reported.");

            // Exit during an attempt, and exit before any attempt started.
            sink.Clear();
            t.StartGame(game.Id, "easy", null, 4); t.StartLevel(4);
            clock.Advance(9); t.EndLevel(GameOutcome.Win, null, null); t.StartLevel(5); clock.Advance(6); t.ExitGame("back");
            PlayTimeIs(sink, 15, "exit", "Exit during the next level");
            sink.Clear();
            t.StartGame(game.Id, "easy", null, 4); clock.Advance(2); t.ExitGame("menu");
            PlayTimeIs(sink, 2, "exit", "Exit before any attempt");

            // Restarts: the session timer is never reset, so every attempt's
            // time is counted once and nothing is lost.
            sink.Clear();
            t.StartGame(game.Id, "easy", null, 1); t.StartLevel(1);
            clock.Advance(20); t.Restart(1); clock.Advance(15); t.Restart(1); clock.Advance(5); t.ExitGame("back");
            PlayTimeIs(sink, 40, "exit", "Restarts");
            var restarts = sink.Named("game_restart");
            Check(restarts.Count == 2 && restarts[0].GetLong("duration_seconds", -1) == 20 && restarts[1].GetLong("duration_seconds", -1) == 15, "Restart durations stay per attempt.");
            sink.Clear();
            t.StartGame("158_SHIKAKU", "hard", null, 3); t.StartLevel(3);
            clock.Advance(10); t.EndLevel(GameOutcome.Loss, null, null); t.Restart(3); clock.Advance(8); t.EndLevel(GameOutcome.Win, null, null); t.ExitGame("back");
            PlayTimeIs(sink, 18, "win", "Loss, restart, win");
            sink.Clear();
            t.StartGame("158_SHIKAKU", "hard", null, 3); t.StartLevel(3);
            clock.Advance(10); t.EndLevel(GameOutcome.Win, null, null); t.Restart(3); clock.Advance(4); t.ExitGame("back");
            PlayTimeIs(sink, 14, "exit", "Restart after a win, then leave");

            // Android pause/resume and WebGL focus loss both arrive as SetPaused.
            sink.Clear();
            t.StartGame(game.Id, "easy", null, 1); t.StartLevel(1);
            clock.Advance(10); t.SetPaused(true); clock.Advance(300); t.SetPaused(true); clock.Advance(10);
            t.SetPaused(false); clock.Advance(5); t.SetPaused(true); clock.Advance(7); t.SetPaused(false); t.SetPaused(false); clock.Advance(2);
            t.ExitGame("back");
            PlayTimeIs(sink, 17, "exit", "Pause/resume");
            // Quit while in the background: the paused time is not counted.
            sink.Clear();
            t.StartGame(game.Id, "easy", null, 1); t.StartLevel(1);
            clock.Advance(4); t.SetPaused(true); clock.Advance(100); t.ExitGame("app_quit"); t.SetPaused(false);
            PlayTimeIs(sink, 4, "exit", "Quit while paused");
            // A game opened while paused starts counting at resume.
            sink.Clear();
            t.SetPaused(true); t.StartGame(game.Id, "easy", null, 1); clock.Advance(50); t.SetPaused(false); clock.Advance(6); t.ExitGame("back");
            PlayTimeIs(sink, 6, "exit", "Start while paused");

            // Time in another game is excluded: switching closes the first session.
            sink.Clear();
            t.StartGame("44_CONNECT4", "easy", null, null); t.StartLevel(null); clock.Advance(12);
            t.StartGame("117_REVERSI", "easy", null, null); t.StartLevel(null); clock.Advance(7); t.ExitGame("back");
            var plays = sink.Named("game_play_time");
            Check(plays.Count == 2 && plays[0].GetString("game_id") == "44_CONNECT4" && plays[0].GetLong("duration_seconds", -1) == 12 &&
                plays[1].GetString("game_id") == "117_REVERSI" && plays[1].GetLong("duration_seconds", -1) == 7 &&
                plays[0].GetString("game_session_id") != plays[1].GetString("game_session_id"), "Each game gets only its own time.");
            Check(sink.Named("game_exit")[0].GetString("exit_reason") == "replaced", "Switch closes the first session.");

            // Exactly once per session.
            sink.Clear();
            t.StartGame(game.Id, "easy", null, 1); clock.Advance(3);
            Check(t.ExitGame("back") && !t.ExitGame("menu") && !t.ExitGame("app_quit"), "Repeated exits are ignored.");
            PlayTimeIs(sink, 3, "exit", "Once per session");
            t.SetPaused(true); t.SetPaused(false);
            Check(sink.Count("game_play_time") == 1, "No play time without a session.");

            // Rounding: whole seconds, minutes to two decimals from those seconds.
            double[] raw = { 0.4, 0.5, 89.6, 3599.5 };
            long[] seconds = { 0, 1, 90, 3600 };
            for (int i = 0; i < raw.Length; i++)
            {
                sink.Clear();
                t.StartGame(game.Id, "easy", null, 1); clock.Advance(raw[i]); t.ExitGame("back");
                PlayTimeIs(sink, seconds[i], "exit", "Rounding " + raw[i].ToString(CultureInfo.InvariantCulture));
            }
            Check(Math.Abs((double)sink.Last("game_play_time").Get("duration_minutes") - 60.0) < 1e-9, "3600 s = 60 min.");
        }

        public static int Run(string[] ids, string[] titles, string[] multiplayer, string[] levelBased)
        {
            CatalogChecks(ids, titles, multiplayer, levelBased);
            OrderingAndWin();
            LossWithScore();
            DrawAndModes();
            RestartAndHint();
            DuplicatePrevention();
            MultiStageFailure();
            MultiRound();
            PauseDurations();
            PlayTime();
            SessionIdentifiers();
            InactiveAndUnknown();
            AllGames();
            FirebaseSinkChecks();
            FacadeChecks();
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.AnalyticsChecks]::Run([string[]]$catalogIds, [string[]]$catalogTitles, [string[]]$multiplayerIds, [string[]]$levelBasedIds)
Write-Output ("Analytics: {0} games, {1} events validated." -f [PocketArcade.Tests.AnalyticsChecks]::GamesChecked, [PocketArcade.Tests.AnalyticsChecks]::EventsChecked)
Write-Output ("PASS: {0} analytics assertions in {1:N2} seconds. Recording sink and manual clock only; no Unity, Firebase or network." -f $count, $watch.Elapsed.TotalSeconds)
