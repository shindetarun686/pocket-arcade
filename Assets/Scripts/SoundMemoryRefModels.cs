using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Saved Sound Memory game (save key "soundmemory.v2", one track per
    // difficulty). The legacy "soundmemory.v1" save is left untouched.
    [Serializable]
    public sealed class SoundMemoryRefSave
    {
        public int version = 2;
        public int tier;
        public int seed;
        public int score;
        public bool over;
    }

    public enum SoundMemoryRefInput { Rejected, Accepted, RoundComplete, Wrong }

    // Classic cumulative sequence following the recording (UIReview/specs-
    // 20261124/78_SIMON.md, MEDIUM): round 1 plays one pad, every completed
    // round adds one step to the same sequence and scores one point; one wrong
    // pad ends the game. The original APK (78_SIMON prefab, Simon settings)
    // declares three pads on Easy and four on Medium/Hard, and on Hard a step
    // has a second pad lit at the same time with probability 0.4
    // (probOfSecondTile; both pads must be pressed, in either order). Round 1
    // is always a single pad (inferred). The playback speed rule
    // (playbackSpeedMul 0.85, +0.025 per round after 4 rounds, limit 1.15) is
    // exposed as PlaybackSpeed. Tiers 3-4 are independently set. The offline
    // "Save Me" (APK extraLivesUsed) replays the round that was failed.
    public sealed class SoundMemoryRefGame
    {
        public const int Tiers = 5;
        public const int MaxScore = 1000;
        public static readonly int[] TierPads = { 3, 4, 4, 4, 4 };
        public static readonly double[] TierSecondPadChance = { 0, 0, .4, .4, .5 };
        public const float SpeedStart = .85f, SpeedStep = .025f, SpeedLimit = 1.15f;
        public const int SpeedIncreaseAfter = 4;

        private readonly List<int> _pattern = new List<int>();
        // Second pad of each step, or -1. Drawn from its own generator so the
        // first pads match the sequence of saves written before this rule.
        private readonly List<int> _second = new List<int>();
        private Random _random, _dual;
        private int _pressedMask;
        public int Seed { get; private set; }
        public int Tier { get; private set; }
        public int InputIndex { get; private set; }
        public bool IsOver { get; private set; }
        public int ExtraLivesUsed { get; private set; }

        public SoundMemoryRefGame(int seed, int tier)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("Sound Memory tier must be 0 through 4.");
            Seed = seed; Tier = tier; _random = new Random(seed); _dual = new Random(seed ^ 0x51D0);
            AddStep();
        }

        private void AddStep()
        {
            int pad = _random.Next(Pads), second = -1;
            if (_pattern.Count > 0 && TierSecondPadChance[Tier] > 0 && _dual.NextDouble() < TierSecondPadChance[Tier])
                second = (pad + 1 + _dual.Next(Pads - 1)) % Pads;
            _pattern.Add(pad); _second.Add(second);
        }

        public int Pads { get { return TierPads[Tier]; } }
        public int Length { get { return _pattern.Count; } }
        public int Score { get { return _pattern.Count - 1; } }
        public int PadAt(int index) { return _pattern[index]; }
        public int SecondPadAt(int index) { return _second[index]; }
        public int[] Pattern { get { return _pattern.ToArray(); } }

        // APK playback speed multiplier for the round being played.
        public float PlaybackSpeed
        {
            get { return Math.Min(SpeedLimit, SpeedStart + SpeedStep * Math.Max(0, Score - (SpeedIncreaseAfter - 1))); }
        }

        public SoundMemoryRefInput Press(int pad)
        {
            if (IsOver || pad < 0 || pad >= Pads) return SoundMemoryRefInput.Rejected;
            int first = _pattern[InputIndex], second = _second[InputIndex];
            if (pad != first && pad != second) { IsOver = true; _pressedMask = 0; return SoundMemoryRefInput.Wrong; }
            if ((_pressedMask & (1 << pad)) != 0) return SoundMemoryRefInput.Rejected;
            _pressedMask |= 1 << pad;
            if (second >= 0 && ((_pressedMask & (1 << first)) == 0 || (_pressedMask & (1 << second)) == 0))
                return SoundMemoryRefInput.Accepted;
            _pressedMask = 0;
            InputIndex++;
            if (InputIndex < _pattern.Count) return SoundMemoryRefInput.Accepted;
            InputIndex = 0;
            if (_pattern.Count <= MaxScore) AddStep();
            return SoundMemoryRefInput.RoundComplete;
        }

        // The player watches the sequence again from its first step.
        public void RestartRound() { if (!IsOver) { InputIndex = 0; _pressedMask = 0; } }

        // Offline Save Me: the failed round is played again with the score kept.
        public bool Revive()
        {
            if (!IsOver) return false;
            IsOver = false; InputIndex = 0; _pressedMask = 0; ExtraLivesUsed++;
            return true;
        }

        public SoundMemoryRefSave Save()
        {
            var save = new SoundMemoryRefSave();
            save.tier = Tier; save.seed = Seed; save.score = Score; save.over = IsOver;
            return save;
        }

        // The sequence is regenerated from the seed; no saved pattern is trusted.
        public static SoundMemoryRefGame FromSave(SoundMemoryRefSave save)
        {
            if (save == null || save.version != 2) throw new ArgumentException("Invalid Sound Memory save version.");
            if (save.tier < 0 || save.tier >= Tiers) throw new ArgumentException("Invalid Sound Memory tier.");
            if (save.score < 0 || save.score > MaxScore) throw new ArgumentException("Invalid Sound Memory score.");
            var game = new SoundMemoryRefGame(save.seed, save.tier);
            for (int i = 0; i < save.score; i++) game.AddStep();
            game.IsOver = save.over;
            return game;
        }
    }
}
