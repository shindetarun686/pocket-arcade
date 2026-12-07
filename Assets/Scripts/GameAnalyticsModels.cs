using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace PocketArcade
{
    // GA4 gameplay analytics core (added 2026-12-03).
    // Pure C#: no UnityEngine and no Firebase SDK types, written in C# 5 so the
    // Windows PowerShell test harness (Tests/Test-GameAnalytics.ps1) compiles
    // it directly. Unity wiring lives in PocketArcadeApp.Analytics.cs; the
    // Firebase integration point is FirebaseAnalyticsSink.cs.

    public static class AnalyticsEventNames
    {
        public const string SelectContent = "select_content";
        public const string GameStart = "game_start";
        public const string LevelStart = "level_start";
        public const string LevelEnd = "level_end";
        public const string GameExit = "game_exit";
        public const string GameRestart = "game_restart";
        public const string HintUsed = "hint_used";
        public const string TutorialBegin = "tutorial_begin";
        public const string PostScore = "post_score";
        // One per game session, emitted just before game_exit (added 2026-12-03).
        public const string GamePlayTime = "game_play_time";

        public static readonly string[] All = { SelectContent, GameStart, LevelStart, LevelEnd, GameExit, GameRestart, HintUsed, TutorialBegin, PostScore, GamePlayTime };
    }

    public static class AnalyticsParameterNames
    {
        public const string GameId = "game_id";
        public const string GameName = "game_name";
        public const string GameCategory = "game_category";
        public const string Difficulty = "difficulty";
        public const string Mode = "mode";
        public const string Level = "level";
        public const string Score = "score";
        public const string Success = "success";
        public const string DurationSeconds = "duration_seconds";
        public const string DurationMinutes = "duration_minutes";
        // GA4 recommended select_content parameters.
        public const string ContentType = "content_type";
        public const string ItemId = "item_id";
        // Supporting parameters: draw needs more than the success flag, and a
        // tracker-owned identifier ties one play session's events together.
        public const string Outcome = "outcome";
        public const string GameSessionId = "game_session_id";
        public const string ExitReason = "exit_reason";
    }

    public static class AnalyticsModes
    {
        public const string Single = "single";
        public const string VsBot = "vs_bot";
        public const string VsFriend = "vs_friend";
    }

    public static class AnalyticsDifficulties
    {
        // Index = the shared setup slider tier (EASY .. ULTRA HARD).
        public static readonly string[] Names = { "easy", "medium", "hard", "extra_hard", "ultra_hard" };

        public static string ForTier(int tier)
        {
            if (tier < 0) tier = 0;
            if (tier >= Names.Length) tier = Names.Length - 1;
            return Names[tier];
        }
    }

    public enum GameOutcome { Win, Loss, Draw }

    public interface IAnalyticsSink
    {
        void LogEvent(string name, IDictionary<string, object> parameters);
    }

    // Monotonic seconds. Wall-clock changes never affect durations.
    public interface IAnalyticsClock
    {
        double Now { get; }
    }

    public sealed class StopwatchAnalyticsClock : IAnalyticsClock
    {
        private readonly Stopwatch _watch = Stopwatch.StartNew();
        public double Now { get { return _watch.Elapsed.TotalSeconds; } }
    }

    // Deterministic clock for automated tests.
    public sealed class ManualAnalyticsClock : IAnalyticsClock
    {
        private double _now;
        public double Now { get { return _now; } }
        public void Advance(double seconds) { if (seconds > 0) _now += seconds; }
    }

    public sealed class NullAnalyticsSink : IAnalyticsSink
    {
        public static readonly NullAnalyticsSink Instance = new NullAnalyticsSink();
        public void LogEvent(string name, IDictionary<string, object> parameters) { }
    }

    public sealed class AnalyticsEvent
    {
        public readonly int Sequence;
        public readonly string Name;
        public readonly Dictionary<string, object> Parameters;

        public AnalyticsEvent(int sequence, string name, IDictionary<string, object> parameters)
        {
            Sequence = sequence;
            Name = name;
            Parameters = parameters == null ? new Dictionary<string, object>() : new Dictionary<string, object>(parameters);
        }

        public bool Has(string key) { return Parameters.ContainsKey(key); }

        public object Get(string key)
        {
            object value;
            return Parameters.TryGetValue(key, out value) ? value : null;
        }

        public string GetString(string key)
        {
            object value = Get(key);
            return value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public long GetLong(string key, long fallback)
        {
            object value = Get(key);
            if (value == null || value is bool) return fallback;
            try { return Convert.ToInt64(value, CultureInfo.InvariantCulture); }
            catch (FormatException) { return fallback; }
            catch (InvalidCastException) { return fallback; }
        }

        public bool? GetBool(string key)
        {
            object value = Get(key);
            if (value is bool) return (bool)value;
            return null;
        }

        public override string ToString()
        {
            var parts = new List<string>();
            foreach (var pair in Parameters) parts.Add(pair.Key + "=" + Convert.ToString(pair.Value, CultureInfo.InvariantCulture));
            parts.Sort(StringComparer.Ordinal);
            return Name + "{" + string.Join(",", parts.ToArray()) + "}";
        }
    }

    // Keeps every event in memory for automated tests and diagnostics.
    public sealed class RecordingAnalyticsSink : IAnalyticsSink
    {
        private readonly List<AnalyticsEvent> _events = new List<AnalyticsEvent>();
        private int _sequence;

        public IList<AnalyticsEvent> Events { get { return _events.AsReadOnly(); } }

        public void LogEvent(string name, IDictionary<string, object> parameters)
        {
            _events.Add(new AnalyticsEvent(++_sequence, name, parameters));
        }

        public void Clear() { _events.Clear(); }

        public int Count(string name)
        {
            int count = 0;
            foreach (var e in _events) if (e.Name == name) count++;
            return count;
        }

        public AnalyticsEvent Last(string name)
        {
            for (int i = _events.Count - 1; i >= 0; i--) if (_events[i].Name == name) return _events[i];
            return null;
        }

        public List<AnalyticsEvent> Named(string name)
        {
            var found = new List<AnalyticsEvent>();
            foreach (var e in _events) if (e.Name == name) found.Add(e);
            return found;
        }

        public string[] Names()
        {
            var names = new string[_events.Count];
            for (int i = 0; i < names.Length; i++) names[i] = _events[i].Name;
            return names;
        }
    }

    public sealed class GameAnalyticsInfo
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Category;
        // True when the game shows a level number; level_start/level_end then
        // carry `level`. Other games report one level per play-through without it.
        public readonly bool HasLevels;
        // Mode reported when the setup screen offers only PLAY.
        public readonly string DefaultMode;

        public GameAnalyticsInfo(string id, string name, string category, bool hasLevels, string defaultMode)
        {
            Id = id; Name = name; Category = category; HasLevels = hasLevels; DefaultMode = defaultMode;
        }
    }

    // All 60 executable catalog games (PocketArcadeApp.Catalog.cs). Names are
    // the stored catalog titles. Categories are an independently designed
    // taxonomy: the original GameInfo has no genre field.
    public static class GameAnalyticsCatalog
    {
        public const string Puzzle = "puzzle";
        public const string Number = "number";
        public const string Block = "block";
        public const string Board = "board";
        public const string Card = "card";
        public const string Word = "word";
        public const string Arcade = "arcade";
        public const string Sports = "sports";
        public const string Memory = "memory";

        public static readonly string[] Categories = { Puzzle, Number, Block, Board, Card, Word, Arcade, Sports, Memory };

        private static readonly GameAnalyticsInfo[] Games =
        {
            Solo("111_NUMBERSUMS", "Cross Sums", Number, true),
            Solo("152_MATCHINGNUMBERS", "Matching Numbers", Number, true),
            Duel("49_MEMORY", "Memory", Memory),
            Solo("60_SLIDINGPUZZLE", "Sliding Puzzle", Puzzle, false),
            Duel("4_TRIS", "Tic Tac Toe", Board),
            Duel("44_CONNECT4", "4 in a row", Board),
            Duel("117_REVERSI", "Reversi", Board),
            Solo("59_SUDOKU", "Sudoku", Puzzle, false),
            Solo("80_MINESWEEPER", "Minesweeper", Puzzle, false),
            Solo("73_2048", "Number Slide", Number, false),
            Solo("99_WATERSORT", "Water Sort", Puzzle, true),
            Solo("118_RINGSORT", "Nuts and Bolts", Puzzle, true),
            Duel("57_DOTSBOXES", "Dots and Boxes", Board),
            Solo("74_WORDLE", "Word Guess", Word, false),
            Solo("76_HANGMAN", "Hangman", Word, false),
            Solo("78_SIMON", "Sound Memory", Memory, false),
            Solo("141_ARROWS", "Pointers", Puzzle, true),
            Solo("125_AMAZE", "Maze Paint", Puzzle, true),
            Solo("154_QUEENS", "Petdoku", Puzzle, true),
            Solo("158_SHIKAKU", "Shikaku", Puzzle, true),
            Solo("92_FLOW", "Color Connect", Puzzle, true),
            Solo("108_FILL", "Block Fill", Puzzle, true),
            Solo("108_FILL2", "Multi-Color Fill", Puzzle, true),
            Solo("110_UNBLOCKME", "Escape", Puzzle, true),
            Solo("81_CHESSPUZZLE", "Chess Puzzles", Puzzle, true),
            Solo("115_NUMBERDROP", "NUMBER MERGE", Number, false),
            Solo("83_2248", "NUMBER CONNECT", Number, false),
            Solo("62_BLOCKPUZZLE", "Wooden Blocks", Block, false),
            Solo("116_BLOCKBLAST", "Color Blocks", Block, false),
            Solo("64_TAPMATCH", "Tap Match", Block, true),
            Solo("79_SNAKE2", "Snake", Arcade, false),
            Solo("132_SLOPE", "Ball Run", Arcade, false),
            Solo("139_TOWER", "Tower", Arcade, false),
            Solo("58_SOLITAIRE", "Solitaire", Card, false),
            Solo("93_FREECELL", "Freecell", Card, false),
            Solo("109_SPIDERSOLITAIRE", "Spider Solitaire", Card, false),
            Solo("109_SPIDERETTE", "Spiderette", Card, false),
            Duel("102_CARDPARTY", "Color Cards", Card),
            Duel("98_HEARTS", "HEARTS", Card),
            Duel("134_SPADES", "Spades", Card),
            Duel("1_PINGPONG", "Ping Pong", Sports),
            Duel("67_MANCALA", "Mancala", Board),
            Duel("105_DARTS", "Darts", Sports),
            Duel("107_DOMINO", "Dominoes", Board),
            Duel("3_POOL", "Pool", Sports),
            Duel("87_BACKGAMMON", "BACKGAMMON", Board),
            Duel("71_YAZY", "Yatzy", Board),
            Duel("70_LUDO", "Ludo", Board),
            Duel("66_CHESS2", "Chess", Board),
            Duel("23_DAMA", "Checkers", Board),
            Duel("82_SOCCERSTARS", "Soccer Pool", Sports),
            Duel("112_ARCHERY2", "Archery", Sports),
            Solo("75_WORDFINDER", "Word Finder", Word, true),
            Solo("95_WATERMELON", "Fruit merge", Block, false),
            Solo("72_FLAPPYDUNK", "Flappy jump", Arcade, false),
            Duel("84_BATTLESHIP", "SEA BATTLE", Board),
            Solo("121_SANDFALL", "SAND FALL", Block, false),
            Duel("128_ANIMALTOWER", "Animal Stack", Arcade),
            Solo("136_SNAKES", "Snakes", Arcade, false),
            Duel("145_GUESS_THE_PERSON", "Guess The Person", Board)
        };

        private static Dictionary<string, GameAnalyticsInfo> _byId;

        private static GameAnalyticsInfo Solo(string id, string name, string category, bool levels)
        {
            return new GameAnalyticsInfo(id, name, category, levels, AnalyticsModes.Single);
        }

        // Two- and four-player games: the opponent is a bot unless the setup
        // screen's PLAY VS. FRIEND is chosen.
        private static GameAnalyticsInfo Duel(string id, string name, string category)
        {
            return new GameAnalyticsInfo(id, name, category, false, AnalyticsModes.VsBot);
        }

        public static IList<GameAnalyticsInfo> All { get { return Array.AsReadOnly(Games); } }

        public static GameAnalyticsInfo Find(string id)
        {
            if (id == null) return null;
            if (_byId == null)
            {
                var map = new Dictionary<string, GameAnalyticsInfo>(StringComparer.Ordinal);
                foreach (var game in Games) map[game.Id] = game;
                _byId = map;
            }
            GameAnalyticsInfo info;
            return _byId.TryGetValue(id, out info) ? info : null;
        }
    }

    // Active (unpaused) time. Paused time is never counted.
    public sealed class ActiveTimer
    {
        private double _accumulated, _since;
        private bool _running;

        public void Start(double now, bool paused)
        {
            _accumulated = 0; _since = now; _running = !paused;
        }

        public void Pause(double now)
        {
            if (!_running) return;
            _accumulated += Math.Max(0, now - _since); _running = false;
        }

        public void Resume(double now)
        {
            if (_running) return;
            _since = now; _running = true;
        }

        public double Elapsed(double now)
        {
            return _accumulated + (_running ? Math.Max(0, now - _since) : 0);
        }
    }

    // One game session = from game_start until game_exit. A level is one
    // attempt (level_start .. level_end). Duplicate protection lives here:
    // level_end, post_score and game_exit can only fire once per attempt or
    // session, whatever number of result screens or callbacks report them.
    public sealed class GameSessionTracker
    {
        private readonly IAnalyticsSink _sink;
        private readonly IAnalyticsClock _clock;
        private readonly string _idPrefix;
        private readonly ActiveTimer _sessionTimer = new ActiveTimer();
        private readonly ActiveTimer _levelTimer = new ActiveTimer();
        private int _sessionCount;
        private bool _paused;

        private GameAnalyticsInfo _game;
        private string _sessionId, _difficulty, _mode;
        private int? _level, _score;
        private bool _levelActive;
        private GameOutcome? _lastOutcome;

        public GameSessionTracker(IAnalyticsSink sink, IAnalyticsClock clock)
            : this(sink, clock, null) { }

        public GameSessionTracker(IAnalyticsSink sink, IAnalyticsClock clock, string idPrefix)
        {
            _sink = sink ?? NullAnalyticsSink.Instance;
            _clock = clock ?? new StopwatchAnalyticsClock();
            _idPrefix = string.IsNullOrEmpty(idPrefix) ? Guid.NewGuid().ToString("N").Substring(0, 12) : idPrefix;
        }

        public bool HasActiveSession { get { return _game != null; } }
        public string ActiveGameId { get { return _game == null ? null : _game.Id; } }
        public string ActiveSessionId { get { return _sessionId; } }
        public string ActiveMode { get { return _mode; } }
        public string ActiveDifficulty { get { return _difficulty; } }
        public bool LevelActive { get { return _game != null && _levelActive; } }
        public int? CurrentLevel { get { return _level; } }
        public int? CurrentScore { get { return _score; } }
        public bool IsPaused { get { return _paused; } }
        public double SessionSeconds { get { return _game == null ? 0 : _sessionTimer.Elapsed(_clock.Now); } }
        public double LevelSeconds { get { return LevelActive ? _levelTimer.Elapsed(_clock.Now) : 0; } }

        public bool IsActive(string gameId) { return _game != null && _game.Id == gameId; }

        public bool SelectContent(string gameId)
        {
            var info = GameAnalyticsCatalog.Find(gameId);
            if (info == null) return false;
            var p = GameParameters(info);
            p[AnalyticsParameterNames.ContentType] = "game";
            p[AnalyticsParameterNames.ItemId] = info.Id;
            Emit(AnalyticsEventNames.SelectContent, p);
            return true;
        }

        public bool TutorialBegin(string gameId)
        {
            var info = GameAnalyticsCatalog.Find(gameId);
            if (info == null) return false;
            Emit(AnalyticsEventNames.TutorialBegin, IsActive(gameId) ? SessionParameters() : GameParameters(info));
            return true;
        }

        // game_start, then level_start for the first attempt. An earlier
        // session that was never closed is ended first (exit_reason replaced).
        public bool StartGame(string gameId, string difficulty, string mode, int? level)
        {
            var info = GameAnalyticsCatalog.Find(gameId);
            if (info == null) return false;
            if (_game != null) ExitGame("replaced");
            _game = info;
            _sessionId = _idPrefix + "-" + (++_sessionCount).ToString(CultureInfo.InvariantCulture);
            _difficulty = string.IsNullOrEmpty(difficulty) ? AnalyticsDifficulties.Names[0] : difficulty;
            _mode = string.IsNullOrEmpty(mode) ? info.DefaultMode : mode;
            _level = info.HasLevels ? level : null;
            _score = null;
            _levelActive = false;
            _lastOutcome = null;
            _sessionTimer.Start(_clock.Now, _paused);
            Emit(AnalyticsEventNames.GameStart, SessionParameters());
            return true;
        }

        public bool StartLevel(int? level)
        {
            if (_game == null || _levelActive) return false;
            if (_game.HasLevels && level.HasValue) _level = level;
            _score = null;
            _levelActive = true;
            _lastOutcome = null;
            _levelTimer.Start(_clock.Now, _paused);
            Emit(AnalyticsEventNames.LevelStart, SessionParameters());
            return true;
        }

        public void ReportScore(int score)
        {
            if (_game != null) _score = score;
        }

        // Ignored unless an attempt is in progress, so every later result
        // screen, failure stage or repeated callback for it is a no-op.
        public bool EndLevel(GameOutcome outcome, int? score, int? level)
        {
            if (_game == null || !_levelActive) return false;
            if (score.HasValue) _score = score;
            if (_game.HasLevels && level.HasValue) _level = level;
            var p = SessionParameters();
            p[AnalyticsParameterNames.Success] = outcome == GameOutcome.Win;
            p[AnalyticsParameterNames.Outcome] = OutcomeName(outcome);
            p[AnalyticsParameterNames.DurationSeconds] = Seconds(_levelTimer.Elapsed(_clock.Now));
            _levelActive = false;
            _lastOutcome = outcome;
            Emit(AnalyticsEventNames.LevelEnd, p);
            if (_score.HasValue) Emit(AnalyticsEventNames.PostScore, SessionParameters());
            return true;
        }

        // Player-initiated restart: game_restart for the abandoned attempt,
        // then level_start for the new one.
        public bool Restart(int? level)
        {
            if (_game == null) return false;
            var p = SessionParameters();
            p[AnalyticsParameterNames.DurationSeconds] = Seconds(_levelActive ? _levelTimer.Elapsed(_clock.Now) : 0);
            Emit(AnalyticsEventNames.GameRestart, p);
            _levelActive = false;
            return StartLevel(level);
        }

        public bool HintUsed()
        {
            if (_game == null) return false;
            Emit(AnalyticsEventNames.HintUsed, SessionParameters());
            return true;
        }

        // Closes the session: game_play_time, then game_exit. Both read the
        // same session timer once, so they always agree. That timer starts at
        // game_start, is never reset by restarts or next levels (every
        // attempt's time stays included, none twice) and stops while the app
        // is paused or unfocused. Launcher/setup time is outside any session.
        public bool ExitGame(string reason)
        {
            if (_game == null) return false;
            long seconds = Seconds(_sessionTimer.Elapsed(_clock.Now));
            var play = SessionParameters();
            play[AnalyticsParameterNames.DurationSeconds] = seconds;
            play[AnalyticsParameterNames.DurationMinutes] = Math.Round(seconds / 60.0, 2, MidpointRounding.AwayFromZero);
            // The result of the session's final attempt; "exit" when that
            // attempt was still in progress (or none ever ended).
            play[AnalyticsParameterNames.Outcome] = !_levelActive && _lastOutcome.HasValue ? OutcomeName(_lastOutcome.Value) : ExitOutcome;
            var p = SessionParameters();
            p[AnalyticsParameterNames.DurationSeconds] = seconds;
            p[AnalyticsParameterNames.ExitReason] = string.IsNullOrEmpty(reason) ? "back" : reason;
            _game = null; _sessionId = null; _levelActive = false; _level = null; _score = null; _lastOutcome = null;
            Emit(AnalyticsEventNames.GamePlayTime, play);
            Emit(AnalyticsEventNames.GameExit, p);
            return true;
        }

        public const string ExitOutcome = "exit";

        // Application pause, focus loss or a hidden browser tab. Repeated
        // calls with the same state are ignored.
        public void SetPaused(bool paused)
        {
            if (paused == _paused) return;
            double now = _clock.Now;
            _paused = paused;
            if (paused) { _sessionTimer.Pause(now); _levelTimer.Pause(now); }
            else { _sessionTimer.Resume(now); _levelTimer.Resume(now); }
        }

        public static string OutcomeName(GameOutcome outcome)
        {
            return outcome == GameOutcome.Win ? "win" : outcome == GameOutcome.Draw ? "draw" : "loss";
        }

        private static long Seconds(double value) { return (long)Math.Round(Math.Max(0, value), MidpointRounding.AwayFromZero); }

        private static Dictionary<string, object> GameParameters(GameAnalyticsInfo info)
        {
            var p = new Dictionary<string, object>();
            p[AnalyticsParameterNames.GameId] = info.Id;
            p[AnalyticsParameterNames.GameName] = info.Name;
            p[AnalyticsParameterNames.GameCategory] = info.Category;
            return p;
        }

        private Dictionary<string, object> SessionParameters()
        {
            var p = GameParameters(_game);
            p[AnalyticsParameterNames.Difficulty] = _difficulty;
            p[AnalyticsParameterNames.Mode] = _mode;
            p[AnalyticsParameterNames.GameSessionId] = _sessionId;
            if (_level.HasValue) p[AnalyticsParameterNames.Level] = (long)_level.Value;
            if (_score.HasValue) p[AnalyticsParameterNames.Score] = (long)_score.Value;
            return p;
        }

        private void Emit(string name, Dictionary<string, object> parameters)
        {
            // Analytics must never break gameplay.
            try { _sink.LogEvent(name, parameters); }
            catch (Exception) { }
        }
    }

    // Process-wide access point. The default sink discards events until the
    // Firebase integration (or a test) configures a real one.
    public static class PocketArcadeAnalytics
    {
        private static IAnalyticsSink _sink = NullAnalyticsSink.Instance;
        private static GameSessionTracker _tracker;
        private static IAnalyticsClock _clock;

        public static IAnalyticsSink Sink { get { return _sink; } }

        public static GameSessionTracker Tracker
        {
            get
            {
                if (_tracker == null) _tracker = new GameSessionTracker(_sink, _clock ?? new StopwatchAnalyticsClock());
                return _tracker;
            }
        }

        // Replaces the sink. Any open session on the previous tracker is
        // discarded without events.
        public static void Configure(IAnalyticsSink sink, IAnalyticsClock clock)
        {
            _sink = sink ?? NullAnalyticsSink.Instance;
            _clock = clock;
            _tracker = null;
        }

        public static void Configure(IAnalyticsSink sink) { Configure(sink, null); }

        public static RecordingAnalyticsSink UseRecordingSink(IAnalyticsClock clock)
        {
            var sink = new RecordingAnalyticsSink();
            Configure(sink, clock);
            return sink;
        }

        public static void Reset() { Configure(NullAnalyticsSink.Instance, null); }
    }
}
