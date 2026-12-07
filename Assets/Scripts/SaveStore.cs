using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketArcade
{
    [Serializable]
    public sealed class SumsSave
    {
        public int version = 1;
        public int seed;
        public int lives = 3;
        public int[] marks;
    }

    [Serializable]
    public sealed class MatchingSave
    {
        public int version = 1;
        public int score;
        public int[] cells;
    }

    [Serializable]
    public sealed class SlidingSave
    {
        public int version = 1;
        public int moves;
        public int[] tiles;
    }

    [Serializable]
    public sealed class MemorySave
    {
        public int version = 1;
        public int turns;
        public int[] cards;
        public bool[] matched;
    }

    public static class SaveStore
    {
        private static readonly string TestPrefix = Environment.GetEnvironmentVariable("POCKET_ARCADE_TEST_SAVE_PREFIX") ?? "";
        private static readonly HashSet<string> TestKeys = new HashSet<string>();
        public static bool UsesIsolatedTestStorage { get { return TestPrefix.StartsWith("test.ui.", StringComparison.Ordinal); } }
        private static readonly string[,] DifficultyOwners = {
            { "sums", "111_NUMBERSUMS" }, { "matching", "152_MATCHINGNUMBERS" },
            { "memory", "49_MEMORY" }, { "sliding", "60_SLIDINGPUZZLE" },
            { "sudoku", "59_SUDOKU" }, { "minesweeper", "80_MINESWEEPER" },
            { "numberslide", "73_2048" }, { "sort.water", "99_WATERSORT" },
            { "water-sort", "99_WATERSORT" }, { "sort.nuts", "118_RINGSORT" },
            { "nuts-sort", "118_RINGSORT" }, { "dotsboxes", "57_DOTSBOXES" },
            { "wordguess", "74_WORDLE" }, { "hangman", "76_HANGMAN" },
            { "soundmemory", "78_SIMON" }, { "pointers", "141_ARROWS" },
            { "mazepaint", "125_AMAZE" }, { "petdoku", "154_QUEENS" },
            { "shikaku", "158_SHIKAKU" }, { "flow", "92_FLOW" },
            { "blockfill", "108_FILL" }, { "multifill", "108_FILL2" },
            { "escape", "110_UNBLOCKME" }, { "chesspuzzle", "81_CHESSPUZZLE" },
            { "numberdrop", "115_NUMBERDROP" }, { "numberconnect", "83_2248" },
            { "woodblocks", "62_BLOCKPUZZLE" }, { "colorblocks", "116_BLOCKBLAST" },
            { "tapmatch", "64_TAPMATCH" },
            { "duel.TicTacToe", "4_TRIS" },
            { "duel.ConnectFour", "44_CONNECT4" }, { "duel.Reversi", "117_REVERSI" }
        };

        internal static int DefaultDifficultyFor(string id)
        {
            string prefix = UsesIsolatedTestStorage ? TestPrefix : "";
            bool hasLegacyBoard = false;
            for (int i = 0; i < DifficultyOwners.GetLength(0); i++)
                if (DifficultyOwners[i, 1] == id && PlayerPrefs.HasKey(prefix + DifficultyOwners[i, 0] + ".v1")) { hasLegacyBoard = true; break; }
            // New players begin at Easy. Only an actual old save needs its
            // previous configuration associated with a different named tier.
            if (!hasLegacyBoard) return 0;
            switch (id)
            {
                case "111_NUMBERSUMS": case "49_MEMORY": case "60_SLIDINGPUZZLE": case "73_2048": return 2;
                case "152_MATCHINGNUMBERS": case "74_WORDLE": case "76_HANGMAN":
                case "4_TRIS": case "44_CONNECT4": case "117_REVERSI": case "57_DOTSBOXES":
                case "125_AMAZE": case "154_QUEENS": case "158_SHIKAKU": return 1;
                default: return 0;
            }
        }

        // Existing data stays at its original key for its original difficulty.
        // Other tracks get separate saves/records; global settings and favourites
        // are never scoped. This also keeps isolated tests out of user storage.
        private static string StorageKey(string key)
        {
            string prefix = UsesIsolatedTestStorage ? TestPrefix : "";
            string owner = null;
            if (!key.StartsWith("pref.", StringComparison.Ordinal) && !key.StartsWith("fav.", StringComparison.Ordinal) && !key.StartsWith("sortdiff.", StringComparison.Ordinal))
            {
                for (int i = 0; i < DifficultyOwners.GetLength(0); i++)
                {
                    string stem = DifficultyOwners[i, 0], id = DifficultyOwners[i, 1];
                    if (key == stem || key.StartsWith(stem + ".", StringComparison.Ordinal) || key.EndsWith("." + id, StringComparison.Ordinal) || key.IndexOf("." + id + ".", StringComparison.Ordinal) >= 0)
                    { owner = id; break; }
                }
            }
            if (owner != null)
            {
                string native = owner == "59_SUDOKU" ? "pref.sudoku" : owner == "80_MINESWEEPER" ? "pref.mines" : "sortdiff." + owner;
                int legacy = PlayerPrefs.GetInt(prefix + "pref.difficulty.legacy." + owner, -1);
                if (legacy < 0) legacy = PlayerPrefs.GetInt(prefix + native, DefaultDifficultyFor(owner));
                int selected = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "pref.difficulty." + owner, legacy), 0, 4);
                if (selected != legacy) key = "difficulty." + owner + "." + selected + "." + key;
            }
            return prefix + key;
        }

        public static T Load<T>(string key) where T : class
        {
            key = StorageKey(key);
            if (!PlayerPrefs.HasKey(key)) return null;
            try { return JsonUtility.FromJson<T>(PlayerPrefs.GetString(key)); }
            catch (Exception error) { Debug.LogWarning("Could not load game save: " + error.Message); return null; }
        }

        public static void Write<T>(string key, T value)
        {
            key = StorageKey(key);
            if (UsesIsolatedTestStorage) TestKeys.Add(key);
            PlayerPrefs.SetString(key, JsonUtility.ToJson(value));
            PlayerPrefs.Save();
        }

        // Small integer records (levels, bests, streaks) share the same test isolation.
        public static int GetInt(string key, int fallback = 0)
        {
            key = StorageKey(key);
            return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key, fallback) : fallback;
        }

        public static void SetInt(string key, int value)
        {
            key = StorageKey(key);
            if (UsesIsolatedTestStorage) TestKeys.Add(key);
            PlayerPrefs.SetInt(key, value);
        }

        public static void Delete(string key) { PlayerPrefs.DeleteKey(StorageKey(key)); }
        public static void Flush() { PlayerPrefs.Save(); }

        public static void ClearIsolatedTestSaves()
        {
            if (!UsesIsolatedTestStorage) return;
            foreach (var key in TestKeys) PlayerPrefs.DeleteKey(key);
            TestKeys.Clear(); PlayerPrefs.Save();
        }
    }
}
