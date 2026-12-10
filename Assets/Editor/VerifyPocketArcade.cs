using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade.Editor
{
    // These checks run the actual runtime UI after Editor activation. They are
    // distinct from the browser preview and from compile-only verification.
    public static class VerifyPocketArcade
    {
        private const string RunningKey = "PocketArcade.Smoke.Running";
        private const string StageKey = "PocketArcade.Smoke.Stage";
        private const string DeadlineKey = "PocketArcade.Smoke.Deadline";
        private static readonly List<string> Errors = new List<string>();
        private static readonly List<string> EditorInfrastructureErrors = new List<string>();
        private static readonly string[,] AdditionalGames =
        {
            { "4_TRIS", "Tic Tac Toe" }, { "44_CONNECT4", "4 in a row" }, { "117_REVERSI", "Reversi" },
            { "59_SUDOKU", "Sudoku" }, { "80_MINESWEEPER", "Minesweeper" }, { "73_2048", "Number Slide" },
            { "99_WATERSORT", "Water Sort" }, { "118_RINGSORT", "Nuts and Bolts" }, { "57_DOTSBOXES", "Dots and Boxes" },
            { "74_WORDLE", "Word Guess" }, { "76_HANGMAN", "Hangman" }, { "78_SIMON", "Sound Memory" },
            { "141_ARROWS", "Pointers" }, { "125_AMAZE", "Maze Paint" }, { "154_QUEENS", "Petdoku" }, { "158_SHIKAKU", "Shikaku" },
            { "92_FLOW", "Color Connect" }, { "108_FILL", "Block Fill" },
            { "108_FILL2", "Multi-Color Fill" }, { "110_UNBLOCKME", "Escape" },
            { "81_CHESSPUZZLE", "Chess Puzzles" },
            { "115_NUMBERDROP", "NUMBER MERGE" }, { "83_2248", "NUMBER CONNECT" },
            { "62_BLOCKPUZZLE", "Wooden Blocks" }, { "116_BLOCKBLAST", "Color Blocks" },
            { "64_TAPMATCH", "Tap Match" },
            { "79_SNAKE2", "Snake" }, { "132_SLOPE", "Ball Run" }, { "139_TOWER", "Tower" },
            { "58_SOLITAIRE", "Solitaire" }, { "93_FREECELL", "Freecell" },
            { "109_SPIDERSOLITAIRE", "Spider Solitaire" }, { "109_SPIDERETTE", "Spiderette" },
            { "102_CARDPARTY", "Color Cards" }, { "98_HEARTS", "HEARTS" }, { "134_SPADES", "Spades" },
            { "1_PINGPONG", "Ping Pong" }, { "67_MANCALA", "Mancala" }, { "105_DARTS", "Darts" },
            { "107_DOMINO", "Dominoes" }, { "3_POOL", "Pool" },
            { "87_BACKGAMMON", "BACKGAMMON" }, { "70_LUDO", "Ludo" }, { "71_YAZY", "Yatzy" },
            { "66_CHESS2", "Chess" }, { "23_DAMA", "Checkers" },
            { "82_SOCCERSTARS", "Soccer Pool" }, { "112_ARCHERY2", "Archery" },
            { "75_WORDFINDER", "Word Finder" }, { "95_WATERMELON", "Fruit merge" },
            { "72_FLAPPYDUNK", "Flappy jump" },
            { "84_BATTLESHIP", "SEA BATTLE" }, { "121_SANDFALL", "SAND FALL" },
            { "128_ANIMALTOWER", "Animal Stack" }, { "136_SNAKES", "Snakes" },
            { "145_GUESS_THE_PERSON", "Guess The Person" }
        };

        [InitializeOnLoadMethod]
        private static void ResumeAfterDomainReload()
        {
            if (SessionState.GetBool(RunningKey, false)) Attach();
        }

        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before running UI verification.");
            if (!SaveStore.UsesIsolatedTestStorage) throw new InvalidOperationException("Run Tests/Test-UnityUI.ps1 to isolate test saves from user progress.");
            BuildPocketArcade.Configure();
            BuildPocketArcade.ValidateModels();
            ReferenceModelImporter.EnsureReadable();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(RunningKey, true);
            SessionState.SetInt(StageKey, 0);
            SessionState.SetString(DeadlineKey, DateTime.UtcNow.AddMinutes(4).ToString("O"));
            Errors.Clear();
            EditorInfrastructureErrors.Clear();
            // Text checks assume English; the default "system" language would
            // otherwise depend on this machine's OS language.
            PlayerPrefs.SetString("settings.language", "en"); PlayerPrefs.Save();
            Attach();
            EditorApplication.isPlaying = true;
        }

        private static void Attach()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= ObserveLog;
            Application.logMessageReceived += ObserveLog;
        }

        private static void ObserveLog(string message, string trace, LogType type)
        {
            // Unity 6000.3.28f1's Search index initialization throws before the
            // UI checks, with no game code in its stack. Preserve this separate
            // Editor issue instead of misattributing it to the player's UI.
            // All other errors, including every game stack, still fail checks.
            if (type == LogType.Exception && message.StartsWith("ArgumentOutOfRangeException:") &&
                trace.Contains("UnityEditor.Search.SearchDatabase") &&
                trace.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") &&
                !trace.Contains("PocketArcade"))
            {
                EditorInfrastructureErrors.Add(message);
                return;
            }
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Errors.Add(message);
        }

        private static Button ButtonWithText(string label, int occurrence = 0)
        {
            var found = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Where(button => button.gameObject.activeInHierarchy && button.GetComponentInChildren<Text>()?.text == label)
                .OrderByDescending(button => button.transform.position.y)
                .ToArray();
            if (occurrence >= found.Length) throw new InvalidOperationException("Expected visible button: " + label);
            return found[occurrence];
        }

        private static void OpenThroughLobby(string id)
        {
            NamedButton("Launch_" + id).onClick.Invoke();
            Require(GameObject.Find("Lobby") != null, "Game lobby did not open: " + id);
            if (Art.HasReferenceArtwork)
            {
                // These older UI assertions deliberately exercise their former
                // board dimensions; fresh installs now correctly default Easy.
                int tier = id == "111_NUMBERSUMS" || id == "49_MEMORY" || id == "60_SLIDINGPUZZLE" || id == "73_2048" ? 2 :
                    id == "74_WORDLE" || id == "76_HANGMAN" ? 1 : 0;
                NamedButton("Lobby.Option." + Math.Min(tier, TierCount(id) - 1)).onClick.Invoke();
            }
            NamedButton("Lobby.Favourite").onClick.Invoke();
            Require(SaveStore.GetInt("fav." + id, 0) == 1, "Favourite toggle failed: " + id);
            NamedButton("Lobby.Favourite").onClick.Invoke();
            Require(SaveStore.GetInt("fav." + id, 0) == 0, "Favourite untoggle failed: " + id);
            // Two-player games use the original PLAY VS. BOT / PLAY VS. FRIEND popup.
            var playBot = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(button => button.gameObject.activeInHierarchy && button.name == "Lobby.PlayBot");
            if (playBot != null) playBot.onClick.Invoke(); else NamedButton("Lobby.Play").onClick.Invoke();
        }

        // Per-game number of difficulty stops on the original setup screen.
        private static int TierCount(string id)
        {
            var method = typeof(PocketArcadeApp).GetMethod("ReferenceTierCount", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return method == null || !Art.HasReferenceArtwork ? 4 : (int)method.Invoke(null, new object[] { id });
        }

        private static void BackOut()
        {
            var referenceBack = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(button => button.gameObject.activeInHierarchy && (button.name == "water-sort-back" || button.name == "nuts-sort-back" || button.name == "Pointers.Back" || button.name == "Petdoku.Back" || button.name == "Shikaku.Back" || button.name == "Matching.Back" || button.name == "TopBar.Back" || (button.name.EndsWith(".Back") && button.name != "Lobby.Back")));
            if (referenceBack != null) referenceBack.onClick.Invoke(); else ButtonWithText("<").onClick.Invoke();
            // Original games that ask "Are you sure?" before leaving.
            var confirmQuit = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(button => button.gameObject.activeInHierarchy && button.name.EndsWith(".QuitYes"));
            if (confirmQuit != null) confirmQuit.onClick.Invoke();
            if (GameObject.Find("Lobby") != null)
            {
                var lobbyBack = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .FirstOrDefault(button => button.gameObject.activeInHierarchy && button.name == "Lobby.Back");
                if (lobbyBack != null) lobbyBack.onClick.Invoke(); else ButtonWithText("<").onClick.Invoke();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        // ---- Analytics (Recording sink installed in Play Mode, stage 0) ----
        private static RecordingAnalyticsSink _analytics;
        private static readonly HashSet<string> AnalyticsGamesClosed = new HashSet<string>();
        private static string _analyticsSessionId;

        // After OpenThroughLobby: one select_content, game_start and
        // level_start for this game, with the setup's difficulty and mode.
        private static void RequireAnalyticsOpened(string id)
        {
            var tracker = PocketArcadeAnalytics.Tracker;
            var info = GameAnalyticsCatalog.Find(id);
            Require(info != null, "No analytics mapping: " + id);
            Require(tracker.IsActive(id) && tracker.LevelActive, "Analytics session/level not active after opening " + id);
            var start = _analytics.Last(AnalyticsEventNames.GameStart);
            var level = _analytics.Last(AnalyticsEventNames.LevelStart);
            var select = _analytics.Last(AnalyticsEventNames.SelectContent);
            Require(select != null && select.GetString(AnalyticsParameterNames.ItemId) == id, "select_content missing for " + id);
            Require(start != null && start.GetString(AnalyticsParameterNames.GameId) == id && start.Sequence > select.Sequence, "game_start missing for " + id);
            Require(level != null && level.GetString(AnalyticsParameterNames.GameId) == id && level.Sequence > start.Sequence, "level_start missing for " + id);
            _analyticsSessionId = start.GetString(AnalyticsParameterNames.GameSessionId);
            Require(!string.IsNullOrEmpty(_analyticsSessionId) && level.GetString(AnalyticsParameterNames.GameSessionId) == _analyticsSessionId, "Session id mismatch: " + id);
            Require(_analytics.Events.Count(e => e.Name == AnalyticsEventNames.GameStart && e.GetString(AnalyticsParameterNames.GameSessionId) == _analyticsSessionId) == 1, "Duplicate game_start: " + id);
            var selected = typeof(PocketArcadeApp).GetMethod("ReferenceDifficultyFor", BindingFlags.NonPublic | BindingFlags.Static);
            string difficulty = AnalyticsDifficulties.ForTier((int)selected.Invoke(null, new object[] { id }));
            Require(start.GetString(AnalyticsParameterNames.Difficulty) == difficulty, "Wrong difficulty for " + id + ": " + start);
            bool versus = info.DefaultMode == AnalyticsModes.VsBot;
            Require(start.GetString(AnalyticsParameterNames.Mode) == (versus ? AnalyticsModes.VsBot : AnalyticsModes.Single), "Wrong mode for " + id + ": " + start);
            Require(start.GetString(AnalyticsParameterNames.GameName) == info.Name && start.GetString(AnalyticsParameterNames.GameCategory) == info.Category, "Wrong name/category: " + id);
            if (info.HasLevels) Require(level.GetLong(AnalyticsParameterNames.Level, 0) >= 1, "level_start without a level for " + id + ": " + level);
            else Require(!level.Has(AnalyticsParameterNames.Level), "Unexpected level for " + id);
        }

        // After BackOut: exactly one game_exit closes the session, and every
        // event of the session belongs to this game.
        private static void RequireAnalyticsClosed(string id)
        {
            var tracker = PocketArcadeAnalytics.Tracker;
            Require(!tracker.HasActiveSession, "Analytics session still open after leaving " + id);
            var session = _analytics.Events.Where(e => e.GetString(AnalyticsParameterNames.GameSessionId) == _analyticsSessionId).ToArray();
            Require(session.All(e => e.GetString(AnalyticsParameterNames.GameId) == id), "Another game's event inside the session of " + id);
            var exits = session.Where(e => e.Name == AnalyticsEventNames.GameExit).ToArray();
            Require(exits.Length == 1, "Expected one game_exit for " + id + ", got " + exits.Length);
            string reason = exits[0].GetString(AnalyticsParameterNames.ExitReason);
            Require(reason == "back" || reason == "menu" || reason == "lobby", "Unexpected exit reason for " + id + ": " + reason);
            Require(exits[0].GetLong(AnalyticsParameterNames.DurationSeconds, -1) >= 0 && exits[0] == session.Last(), "game_exit must be the session's last event: " + id);
            // game_play_time: once per session, right before game_exit, same session time.
            var plays = session.Where(e => e.Name == AnalyticsEventNames.GamePlayTime).ToArray();
            Require(plays.Length == 1 && plays[0].Sequence == exits[0].Sequence - 1, "Expected one game_play_time before game_exit for " + id + ", got " + plays.Length);
            long played = plays[0].GetLong(AnalyticsParameterNames.DurationSeconds, -1);
            Require(played >= 0 && played == exits[0].GetLong(AnalyticsParameterNames.DurationSeconds, -2), "game_play_time must match game_exit time for " + id);
            Require(plays[0].Get(AnalyticsParameterNames.DurationMinutes) is double minutes && Math.Abs(minutes - Math.Round(played / 60.0, 2, MidpointRounding.AwayFromZero)) < 1e-9, "duration_minutes mismatch for " + id);
            string playOutcome = plays[0].GetString(AnalyticsParameterNames.Outcome);
            Require(playOutcome == "win" || playOutcome == "loss" || playOutcome == "draw" || playOutcome == "exit", "game_play_time outcome for " + id + ": " + playOutcome);
            foreach (var key in new[] { AnalyticsParameterNames.GameName, AnalyticsParameterNames.GameCategory, AnalyticsParameterNames.Difficulty, AnalyticsParameterNames.Mode })
                Require(plays[0].GetString(key) == exits[0].GetString(key), "game_play_time context " + key + " for " + id);
            Require(session.Count(e => e.Name == AnalyticsEventNames.LevelEnd) <= session.Count(e => e.Name == AnalyticsEventNames.LevelStart), "level_end without level_start: " + id);
            Require(AnalyticsGamesClosed.Add(id), "Game verified twice: " + id);
        }

        private static bool HasText(string text)
        {
            return UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                .Any(item => item.gameObject.activeInHierarchy && item.text == text);
        }

        private static Button NamedButton(string name)
        {
            return UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Single(button => button.gameObject.activeInHierarchy && button.name == name);
        }

        private static T GameModel<T>(PocketArcadeApp app, string field) where T : class
        {
            return typeof(PocketArcadeApp).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(app) as T
                ?? throw new InvalidOperationException("Missing game state: " + field);
        }

        private static void VerifyDifficultySaveProfiles(PocketArcadeApp app)
        {
            Require(SaveStore.UsesIsolatedTestStorage, "Profile probes must never touch user game data.");
            string[,] profiles = {
                { "111_NUMBERSUMS", "sums" }, { "152_MATCHINGNUMBERS", "matching" },
                { "49_MEMORY", "memory" }, { "60_SLIDINGPUZZLE", "sliding" },
                { "59_SUDOKU", "sudoku" }, { "80_MINESWEEPER", "minesweeper" },
                { "73_2048", "numberslide" }, { "99_WATERSORT", "sort.water" },
                { "118_RINGSORT", "sort.nuts" }, { "57_DOTSBOXES", "dotsboxes" },
                { "74_WORDLE", "wordguess" }, { "76_HANGMAN", "hangman" },
                { "78_SIMON", "soundmemory" }, { "141_ARROWS", "pointers" },
                { "125_AMAZE", "mazepaint" }, { "154_QUEENS", "petdoku" },
                { "158_SHIKAKU", "shikaku" }, { "92_FLOW", "flow" },
                { "108_FILL", "blockfill" }, { "108_FILL2", "multifill" },
                { "110_UNBLOCKME", "escape" }, { "81_CHESSPUZZLE", "chesspuzzle" },
                { "4_TRIS", "duel.TicTacToe" },
                { "44_CONNECT4", "duel.ConnectFour" }, { "117_REVERSI", "duel.Reversi" }
            };
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var selected = typeof(PocketArcadeApp).GetMethod("ReferenceDifficultyFor", flags);
            Require(selected != null, "Shared difficulty selection accessor is absent.");
            SaveStore.SetInt("pref.profileprobe.setting", 719);
            for (int gameIndex = 0; gameIndex < profiles.GetLength(0); gameIndex++)
            {
                string id = profiles[gameIndex, 0], key = profiles[gameIndex, 1] + ".profileprobe";
                int original = (int)selected.Invoke(null, new object[] { id });
                int favourite = SaveStore.GetInt("fav." + id);
                SaveStore.SetInt("fav." + id, 1);
                NamedButton("Launch_" + id).onClick.Invoke();
                Require(GameObject.Find("Lobby") != null, "Profile probe setup failed: " + id);
                int tiers = TierCount(id);
                for (int difficulty = 0; difficulty < tiers; difficulty++)
                {
                    NamedButton("Lobby.Option." + difficulty).onClick.Invoke();
                    Require((int)selected.Invoke(null, new object[] { id }) == difficulty, "Setup did not select difficulty: " + id);
                    SaveStore.SetInt(key, 1000 + gameIndex * 4 + difficulty);
                }
                NamedButton("Lobby.Back").onClick.Invoke();
                NamedButton("Launch_" + id).onClick.Invoke();
                Require((int)selected.Invoke(null, new object[] { id }) == tiers - 1, "Back/reopen lost selected difficulty: " + id);
                for (int difficulty = tiers - 1; difficulty >= 0; difficulty--)
                {
                    NamedButton("Lobby.Option." + difficulty).onClick.Invoke();
                    Require(SaveStore.GetInt(key, -1) == 1000 + gameIndex * 4 + difficulty, "Difficulty save collision: " + id + "/" + difficulty);
                    Require(SaveStore.GetInt("fav." + id) == 1 && SaveStore.GetInt("pref.profileprobe.setting") == 719,
                        "Global favourite/settings were scoped into a difficulty: " + id);
                }
                NamedButton("Lobby.Option." + original).onClick.Invoke();
                SaveStore.SetInt("fav." + id, favourite);
                NamedButton("Lobby.Back").onClick.Invoke();
            }
            SaveStore.Flush();
            Debug.Log("PASS: 25 games x their original difficulty stops, persisted difficulty save profiles, back/reopen selection, global favourites and preference isolation. Test storage only.");
        }

        // Games rebuilt from the original APK/recordings, with their page object.
        // Touch-only screens (drag/flick/hold on the board) need fewer Buttons than the generic rule.
        private static bool PhysicsTouchScreen(string id)
        {
            switch (id)
            {
                case "3_POOL": return GameObject.Find("Pool.Touch") != null;
                case "82_SOCCERSTARS": return GameObject.Find("Soccer.Touch") != null;
                case "112_ARCHERY2": return GameObject.Find("Archery.Touch") != null;
                case "95_WATERMELON": return GameObject.Find("FruitMerge.Touch") != null;
                case "121_SANDFALL": return GameObject.Find("SandFall.Touch") != null;
                case "128_ANIMALTOWER": return GameObject.Find("AnimalStack.Touch") != null;
                default: return false;
            }
        }

        private static string ReferencePageFor(string id)
        {
            switch (id)
            {
                case "154_QUEENS": return "Reference.Petdoku";
                case "158_SHIKAKU": return "Reference.Shikaku";
                case "152_MATCHINGNUMBERS": return "Reference.Matching";
                case "117_REVERSI": return "Reference.Reversi.Paper";
                case "57_DOTSBOXES": return "Reference.DotsBoxes.Paper";
                case "59_SUDOKU": return "Reference.Sudoku";
                case "73_2048": return "Reference.NumberSlide";
                case "74_WORDLE": return "Reference.WordGuess";
                case "60_SLIDINGPUZZLE": return "Reference.Sliding";
                case "108_FILL": return "Reference.BlockFill";
                case "108_FILL2": return "Reference.MultiFill";
                case "92_FLOW": return "Reference.ColorConnect";
                case "4_TRIS": return "Reference.TicTacToe.Paper";
                case "44_CONNECT4": return "Reference.ConnectFour.Paper";
                case "49_MEMORY": return "Reference.Memory";
                case "76_HANGMAN": return "Reference.Hangman";
                case "80_MINESWEEPER": return "Reference.Minesweeper";
                case "78_SIMON": return "Reference.SoundMemory";
                case "111_NUMBERSUMS": return "Reference.CrossSums";
                case "81_CHESSPUZZLE": return "Reference.Chess.Paper";
                case "110_UNBLOCKME": return "Reference.Escape";
                case "115_NUMBERDROP": return "Reference.NumberDrop";
                case "83_2248": return "Reference.NumberConnect";
                case "64_TAPMATCH": return "Reference.TapMatch";
                case "62_BLOCKPUZZLE": return "Reference.WoodenBlocks";
                case "116_BLOCKBLAST": return "Reference.ColorBlocks";
                case "79_SNAKE2": return "Reference.Snake";
                case "139_TOWER": return "Reference.Tower";
                case "132_SLOPE": return "Reference.BallRun";
                case "102_CARDPARTY": return "Reference.ColorCards";
                case "98_HEARTS": return "Reference.Hearts";
                case "134_SPADES": return "Reference.Spades";
                case "67_MANCALA": return "Reference.Mancala";
                case "1_PINGPONG": return "Reference.PingPong";
                case "105_DARTS": return "Reference.Darts";
                case "107_DOMINO": return "Reference.Domino";
                case "3_POOL": return "Reference.Pool";
                case "95_WATERMELON": return "Reference.FruitMerge";
                case "121_SANDFALL": return "Reference.SandFall";
                case "128_ANIMALTOWER": return "Reference.AnimalStack";
                case "72_FLAPPYDUNK": return "Reference.FlappyDunk";
                case "136_SNAKES": return "Reference.Snakes";
                case "75_WORDFINDER": return "Reference.WordFinder";
                case "84_BATTLESHIP": return "Reference.SeaBattle";
                case "145_GUESS_THE_PERSON": return "Reference.GuessPerson";
                case "82_SOCCERSTARS": return "Reference.Soccer";
                case "112_ARCHERY2": return "Reference.Archery";
                case "87_BACKGAMMON": return "Reference.Backgammon";
                case "70_LUDO": return "Reference.Ludo";
                case "71_YAZY": return "Reference.Yatzy";
                case "66_CHESS2": return "Reference.Chess2.Paper";
                case "23_DAMA": return "Reference.Checkers.Paper";
                case "58_SOLITAIRE": return "Reference.Solitaire";
                case "93_FREECELL": return "Reference.Freecell";
                case "109_SPIDERSOLITAIRE": return "Reference.Spider";
                case "109_SPIDERETTE": return "Reference.Spiderette";
                default: return null;
            }
        }

        private static void ExerciseLogicScreen(PocketArcadeApp app, string id)
        {
            if (id == "59_SUDOKU")
            {
                var model = GameModel<SudokuBoard>(app, "_sudoku"); int cell = Array.IndexOf(model.Cells, 0);
                NamedButton("Sudoku.Cell." + cell).onClick.Invoke();
                NamedButton("Sudoku.Digit." + model.Solution[cell]).onClick.Invoke();
                Require(model.Cells[cell] == model.Solution[cell], "Sudoku digit entry failed.");
                NamedButton("Sudoku.Undo").onClick.Invoke(); Require(model.Cells[cell] == 0, "Sudoku undo failed.");
            }
            else if (id == "80_MINESWEEPER")
            {
                var model = GameModel<MinesweeperBoard>(app, "_minesweeper");
                // Like the original, a hint needs a first dig (the first dig is always safe).
                if (!model.Started) NamedButton("Minesweeper.Cell." + (model.Height / 2 * model.Width + model.Width / 2)).onClick.Invoke();
                NamedButton("Minesweeper.Hint").onClick.Invoke();
                Require(model.Started && !model.Lost, "Minesweeper safe hint failed.");
            }
            else if (id == "73_2048")
            {
                var model = GameModel<NumberSlideBoard>(app, "_numberSlide");
                Require(GameObject.Find("NumberSlide.Board") != null && model.Cells.Count(v => v != 0) >= 2, "Number Slide board missing.");
            }
            else if (id == "99_WATERSORT" || id == "118_RINGSORT")
            {
                var model = id == "99_WATERSORT" ? (ColorSortBoard)GameModel<WaterSortBoard>(app, "_waterSortBoard") : GameModel<NutsAndBoltsBoard>(app, "_nutsSortBoard");
                string prefix = id == "99_WATERSORT" ? "water-sort" : "nuts-sort";
                var hint = model.Hint(); Require(hint.HasValue, "Sort level has no hint.");
                int before = model.Moves;
                NamedButton(prefix + "-container-" + hint.Value.From).onClick.Invoke();
                NamedButton(prefix + "-container-" + hint.Value.To).onClick.Invoke();
                Require(model.Moves == before + 1, "Sort move through the UI failed.");
                NamedButton(prefix + "-undo").onClick.Invoke(); Require(model.Moves == before, "Sort undo failed.");
            }
            else if (id == "57_DOTSBOXES")
            {
                var model = GameModel<DotsAndBoxesBoard>(app, "_dotsBoxesBoard"); int before = model.Moves;
                NamedButton(Art.HasReferenceArtwork ? "DotsBoxes.Edge.0" : "dots-boxes-edge-0").onClick.Invoke(); Require(model.Moves > before, "Dots line was not drawn.");
            }
            else if (id == "74_WORDLE")
            {
                var model = GameModel<WordGuessGame>(app, "_wordGuess");
                foreach (var letter in model.Target) NamedButton("WordKey_" + letter).onClick.Invoke();
                NamedButton("WordEnter").onClick.Invoke(); Require(model.IsWon, "Word entry through the keyboard failed.");
            }
            else if (id == "76_HANGMAN")
            {
                var model = GameModel<HangmanRefGame>(app, "_hangmanRef");
                NamedButton("Hangman.Key." + model.Word[0]).onClick.Invoke(); Require(model.HasGuessed(model.Word[0]), "Hangman key failed.");
            }
            else if (id == "4_TRIS")
            {
                int marks = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Count(r => r.name.StartsWith("TicTacToe.Mark."));
                for (int cell = 0; cell < 9 && UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Count(r => r.name.StartsWith("TicTacToe.Mark.")) == marks; cell++)
                    if (GameObject.Find("TicTacToe.Mark." + cell) == null) NamedButton("TicTacToe.Cell." + cell).onClick.Invoke();
                Require(UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Count(r => r.name.StartsWith("TicTacToe.Mark.")) > marks, "Tic Tac Toe move failed.");
            }
            else if (id == "115_NUMBERDROP" && Art.HasReferenceArtwork)
            {
                var model = GameModel<NumberDropRefBoard>(app, "_numberDropRef"); int before = model.Drops;
                NamedButton("NumberDrop.Column.2").onClick.Invoke();
                Require(model.Drops == before + 1, "Number Merge drop failed.");
            }
            else if (id == "83_2248" && Art.HasReferenceArtwork)
            {
                var model = GameModel<NumberConnectRefBoard>(app, "_numberConnectRef"); int a = -1, b = -1;
                for (int i = 0; i < model.Cells.Length && a < 0; i++)
                    for (int j = 0; j < model.Cells.Length; j++)
                        if (i != j && model.Cells[i] > 0 && model.Cells[i] == model.Cells[j] && model.Adjacent(i, j)) { a = i; b = j; break; }
                Require(a >= 0, "Number Connect board has no starting pair.");
                int merges = model.Merges;
                NamedButton("NumberConnect.Cell." + a).onClick.Invoke();
                NamedButton("NumberConnect.Cell." + b).onClick.Invoke();
                NamedButton("NumberConnect.Cell." + b).onClick.Invoke();
                Require(model.Merges == merges + 1 && model.Score > 0, "Number Connect merge failed.");
            }
            else if ((id == "62_BLOCKPUZZLE" || id == "116_BLOCKBLAST") && Art.HasReferenceArtwork)
            {
                string game = id == "62_BLOCKPUZZLE" ? "WoodenBlocks" : "ColorBlocks";
                var model = GameModel<BlockRefBoard>(app, id == "62_BLOCKPUZZLE" ? "_woodBlocksRef" : "_colorBlocksRef");
                var hint = model.Hint(); Require(hint != null, game + " has no legal placement.");
                int before = model.Moves;
                NamedButton(game + ".Piece." + hint[0]).onClick.Invoke();
                NamedButton(game + ".Cell." + hint[1]).onClick.Invoke();
                Require(model.Moves == before + 1 && model.Score > 0, game + " piece placement failed.");
            }
            else if ((id == "58_SOLITAIRE" || id == "93_FREECELL" || id == "109_SPIDERSOLITAIRE" || id == "109_SPIDERETTE") && Art.HasReferenceArtwork)
            {
                string field = id == "58_SOLITAIRE" ? "_solitaireRef" : id == "93_FREECELL" ? "_freecellRef" : id == "109_SPIDERSOLITAIRE" ? "_spiderRef" : "_spideretteRef";
                var model = typeof(PocketArcadeApp).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
                Require(model != null, "Patience model missing: " + id);
                var play = model.GetType().GetMethod("PlayAnyMove");
                Require(play != null && Convert.ToBoolean(play.Invoke(model, null)), "Patience game has no legal move: " + id);
            }
            else if (id == "105_DARTS" && Art.HasReferenceArtwork)
            {
                var model = GameModel<DartsRefMatch>(app, "_dartsRef"); int before = model.Throws;
                NamedButton("Darts.Tap").onClick.Invoke(); NamedButton("Darts.Tap").onClick.Invoke();
                Require(model.Throws > before, "Darts throw failed.");
            }
            else if (id == "1_PINGPONG" && Art.HasReferenceArtwork)
            {
                var model = GameModel<PingPongRefBoard>(app, "_pingPongRef");
                NamedButton("PingPong.Start").onClick.Invoke();
                Require(model.Hits >= 1, "Ping Pong serve failed.");
                NamedButton("PingPong.Hit").onClick.Invoke();
                Require(GameObject.Find("Reference.PingPong") != null, "Ping Pong table missing after a hit.");
            }
            else if (id == "67_MANCALA" && Art.HasReferenceArtwork)
            {
                var model = GameModel<MancalaRefGame>(app, "_mancalaRef"); int pit = model.FirstLegalPit();
                Require(pit >= 0, "Mancala has no legal pit.");
                int before = model.Count(pit);
                NamedButton("Mancala.Pit." + pit).onClick.Invoke();
                Require(model.Count(pit) != before || model.Result != 0, "Mancala move failed.");
            }
            else if ((id == "98_HEARTS" || id == "134_SPADES") && Art.HasReferenceArtwork)
            {
                var step = typeof(PocketArcadeApp).GetMethod(id == "98_HEARTS" ? "HeartsRefAutoStep" : "SpadesRefAutoStep", BindingFlags.Instance | BindingFlags.NonPublic);
                Require(step != null, "Trick game auto step missing: " + id);
                step.Invoke(app, null); step.Invoke(app, null);
                Require(GameObject.Find(id == "98_HEARTS" ? "Reference.Hearts" : "Reference.Spades") != null, "Trick table missing after play: " + id);
            }
            else if (id == "102_CARDPARTY" && Art.HasReferenceArtwork)
            {
                var move = typeof(PocketArcadeApp).GetMethod("ColorCardsRefTestMove", BindingFlags.Instance | BindingFlags.NonPublic);
                Require(move != null && (bool)move.Invoke(app, null), "Color Cards move failed.");
                Require(GameObject.Find("Reference.ColorCards") != null, "Color Cards table missing after a move.");
            }
            else if (id == "132_SLOPE" && Art.HasReferenceArtwork)
            {
                NamedButton("BallRun.Start").onClick.Invoke();
                NamedButton("BallRun.Step").onClick.Invoke();
                Require(GameObject.Find("BallRun.Ball") != null && GameObject.Find("BallRun.GameOver") == null, "Ball Run did not start a live 3D run.");
            }
            else if (id == "139_TOWER" && Art.HasReferenceArtwork)
            {
                var model = GameModel<TowerRefBoard>(app, "_towerRef"); int height = model.Height;
                model.SetPosition(0); // perfect placement; the slider starts off the tower
                NamedButton("Tower.Tap").onClick.Invoke();
                Require(model.Height == height + 1 && !model.IsOver, "Tower placement failed.");
            }
            else if (id == "79_SNAKE2" && Art.HasReferenceArtwork)
            {
                var model = GameModel<SnakeRefBoard>(app, "_snakeRef"); int length = model.Length;
                NamedButton("Snake.Up").onClick.Invoke();
                Require(model.Started && !model.Over && model.Length >= length, "Snake turn/step failed.");
            }
            else if (id == "64_TAPMATCH" && Art.HasReferenceArtwork)
            {
                var model = GameModel<TapMatchRefBoard>(app, "_tapMatchRef"); int before = model.Moves, tile = -1;
                for (int i = 0; i < model.Count && tile < 0; i++) if (model.IsAccessible(i)) tile = i;
                Require(tile >= 0, "Tap Match has no uncovered card.");
                NamedButton("TapMatch.Cell." + tile).onClick.Invoke();
                Require(model.Moves == before + 1, "Tap Match card tap failed.");
            }
            else if (id == "78_SIMON")
            {
                var model = GameModel<SoundMemoryRefGame>(app, "_soundRef");
                NamedButton("SoundMemory.Cell." + model.PadAt(0)).onClick.Invoke();
                Require(model.Score == 1, "Sound Memory pad press failed.");
            }
            else if (id == "141_ARROWS")
            {
                var model = GameModel<PointerPathBoard>(app, "_pointerPaths"); var before = model.Remaining;
                Require(GameObject.Find("Reference.Pointers") != null && GameObject.Find("Pointers.Board") != null, "Recording-based Pointers board missing.");
                int free = model.InitialSolution()[0], blocked = -1;
                for (int p = 0; p < model.Count; p++) if (!model.CanRemove(p)) { blocked = p; break; }
                if (blocked >= 0)
                {
                    int lives = SaveStore.GetInt("pointers.lives", 3);
                    NamedButton("Pointers.Path." + blocked).onClick.Invoke();
                    Require(model.IsMarked(blocked) && model.Remaining == before && SaveStore.GetInt("pointers.lives", 3) == lives - 1, "Blocked pointer must stay, turn red and cost a heart.");
                    SaveStore.SetInt("pointers.lives", lives);
                }
                NamedButton("Pointers.Path." + free).onClick.Invoke();
                Require(model.Remaining == before - 1 && model.IsRemoved(free), "Pointer UI did not remove a clear pointer.");
            }
            else if (id == "125_AMAZE")
            {
                var model = GameModel<MazePaintBoard>(app, "_mazePaint"); var before = model.Position;
                NamedButton("MazePaint.Move." + model.InitialSolution()[0]).onClick.Invoke();
                Require(model.MoveCount == 1 && model.Position != before, "Maze UI move failed.");
                NamedButton("MazePaint.Undo").onClick.Invoke(); Require(model.MoveCount == 0 && model.Position == before, "Maze UI undo failed.");
            }
            else if (id == "154_QUEENS")
            {
                var model = GameModel<PetdokuRefBoard>(app, "_petdokuRef");
                Require(GameObject.Find("Reference.Petdoku") != null && GameObject.Find("Petdoku.Board") != null, "Recording-based Petdoku board missing.");
                int wrong = -1, right = -1;
                for (int c = 0; c < model.Size * model.Size; c++)
                {
                    if (model.IsGiven(c)) continue;
                    if (wrong < 0 && !model.IsSolutionCell(c)) wrong = c;
                    if (right < 0 && model.IsSolutionCell(c)) right = c;
                }
                int lives = model.Lives;
                NamedButton("Petdoku.Cell." + wrong).onClick.Invoke(); Require(model.Mark(wrong) == 1, "Pet UI X mark failed.");
                NamedButton("Petdoku.Cell." + wrong).onClick.Invoke(); Require(model.Mark(wrong) == 1 && model.Lives == lives - 1, "Wrong cat must cost a heart and keep the X.");
                NamedButton("Petdoku.Undo").onClick.Invoke(); Require(model.Mark(wrong) == 0, "Pet UI undo failed.");
                int cats = model.CatsPlaced;
                NamedButton("Petdoku.Cell." + right).onClick.Invoke(); NamedButton("Petdoku.Cell." + right).onClick.Invoke();
                Require(model.Mark(right) == 2 && model.CatsPlaced == cats + 1, "Correct cat placement failed.");
            }
            else if (id == "158_SHIKAKU")
            {
                var model = GameModel<ShikakuRefBoard>(app, "_shikakuRef");
                Require(GameObject.Find("Reference.Shikaku") != null && GameObject.Find("Shikaku.Board") != null, "Recording-based Shikaku board missing.");
                Require(!app.ShikakuTryRectangle(0, 0, 0, 0) || model.RectCount >= 0, "Tap handling failed.");
                var first = model.SolutionRect(0);
                Require(app.ShikakuTryRectangle(first[0], first[1], first[2], first[3]) && model.RectCount >= 1, "Drawing a solution rectangle failed.");
                int drawn = model.RectCount;
                NamedButton("Shikaku.Undo").onClick.Invoke(); Require(model.RectCount == drawn - 1, "Shikaku undo failed.");
            }
        }

        private static void RequireGameplaySkin(string id)
        {
            if (id == "118_RINGSORT" && Art.HasReferenceArtwork)
            {
                var referenceApp = UnityEngine.Object.FindFirstObjectByType<PocketArcadeApp>();
                var board = GameModel<NutsAndBoltsBoard>(referenceApp, "_nutsSortBoard");
                var bolts = UnityEngine.Object.FindObjectsByType<NutsBoltGraphic>(FindObjectsSortMode.None).Where(b => b.ShaftFrom < 0).ToArray();
                var nuts = UnityEngine.Object.FindObjectsByType<NutsHexGraphic>(FindObjectsSortMode.None);
                int inventory = 0; for (int tube = 0; tube < board.Tubes; tube++) inventory += board.Count(tube);
                Require(GameObject.Find("Reference.Nuts") != null && bolts.Length == board.Tubes, "One actual bolt graphic per Nuts model tube required.");
                Require(nuts.Length == inventory && nuts.All(n => !n.raycastTarget) && bolts.All(b => !b.raycastTarget), "Every actual nut must render without intercepting input.");
                Require(NamedButton("nuts-sort-undo") != null && NamedButton("nuts-sort-hint") != null && NamedButton("nuts-sort-back") != null, "Reference Nuts controls missing.");
                Require(bolts.All(b => b.Stack == board.Height), "Every bolt must be sized for the level's stack height.");
                Debug.Log("PASS: Nuts and Bolts presentation, per-level bolt size, complete inventory and non-intercepting graphics.");
                return;
            }
            if (id == "99_WATERSORT" && Art.HasReferenceArtwork)
            {
                var referenceApp = UnityEngine.Object.FindFirstObjectByType<PocketArcadeApp>();
                var referenceWater = GameModel<WaterSortBoard>(referenceApp, "_waterSortBoard");
                var tubes = UnityEngine.Object.FindObjectsByType<ReferenceTubeGraphic>(FindObjectsSortMode.None);
                Require(GameObject.Find("VideoReview.WaterSort") != null && tubes.Length == referenceWater.Tubes, "One reference glass/liquid view per actual model tube required.");
                Require(tubes.All(t => !t.raycastTarget && t.Layers.Length == ColorSortBoard.Capacity), "Reference tube graphics must not intercept input or omit model layers.");
                Require(NamedButton("water-sort-undo") != null && NamedButton("water-sort-hint") != null, "Reference Water Sort controls missing.");
                Debug.Log("PASS: reference-backed Water Sort presentation and non-intercepting graphics.");
                return;
            }
            if (id == "125_AMAZE" && GameObject.Find("VideoReview.MazePaint") != null)
            {
                var mazeApp = UnityEngine.Object.FindFirstObjectByType<PocketArcadeApp>();
                var maze = GameModel<MazePaintBoard>(mazeApp, "_mazePaint");
                var cells = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)
                    .Where(r => r.name.StartsWith("MazePaint.Cell.", StringComparison.Ordinal)).ToArray();
                Require(cells.Length == maze.FloorCount, "One reference Maze Paint tile per model floor cell required.");
                Require(cells.All(c => !c.GetComponent<Image>().raycastTarget), "Reference Maze Paint tiles must not intercept swipe input.");
                Require(GameObject.Find("MazePaint.Ball") != null, "Reference Maze Paint ball missing.");
                Require(NamedButton("MazePaint.Hint") != null && NamedButton("MazePaint.Undo") != null, "Reference Maze Paint controls missing.");
                Debug.Log("PASS: reference-backed Maze Paint presentation and non-intercepting graphics.");
                return;
            }
            if (ReferencePageFor(id) != null && Art.HasReferenceArtwork)
            {
                string page = ReferencePageFor(id);
                Require(GameObject.Find(page) != null, "Missing recording-based screen: " + page);
                Debug.Log("PASS: recording-based presentation: " + id);
                return;
            }
            if (id == "141_ARROWS" && Art.HasReferenceArtwork)
            {
                var pointerApp = UnityEngine.Object.FindFirstObjectByType<PocketArcadeApp>();
                var pointerBoard = GameModel<PointerPathBoard>(pointerApp, "_pointerPaths");
                var lines = UnityEngine.Object.FindObjectsByType<PointerPathGraphic>(FindObjectsSortMode.None);
                Require(GameObject.Find("Reference.Pointers") != null && lines.Length == pointerBoard.Remaining, "One line per remaining pointer required.");
                Require(lines.All(l => !l.raycastTarget) && UnityEngine.Object.FindObjectsByType<PointerHeartGraphic>(FindObjectsSortMode.None).Length == 3, "Pointer lines must not intercept input; three hearts required.");
                Require(NamedButton("Pointers.Hint") != null && NamedButton("Pointers.Restart") != null, "Pointer controls missing.");
                Debug.Log("PASS: recording-based Pointers presentation and non-intercepting graphics.");
                return;
            }
            Require(GameObject.Find("Gameplay.Header." + id) != null, "Missing game-specific skin: " + id);
            Require(UnityEngine.Object.FindObjectsByType<GameplayControlFocus>(FindObjectsSortMode.None).Length > 3, "Gameplay focus treatment missing: " + id);
            var glyphs = UnityEngine.Object.FindObjectsByType<GameplayGlyph>(FindObjectsSortMode.None);
            Require(glyphs.Length > 0 && glyphs.All(g => !g.raycastTarget), "Decorations must not intercept game input: " + id);
            var app = UnityEngine.Object.FindFirstObjectByType<PocketArcadeApp>();
            if (id == "99_WATERSORT")
            {
                var water = GameModel<WaterSortBoard>(app, "_waterSortBoard");
                Require(glyphs.Count(g => g.Kind == "tube-fill") == water.Tubes, "One water mask per tube required.");
                Require(glyphs.Count(g => g.Kind == "tube-glass") == water.Tubes, "One glass view per tube required.");
            }
            if (id == "118_RINGSORT")
            {
                var nuts = GameModel<NutsAndBoltsBoard>(app, "_nutsSortBoard");
                Require(glyphs.Count(g => g.Kind == "nut") == nuts.Colors * nuts.Height, "Every nut must be visible.");
            }
            Debug.Log("PASS: gameplay skin and non-intercepting graphics: " + id);
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            try
            {
                var deadline = DateTime.Parse(SessionState.GetString(DeadlineKey, ""), null, System.Globalization.DateTimeStyles.RoundtripKind);
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Runtime UI verification timed out.");
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                var app = UnityEngine.Object.FindFirstObjectByType<PocketArcadeApp>();
                if (app == null) return;
                Require(Errors.Count == 0, "Runtime error: " + string.Join("; ", Errors));
                var stage = SessionState.GetInt(StageKey, 0);
                switch (stage)
                {
                    case 0:
                        _analytics = PocketArcadeAnalytics.UseRecordingSink(null);
                        AnalyticsGamesClosed.Clear();
                        if (Art.HasReferenceArtwork)
                        {
                            Require(GameObject.Find("VideoReview.Launcher") != null, "Reference-backed launcher did not render.");
                            Require(Art.ReferenceMenuFont != null, "Reference menu font failed to import.");
                            var posters = UnityEngine.Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Where(p => p.name == "Poster").ToArray();
                            Require(posters.Length >= 43 && posters.All(p => !p.raycastTarget && p.texture != null), "Available reference posters must render without intercepting input.");
                            foreach (var poster in posters)
                            {
                                string posterId = poster.transform.parent.name.Substring("Launch_".Length);
                                Require(poster.texture == Art.ReferencePoster(posterId) && poster.texture.width == 1024 && poster.texture.height == 1024, "Wrong reference poster mapping or resized geometry: " + posterId);
                            }
                        }
                        else
                        {
                            Require(HasText("POCKET ARCADE"), "Launcher did not render.");
                            Require(UnityEngine.Object.FindObjectsByType<LauncherArtwork>(FindObjectsSortMode.None).Length == AdditionalGames.GetLength(0) + 4, "Missing independent game-card illustrations/settings icon.");
                        }
                        var shelf = UnityEngine.Object.FindFirstObjectByType<LauncherNavigation>();
                        Require(shelf != null, "Launcher navigation is missing.");
                        var launcherScroll = shelf.GetComponent<ScrollRect>();
                        Require(launcherScroll.content.childCount == AdditionalGames.GetLength(0) + 4, "Launcher game count changed.");
                        int expectedColumns = launcherScroll.viewport.rect.height < launcherScroll.viewport.rect.width * .65f ? 4 : 3;
                        Require(launcherScroll.content.GetComponent<GridLayoutGroup>().constraintCount == expectedColumns, "Menu columns do not match available viewport.");
                        shelf.Page(-1);
                        Require(launcherScroll.verticalNormalizedPosition < .99f, "Menu paging did not scroll.");
                        shelf.Page(1);
                        launcherScroll.verticalNormalizedPosition = 1;
                        if (Art.HasReferenceArtwork)
                        {
                            VerifyDifficultySaveProfiles(app);
                            // 25 probes x two launcher taps; setup screens alone open no session.
                            Require(_analytics.Count(AnalyticsEventNames.SelectContent) == 50 && _analytics.Events.Count == 50 && !PocketArcadeAnalytics.Tracker.HasActiveSession,
                                "Launcher/setup navigation must log select_content only: " + string.Join(",", _analytics.Names()));
                        }
                        _analytics.Clear();
                        OpenThroughLobby("111_NUMBERSUMS");
                        break;
                    case 1:
                        RequireAnalyticsOpened("111_NUMBERSUMS");
                        RequireGameplaySkin("111_NUMBERSUMS");
                        Require(GameObject.Find("Reference.CrossSums") != null, "Cross Sums navigation failed.");
                        {
                            var sums = GameModel<NumberSumsPuzzle>(app, "_sums"); int r = -1, c = -1;
                            for (int i = 0; i < 25 && r < 0; i++) if (sums.Solution[i / 5, i % 5] && sums.Marks[i / 5, i % 5] == 0) { r = i / 5; c = i % 5; }
                            var confirmField = typeof(PocketArcadeApp).GetField("_crossSumsConfirm", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (confirmField != null && !(bool)confirmField.GetValue(app)) NamedButton("CrossSums.Mode").onClick.Invoke();
                            if (r >= 0)
                            {
                                NamedButton("CrossSums.Cell." + (r * 5 + c)).onClick.Invoke();
                                Require(sums.Marks[r, c] == 1, "Cross Sums keep choice failed.");
                            }
                        }
                        Require(NamedButton("CrossSums.Hint") != null && NamedButton("CrossSums.Mode") != null, "Puzzle actions are absent.");
                        NamedButton("CrossSums.Restart").onClick.Invoke();
                        break;
                    case 2:
                        Require(HasText("Restart level?"), "Reset confirmation did not appear.");
                        NamedButton("Confirm.No").onClick.Invoke();
                        break;
                    case 3:
                        Require(!HasText("Restart level?"), "Cancel did not dismiss the modal.");
                        Require(_analytics.Count(AnalyticsEventNames.GameRestart) == 0, "A cancelled restart must not log game_restart.");
                        BackOut();
                        RequireAnalyticsClosed("111_NUMBERSUMS");
                        break;
                    case 4:
                        OpenThroughLobby("152_MATCHINGNUMBERS");
                        break;
                    case 5:
                        RequireAnalyticsOpened("152_MATCHINGNUMBERS");
                        RequireGameplaySkin("152_MATCHINGNUMBERS");
                        if (Art.HasReferenceArtwork)
                        {
                            Require(GameObject.Find("Reference.Matching") != null, "Matching Numbers navigation failed.");
                            Require(NamedButton("Matching.Hint") != null && NamedButton("Matching.Add") != null,
                                "Reference Matching Numbers actions are absent.");
                            if (GameObject.Find("Matching.ContinueDialog") != null) NamedButton("Matching.Continue").onClick.Invoke();
                            var refMatching = GameModel<MatchingRefBoard>(app, "_matchingRef"); var refPair = refMatching.FindHint();
                            if (refPair != null)
                            {
                                int score = refMatching.Score;
                                NamedButton("Matching.Cell." + refPair[0]).onClick.Invoke();
                                NamedButton("Matching.Cell." + refPair[1]).onClick.Invoke();
                                Require(refMatching.Score == score + 1 && !refMatching.IsLive(refPair[0]), "Matching pair through the UI failed.");
                            }
                        }
                        else
                        {
                            Require(HasText("Matching Numbers"), "Matching Numbers navigation failed.");
                            var scroll = UnityEngine.Object.FindFirstObjectByType<ScrollRect>();
                            Require(scroll != null && scroll.content != null && scroll.viewport != null, "Matching grid has no scroll view.");
                            Require(ButtonWithText("ADD") != null && ButtonWithText("SHUFFLE") != null, "Matching actions are absent.");
                            {
                                var matching = GameModel<MatchingNumbersBoard>(app, "_matching"); var pair = matching.FindHint();
                                if (pair != null)
                                {
                                    int score = matching.Score;
                                    NamedButton("MatchingNumbers.Cell." + pair.Item1).onClick.Invoke();
                                    NamedButton("MatchingNumbers.Cell." + pair.Item2).onClick.Invoke();
                                    Require(matching.Score > score, "Matching pair through the UI failed.");
                                }
                            }
                        }
                        BackOut();
                        RequireAnalyticsClosed("152_MATCHINGNUMBERS");
                        break;
                    case 6:
                        OpenThroughLobby("49_MEMORY");
                        break;
                    case 7:
                        RequireAnalyticsOpened("49_MEMORY");
                        RequireGameplaySkin("49_MEMORY");
                        Require(GameObject.Find("Reference.Memory") != null, "Memory navigation failed.");
                        Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Count(button => button.gameObject.activeInHierarchy && button.name.StartsWith("Memory.Cell.")) >= 12, "Memory cards did not render.");
                        NamedButton("Memory.Cell.0").onClick.Invoke();
                        BackOut();
                        RequireAnalyticsClosed("49_MEMORY");
                        break;
                    case 8:
                        OpenThroughLobby("60_SLIDINGPUZZLE");
                        break;
                    case 9:
                        RequireAnalyticsOpened("60_SLIDINGPUZZLE");
                        RequireGameplaySkin("60_SLIDINGPUZZLE");
                        if (Art.HasReferenceArtwork)
                        {
                            Require(GameObject.Find("Reference.Sliding") != null, "Recording-based Sliding Puzzle missing.");
                            var sliding = GameModel<SlidingRefBoard>(app, "_slidingRef"); int gap = sliding.EmptyIndex;
                            int neighbour = gap % sliding.Size > 0 ? gap - 1 : gap + 1; int moves = sliding.Moves;
                            NamedButton("SlidingPuzzle.Tile." + sliding.Tile(neighbour)).onClick.Invoke();
                            Require(sliding.Moves == moves + 1 && sliding.EmptyIndex == neighbour, "Sliding tile move failed.");
                        }
                        else
                        {
                            Require(HasText("Sliding Puzzle"), "Sliding Puzzle navigation failed.");
                            var sliding = GameModel<SlidingPuzzleBoard>(app, "_sliding"); int gap = sliding.EmptyIndex;
                            int neighbour = gap % 4 > 0 ? gap - 1 : gap + 1; int moves = sliding.Moves;
                            NamedButton("SlidingPuzzle.Tile." + sliding.Tiles[neighbour]).onClick.Invoke();
                            Require(sliding.Moves == moves + 1 && sliding.EmptyIndex == neighbour, "Sliding tile move failed.");
                        }
                        BackOut();
                        RequireAnalyticsClosed("60_SLIDINGPUZZLE");
                        break;
                    case 10:
                        NamedButton("Launcher.Settings").onClick.Invoke();
                        break;
                    case 11:
                        Require(HasText("Settings") || HasText("SETTINGS"), "Settings navigation failed.");
                        if (Art.HasReferenceArtwork)
                        {
                            Require(NamedButton("Settings.Music").interactable == false && NamedButton("Settings.TargetedAds").interactable == false,
                                "Unsupported reference services must be visibly disabled.");
                            Require(NamedButton("Settings.DarkMode") != null && NamedButton("Settings.Language").interactable,
                                "Reference appearance / language states are absent.");
                            NamedButton("Settings.Language").onClick.Invoke();
                            Require(NamedButton("Language.Option.system") != null && NamedButton("Language.Option.en") != null && NamedButton("Language.Option.ko") != null,
                                "Language picker with System Language and the original 11 languages is absent.");
                            NamedButton("Language.Option.en").onClick.Invoke();
                            Require(PlayerPrefs.GetString("settings.language", "") == "en", "Language choice was not stored.");
                            NamedButton("Settings.Additional").onClick.Invoke();
                            Require(NamedButton("Settings.Sound") != null && NamedButton("Settings.ReduceMotion") != null, "Working additional settings are absent.");
                            NamedButton("Settings.Additional.Close").onClick.Invoke();
                        }
                        else Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(button => button.GetComponentInChildren<Text>()?.text.StartsWith("SOUND:") == true), "Sound setting is absent.");
                        BackOut();
                        break;
                    default:
                        var offset = stage - 12;
                        var gameIndex = offset / 2;
                        if (gameIndex >= AdditionalGames.GetLength(0))
                        {
                            var finalScroll = UnityEngine.Object.FindFirstObjectByType<LauncherNavigation>().GetComponent<ScrollRect>();
                            Require(finalScroll.verticalNormalizedPosition < .05f, "Returning from the final game lost menu scroll position.");
                            Require(AnalyticsGamesClosed.Count == AdditionalGames.GetLength(0) + 4 && AnalyticsGamesClosed.Count == GameAnalyticsCatalog.All.Count,
                                "Analytics sessions verified for " + AnalyticsGamesClosed.Count + " of " + GameAnalyticsCatalog.All.Count + " games.");
                            Require(_analytics.Count(AnalyticsEventNames.GameStart) == AnalyticsGamesClosed.Count && _analytics.Count(AnalyticsEventNames.GameExit) == AnalyticsGamesClosed.Count &&
                                _analytics.Count(AnalyticsEventNames.GamePlayTime) == AnalyticsGamesClosed.Count &&
                                _analytics.Events.All(e => e.GetString(AnalyticsParameterNames.ExitReason) != "replaced"), "Every game must open and close exactly one analytics session.");
                            Debug.Log("PASS: analytics session tracking for " + AnalyticsGamesClosed.Count + " games, " + _analytics.Events.Count + " recorded events.");
                            Finish(0, "PASS: Unity runtime launcher, " + (AdditionalGames.GetLength(0) + 4) + " playable modules, confirmation/cancel, scroll view, settings navigation and analytics session checks. Not a visual or original-app parity test.");
                            return;
                        }
                        if (offset % 2 == 0)
                        {
                            var id = AdditionalGames[gameIndex, 0];
                            if (id == "158_SHIKAKU") UnityEngine.Object.FindFirstObjectByType<LauncherNavigation>().GetComponent<ScrollRect>().verticalNormalizedPosition = 0;
                            OpenThroughLobby(id);
                        }
                        else
                        {
                            RequireAnalyticsOpened(AdditionalGames[gameIndex, 0]);
                            RequireGameplaySkin(AdditionalGames[gameIndex, 0]);
                            if (AdditionalGames[gameIndex, 0] == "99_WATERSORT" && Art.HasReferenceArtwork)
                                Require(GameObject.Find("VideoReview.WaterSort") != null, "Missing recorded Water Sort presentation.");
                            else if (AdditionalGames[gameIndex, 0] == "118_RINGSORT" && Art.HasReferenceArtwork)
                                Require(GameObject.Find("Reference.Nuts") != null, "Missing reference Nuts and Bolts presentation.");
                            else if (AdditionalGames[gameIndex, 0] == "125_AMAZE" && Art.HasReferenceArtwork)
                                Require(GameObject.Find("VideoReview.MazePaint") != null, "Missing recorded Maze Paint presentation.");
                            else if (ReferencePageFor(AdditionalGames[gameIndex, 0]) != null && Art.HasReferenceArtwork)
                                Require(GameObject.Find(ReferencePageFor(AdditionalGames[gameIndex, 0])) != null, "Missing recording-based presentation: " + AdditionalGames[gameIndex, 0]);
                            else if (AdditionalGames[gameIndex, 0] == "141_ARROWS" && Art.HasReferenceArtwork)
                                Require(GameObject.Find("Reference.Pointers") != null, "Missing recording-based Pointers presentation.");
                            else Require(HasText(AdditionalGames[gameIndex, 1]), "Missing game screen: " + AdditionalGames[gameIndex, 1]);
                            Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Count(button => button.gameObject.activeInHierarchy) > (PhysicsTouchScreen(AdditionalGames[gameIndex, 0]) ? 1 : ReferencePageFor(AdditionalGames[gameIndex, 0]) != null && Art.HasReferenceArtwork ? 2 : 3), "No game controls: " + AdditionalGames[gameIndex, 1]);
                            ExerciseLogicScreen(app, AdditionalGames[gameIndex, 0]);
                            BackOut();
                            RequireAnalyticsClosed(AdditionalGames[gameIndex, 0]);
                        }
                        break;
                }
                SessionState.SetInt(StageKey, stage + 1);
            }
            catch (Exception error) { Finish(1, "FAIL: Unity runtime UI: " + error); }
        }

        private static void Finish(int code, string message)
        {
            SaveStore.ClearIsolatedTestSaves();
            SessionState.SetBool(RunningKey, false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= ObserveLog;
            if (EditorInfrastructureErrors.Count > 0)
                Debug.LogWarning("Separate Editor infrastructure issue: Search startup indexing raised " +
                    EditorInfrastructureErrors.Count + " exception(s). This run is not an error-free Editor startup; see the original stack in this log.");
            Debug.Log(message);
            EditorApplication.Exit(code);
        }
    }
}
