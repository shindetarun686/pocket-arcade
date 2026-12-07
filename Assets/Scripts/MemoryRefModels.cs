using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Memory against a bot, following the user's recording (WhatsApp Video
    // 2026-11-24 3.24.33 PM (1), spec UIReview/specs-20261124/49_MEMORY.md) and
    // the APK tutorial texts: two players take turns turning over two cards; a
    // pair scores a point and keeps the turn; a mismatch ends the turn; most
    // pairs wins. MEDIUM = 22 cards in rows 3/4/4/4/4/3 (observed); EASY 14 /
    // HARD 30 cards (APK MemoryController numCards*). The bot's memory
    // strength is independently configured (the original formula is
    // unknown). Independent code, not
    // recovered original implementation. C# 5 only (PowerShell model tests).
    // Friend mode (pass-and-play, independently designed): the same rules for
    // two people on one phone; seat 1 (You) is RED, seat 2 (Bot) is BLUE and
    // no bot ever moves. Saves without the field load as vs-bot games.
    [Serializable]
    public sealed class MemoryDuelSave
    {
        public int version = 2;
        public int tier;
        public int seed;
        public int[] faces;
        public bool[] removed;
        public int[] owner;
        public bool[] known;
        public int current = 1;
        public int starter = 1;
        public int youPairs;
        public int botPairs;
        public int turns;
        public bool counted;
        public bool friend;   // false (default, older saves) = vs bot
    }

    public sealed class MemoryDuelBoard
    {
        public const int You = 1;
        public const int Bot = 2;
        // Friend-mode names for the same two seats.
        public const int Red = You;
        public const int Blue = Bot;
        public const int FaceKinds = 15;
        public const int Tiers = 5;
        // APK MemoryController: numCardsEasy=14, numCardsMedium=22,
        // numCardsHard=30; easyPositions rows 3/4/4/3, mediumPositions
        // 3/4/4/4/4/3 (recorded). Hard rows 3/4/4/4/4/4/4/3 extend the same
        // pattern (hardPositions is not serialized; inferred). Tiers 3-4 are
        // the former hidden tiers (30 cards in 5 x 6), kept for old saves.
        public static readonly int[] TierCards = { 14, 22, 30, 30, 30 };
        // Card counts dealt before 2026-11-25; such saves still load and play on.
        public static readonly int[] LegacyTierCards = { 16, 22, 26, 30, 30 };
        // Chance (percent) that the bot remembers a card it has seen.
        public static readonly int[] TierMemory = { 35, 65, 80, 92, 100 };
        private static readonly int[][] TierRows =
        {
            new[] { 3, 4, 4, 3 },
            new[] { 3, 4, 4, 4, 4, 3 },
            new[] { 3, 4, 4, 4, 4, 4, 4, 3 },
            new[] { 5, 5, 5, 5, 5, 5 },
            new[] { 5, 5, 5, 5, 5, 5 }
        };
        private static readonly int[][] LegacyTierRows =
        {
            new[] { 4, 4, 4, 4 },
            new[] { 3, 4, 4, 4, 4, 3 },
            new[] { 3, 4, 4, 4, 4, 4, 3 },
            new[] { 5, 5, 5, 5, 5, 5 },
            new[] { 5, 5, 5, 5, 5, 5 }
        };

        public const int RevealInvalid = 0;
        public const int RevealFirst = 1;
        public const int RevealMatch = 2;
        public const int RevealMismatch = 3;

        private readonly int[] faces;
        private readonly bool[] removed;
        private readonly int[] owner;
        private readonly bool[] known;
        private Random random;

        public int Tier { get; private set; }
        public bool Friend { get; private set; }
        public int Seed { get; private set; }
        public int Current { get; private set; }
        public int Starter { get; private set; }
        public int First { get; private set; }
        public int Second { get; private set; }
        public int YouPairs { get; private set; }
        public int BotPairs { get; private set; }
        public int Turns { get; private set; }
        public bool Counted { get; set; }
        public int LastA { get; private set; }
        public int LastB { get; private set; }

        public int Count { get { return faces.Length; } }
        public int PairCount { get { return faces.Length / 2; } }
        public bool PendingMismatch { get { return Second >= 0; } }

        public MemoryDuelBoard(int seed, int tier, int starter) : this(seed, tier, starter, false) { }

        public MemoryDuelBoard(int seed, int tier, int starter, bool friend)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentOutOfRangeException("tier");
            Tier = tier;
            Friend = friend;
            Seed = seed;
            Starter = starter == Bot ? Bot : You;
            Current = Starter;
            First = Second = LastA = LastB = -1;
            int count = TierCards[tier];
            faces = new int[count];
            removed = new bool[count];
            owner = new int[count];
            known = new bool[count];
            var shuffle = new Random(seed);
            var kinds = new int[FaceKinds];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = i;
            Shuffle(kinds, shuffle);
            for (int i = 0; i < count; i++) faces[i] = kinds[i / 2];
            Shuffle(faces, shuffle);
            random = new Random(seed ^ 0x5bd1e995);
        }

        private MemoryDuelBoard(MemoryDuelSave save)
        {
            Tier = save.tier;
            Seed = save.seed;
            Friend = save.friend;
            faces = (int[])save.faces.Clone();
            removed = (bool[])save.removed.Clone();
            owner = (int[])save.owner.Clone();
            known = (bool[])save.known.Clone();
            Current = save.current;
            Starter = save.starter == Bot ? Bot : You;
            YouPairs = save.youPairs;
            BotPairs = save.botPairs;
            Turns = save.turns;
            Counted = save.counted;
            First = Second = LastA = LastB = -1;
            random = new Random(unchecked(save.seed * 31 + save.turns * 7919 + RemovedCount() * 104729));
        }

        private static void Shuffle(int[] values, Random random)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temporary = values[i]; values[i] = values[j]; values[j] = temporary;
            }
        }

        public static int[] RowsFor(int tier)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentOutOfRangeException("tier");
            return (int[])TierRows[tier].Clone();
        }

        // Rows of this table (a legacy save keeps its older layout).
        public int[] Rows
        {
            get
            {
                bool legacy = faces.Length != TierCards[Tier] && faces.Length == LegacyTierCards[Tier];
                return (int[])(legacy ? LegacyTierRows[Tier] : TierRows[Tier]).Clone();
            }
        }

        public int Face(int index) { return faces[index]; }
        public bool IsRemoved(int index) { return removed[index]; }
        public int Owner(int index) { return owner[index]; }
        public bool Remembers(int index) { return known[index]; }
        public bool IsOpen(int index) { return index == First || index == Second; }

        public int RemovedCount()
        {
            int count = 0;
            foreach (bool value in removed) if (value) count++;
            return count;
        }

        public bool IsOver { get { return RemovedCount() == faces.Length; } }

        // 0 while playing; You, Bot or 3 (draw) at the end.
        public int Winner
        {
            get
            {
                if (!IsOver) return 0;
                return YouPairs > BotPairs ? You : BotPairs > YouPairs ? Bot : 3;
            }
        }

        public bool CanReveal(int index)
        {
            return index >= 0 && index < faces.Length && !removed[index] && index != First && !PendingMismatch && !IsOver;
        }

        public int Reveal(int index)
        {
            if (!CanReveal(index)) return RevealInvalid;
            See(index);
            if (First < 0) { First = index; return RevealFirst; }
            Turns++;
            LastA = First; LastB = index;
            if (faces[First] == faces[index])
            {
                removed[First] = removed[index] = true;
                owner[First] = owner[index] = Current;
                known[First] = known[index] = false;
                if (Current == You) YouPairs++; else BotPairs++;
                First = -1;
                return RevealMatch;
            }
            Second = index;
            return RevealMismatch;
        }

        // Ends a mismatched turn: both cards turn back and the other player moves.
        public void CloseMismatch()
        {
            if (!PendingMismatch) return;
            First = Second = -1;
            Current = Current == You ? Bot : You;
        }

        // Only the bot remembers cards; friends rely on their own memory.
        private void See(int index)
        {
            if (Friend) return;
            if (random.Next(100) < TierMemory[Tier]) known[index] = true;
        }

        // Bot choice for its next card (first or second of the turn).
        public int BotPick()
        {
            if (Friend || IsOver || PendingMismatch) return -1;
            var unknown = new List<int>();
            var any = new List<int>();
            for (int i = 0; i < faces.Length; i++)
            {
                if (removed[i] || i == First) continue;
                any.Add(i);
                if (!known[i]) unknown.Add(i);
            }
            if (any.Count == 0) return -1;
            if (First >= 0)
            {
                for (int i = 0; i < faces.Length; i++)
                    if (!removed[i] && i != First && known[i] && faces[i] == faces[First]) return i;
            }
            else
            {
                var pairs = new List<int>();
                for (int i = 0; i < faces.Length; i++)
                {
                    if (removed[i] || !known[i]) continue;
                    for (int j = i + 1; j < faces.Length; j++)
                        if (!removed[j] && known[j] && faces[j] == faces[i]) { pairs.Add(i); break; }
                }
                if (pairs.Count > 0) return pairs[random.Next(pairs.Count)];
            }
            var pool = unknown.Count > 0 ? unknown : any;
            return pool[random.Next(pool.Count)];
        }

        public MemoryDuelSave Save()
        {
            var save = new MemoryDuelSave();
            save.tier = Tier;
            save.seed = Seed;
            save.faces = (int[])faces.Clone();
            save.removed = (bool[])removed.Clone();
            save.owner = (int[])owner.Clone();
            save.known = (bool[])known.Clone();
            // A mismatch waiting to turn back belongs to the next player.
            save.current = PendingMismatch ? (Current == You ? Bot : You) : Current;
            save.starter = Starter;
            save.youPairs = YouPairs;
            save.botPairs = BotPairs;
            save.turns = Turns;
            save.counted = Counted;
            save.friend = Friend;
            return save;
        }

        public static MemoryDuelBoard FromSave(MemoryDuelSave save)
        {
            if (save == null) throw new ArgumentException("Missing memory save.");
            if (save.version != 2) throw new ArgumentException("Unsupported memory save version.");
            if (save.tier < 0 || save.tier >= Tiers) throw new ArgumentException("Invalid memory tier.");
            int count = save.faces != null && save.faces.Length == LegacyTierCards[save.tier] ? LegacyTierCards[save.tier] : TierCards[save.tier];
            if (save.faces == null || save.removed == null || save.owner == null || save.known == null ||
                save.faces.Length != count ||save.removed.Length != count || save.owner.Length != count || save.known.Length != count)
                throw new ArgumentException("Memory save has the wrong card count.");
            if (save.current != You && save.current != Bot) throw new ArgumentException("Invalid memory turn.");
            var seen = new int[FaceKinds];
            int you = 0, bot = 0;
            for (int i = 0; i < count; i++)
            {
                if (save.faces[i] < 0 || save.faces[i] >= FaceKinds) throw new ArgumentException("Invalid memory face.");
                seen[save.faces[i]]++;
                if (save.removed[i] ? save.owner[i] != You && save.owner[i] != Bot : save.owner[i] != 0)
                    throw new ArgumentException("Invalid memory card owner.");
                if (save.removed[i] && save.owner[i] == You) you++;
                if (save.removed[i] && save.owner[i] == Bot) bot++;
            }
            foreach (int number in seen) if (number != 0 && number != 2) throw new ArgumentException("Memory faces are not pairs.");
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                    if (save.faces[i] == save.faces[j] && (save.removed[i] != save.removed[j] || save.owner[i] != save.owner[j]))
                        throw new ArgumentException("Removed cards are not complete pairs.");
            if (you != save.youPairs * 2 || bot != save.botPairs * 2) throw new ArgumentException("Memory scores do not match the table.");
            if (save.turns < 0) throw new ArgumentException("Invalid memory turn count.");
            return new MemoryDuelBoard(save);
        }
    }
}
