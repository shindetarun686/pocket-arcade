using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Yatzy (71_YAZY) rules, reimplemented independently from the APK's
    // gameplay data (UIReview/apk-ui-analysis-20261127/71_YAZY.md). C# 5 only.
    //   [D] five dice, three rolls per turn (turns = 3), tap dice to keep;
    //       13 combos in the board order 1s..6s, 3 of a kind, 4 of a kind,
    //       full house (25), small straight / sequence of 4 (30), large
    //       straight (40), Yatzy / 5 of a kind (50), chance; 3x / 4x / chance
    //       score the sum of all dice; each combo once per game; 35 bonus
    //       points at 63 on the upper section (YazyBonus maxScore 63, bonus
    //       35); settings "Allow multiple Yatzies" (100-point bonus for each
    //       further Yatzy, placed in another open box) and "Show points
    //       previews"; solo mode (supportsSoloMode, YazySoloMode A/B); bot
    //       easy / medium / hard curves (3 tiers).
    //   [I] joker scoring for an extra Yatzy (matching upper box first, then
    //       full value in full house / straights), the bot's one-roll
    //       look-ahead and its per-tier chance of the best choice.
    [Serializable]
    public sealed class YatzyRefSave
    {
        public int version;
        public int players = 2;
        public bool vsBot = true;
        public int tier;
        public bool multipleYatzies = true;
        public int[] scores;     // players * 13, -1 = open
        public int[] bonus;      // per player: Yatzy bonus points
        public int[] dice;
        public bool[] held;
        public int rollsUsed;
        public int current;
        public int round;
        public int starter;
        public bool over;
        public bool counted;
        public int nextStarter;
        public int youWins, botWins, redWins, blueWins, draws;
        public int best;
    }

    public sealed class YatzyRefGame
    {
        public const int Combos = 13, Ones = 0, Sixes = 5, ThreeKind = 6, FourKind = 7, FullHouse = 8,
            SmallStraight = 9, LargeStraight = 10, Yatzy = 11, Chance = 12;
        public const int RollsPerTurn = 3, UpperTarget = 63, UpperBonus = 35, ExtraYatzyBonus = 100;
        public static readonly string[] ComboNames = { "1s", "2s", "3s", "4s", "5s", "6s", "3 of a kind", "4 of a kind", "Full house", "Small straight", "Large straight", "Yatzy", "Chance" };
        // Chance of the bot keeping its best plan per tier [I].
        public static readonly float[] TierSkill = { .45f, .78f, .97f };

        private readonly int[] _scores;
        private readonly int[] _bonus;
        private readonly int[] _dice = new int[5];
        private readonly bool[] _held = new bool[5];
        private int _players, _tier, _rollsUsed, _current, _round, _starter;
        private bool _vsBot, _multiple, _over;

        public YatzyRefGame(int players, bool vsBot, int tier, bool multipleYatzies, int starter)
        {
            _players = players == 1 ? 1 : 2; _vsBot = _players == 2 && vsBot; _tier = ClampTier(tier); _multiple = multipleYatzies;
            _scores = new int[_players * Combos]; _bonus = new int[_players];
            for (int i = 0; i < _scores.Length; i++) _scores[i] = -1;
            _starter = _players == 2 && starter == 1 ? 1 : 0; _current = _starter;
        }

        public static int ClampTier(int tier) { return tier < 0 ? 0 : tier > 2 ? 2 : tier; }
        public int Players { get { return _players; } }
        public bool Solo { get { return _players == 1; } }
        public bool VsBot { get { return _vsBot; } }
        public int Tier { get { return _tier; } }
        public bool MultipleYatzies { get { return _multiple; } }
        public int Current { get { return _current; } }
        public int RollsUsed { get { return _rollsUsed; } }
        public int RollsLeft { get { return RollsPerTurn - _rollsUsed; } }
        public int Round { get { return _round; } }
        public bool IsOver { get { return _over; } }
        public int Starter { get { return _starter; } }
        public bool IsBot(int seat) { return _vsBot && seat == 1; }
        public int Die(int i) { return _dice[i]; }
        public bool Held(int i) { return _held[i]; }
        public int[] Dice { get { return (int[])_dice.Clone(); } }
        public int Score(int seat, int combo) { return _scores[seat * Combos + combo]; }
        public bool Used(int seat, int combo) { return _scores[seat * Combos + combo] >= 0; }
        public int YatzyBonus(int seat) { return _bonus[seat]; }

        public int UpperSum(int seat) { int s = 0; for (int c = Ones; c <= Sixes; c++) s += Math.Max(0, Score(seat, c)); return s; }
        public bool HasUpperBonus(int seat) { return UpperSum(seat) >= UpperTarget; }
        public int Total(int seat)
        {
            int s = 0; for (int c = 0; c < Combos; c++) s += Math.Max(0, Score(seat, c));
            return s + (HasUpperBonus(seat) ? UpperBonus : 0) + _bonus[seat];
        }
        // 1 = seat 0 wins, 2 = seat 1 wins, 3 = draw, 0 = running / solo.
        public int Result
        {
            get
            {
                if (!_over || _players == 1) return 0;
                int a = Total(0), b = Total(1);
                return a > b ? 1 : b > a ? 2 : 3;
            }
        }

        // ---- scoring ----

        public static int RawScore(int combo, int[] dice)
        {
            var counts = new int[7]; int sum = 0;
            foreach (int d in dice) { counts[d]++; sum += d; }
            int max = 0; bool pair = false, three = false;
            for (int f = 1; f <= 6; f++) { max = Math.Max(max, counts[f]); if (counts[f] == 2) pair = true; if (counts[f] == 3) three = true; }
            switch (combo)
            {
                case ThreeKind: return max >= 3 ? sum : 0;
                case FourKind: return max >= 4 ? sum : 0;
                case FullHouse: return three && pair ? 25 : 0;
                case SmallStraight: return Run(counts) >= 4 ? 30 : 0;
                case LargeStraight: return Run(counts) >= 5 ? 40 : 0;
                case Yatzy: return max == 5 ? 50 : 0;
                case Chance: return sum;
                default: return counts[combo + 1] * (combo + 1);
            }
        }

        private static int Run(int[] counts)
        {
            int best = 0, run = 0;
            for (int f = 1; f <= 6; f++) { run = counts[f] > 0 ? run + 1 : 0; best = Math.Max(best, run); }
            return best;
        }

        public static bool IsYatzy(int[] dice) { for (int i = 1; i < 5; i++) if (dice[i] != dice[0]) return false; return dice[0] > 0; }

        // A further Yatzy while the Yatzy box is filled (multiple Yatzies on).
        public bool JokerActive(int seat, int[] dice) { return _multiple && IsYatzy(dice) && Used(seat, Yatzy); }

        public bool Allowed(int seat, int combo, int[] dice)
        {
            if (Used(seat, combo)) return false;
            if (!JokerActive(seat, dice)) return true;
            int upper = dice[0] - 1;
            if (!Used(seat, upper)) return combo == upper;
            bool lowerOpen = false;
            for (int c = ThreeKind; c < Combos; c++) if (!Used(seat, c)) lowerOpen = true;
            return lowerOpen ? combo >= ThreeKind : true;
        }

        public int ScoreFor(int seat, int combo, int[] dice)
        {
            if (JokerActive(seat, dice))
            {
                if (combo == FullHouse) return 25;
                if (combo == SmallStraight) return 30;
                if (combo == LargeStraight) return 40;
            }
            return RawScore(combo, dice);
        }

        public int Preview(int combo) { return _rollsUsed == 0 ? -1 : ScoreFor(_current, combo, _dice); }

        // ---- turn flow ----

        public bool CanRoll { get { return !_over && _rollsUsed < RollsPerTurn; } }
        public bool CanScore { get { return !_over && _rollsUsed > 0; } }

        public void Roll(int[] values)
        {
            if (!CanRoll) throw new InvalidOperationException("No rolls left.");
            if (values == null || values.Length != 5) throw new ArgumentException("Five dice.");
            if (_rollsUsed == 0) for (int i = 0; i < 5; i++) _held[i] = false;
            for (int i = 0; i < 5; i++)
            {
                if (_held[i]) continue;
                if (values[i] < 1 || values[i] > 6) throw new ArgumentException("Die 1..6.");
                _dice[i] = values[i];
            }
            _rollsUsed++;
        }

        public void Roll(Random rng)
        {
            var v = new int[5]; for (int i = 0; i < 5; i++) v[i] = 1 + rng.Next(6);
            Roll(v);
        }

        public void ToggleHold(int i)
        {
            if (_over || _rollsUsed == 0 || _rollsUsed >= RollsPerTurn) throw new InvalidOperationException("Cannot keep dice now.");
            _held[i] = !_held[i];
        }

        public void SetHolds(bool[] holds)
        {
            if (_over || _rollsUsed == 0) throw new InvalidOperationException("Cannot keep dice now.");
            for (int i = 0; i < 5; i++) _held[i] = holds[i];
        }

        // Scores the combo; returns points written (the Yatzy bonus is separate).
        public int Choose(int combo, out bool gotYatzyBonus)
        {
            gotYatzyBonus = false;
            if (!CanScore) throw new InvalidOperationException("Roll first.");
            if (combo < 0 || combo >= Combos || !Allowed(_current, combo, _dice)) throw new ArgumentException("Combo not available.");
            if (_multiple && IsYatzy(_dice) && Score(_current, Yatzy) == 50) { _bonus[_current] += ExtraYatzyBonus; gotYatzyBonus = true; }
            int points = ScoreFor(_current, combo, _dice);
            _scores[_current * Combos + combo] = points;
            _rollsUsed = 0;
            for (int i = 0; i < 5; i++) _held[i] = false;
            if (_players == 2) { _current = 1 - _current; if (_current == _starter) _round++; }
            else _round++;
            if (_round >= Combos) _over = true;
            return points;
        }

        public int FirstAllowed()
        {
            for (int c = 0; c < Combos; c++) if (Allowed(_current, c, _dice)) return c;
            return -1;
        }

        // ---- bot ----

        private static readonly double[] Baseline = { 1.9, 4.6, 7.5, 10.4, 13.2, 16, 16, 9, 15, 19, 14, 10, 22 };

        // Value of placing these dice in combo now (score above a typical result).
        public double Utility(int seat, int combo, int[] dice)
        {
            int s = ScoreFor(seat, combo, dice);
            double v = s - Baseline[combo];
            if (combo <= Sixes)
            {
                int face = combo + 1, need = UpperTarget - UpperSum(seat);
                if (need > 0)
                {
                    v += (s - 3 * face) * 1.2;          // par 3 of each face keeps the bonus on track
                    if (s >= need) v += 20;
                }
            }
            if (combo == Chance && s < 20) v -= 4;
            if (combo == Yatzy && s == 0) v -= 6;
            if (_multiple && IsYatzy(dice) && Score(seat, Yatzy) == 50) v += ExtraYatzyBonus * .5;
            return v;
        }

        public int BestCombo(int seat, int[] dice, out double value)
        {
            int best = -1; value = double.MinValue;
            for (int c = 0; c < Combos; c++)
            {
                if (!Allowed(seat, c, dice)) continue;
                double u = Utility(seat, c, dice);
                if (u > value) { value = u; best = c; }
            }
            return best;
        }

        // Expected best utility after re-rolling the dice not kept in mask.
        public double ExpectedAfter(int seat, int[] dice, int mask) { return ExpectedAfter(seat, dice, mask, new Dictionary<int, double>()); }

        // cache: best utility per dice multiset (252 kinds) for this decision.
        private double ExpectedAfter(int seat, int[] dice, int mask, Dictionary<int, double> cache)
        {
            var free = new List<int>(); for (int i = 0; i < 5; i++) if ((mask & (1 << i)) == 0) free.Add(i);
            var probe = (int[])dice.Clone(); var counts = new int[7];
            int outcomes = 1; for (int k = 0; k < free.Count; k++) outcomes *= 6;
            double total = 0;
            for (int o = 0; o < outcomes; o++)
            {
                int x = o;
                for (int k = 0; k < free.Count; k++) { probe[free[k]] = 1 + x % 6; x /= 6; }
                for (int f = 1; f <= 6; f++) counts[f] = 0;
                foreach (int d in probe) counts[d]++;
                int key = 0; for (int f = 1; f <= 6; f++) key = key * 6 + counts[f];
                double v;
                if (!cache.TryGetValue(key, out v)) { BestCombo(seat, probe, out v); cache[key] = v; }
                total += v;
            }
            return total / outcomes;
        }

        // Bot decision for the current state: true = roll again with `keep`, false = score `combo`.
        public bool BotPlan(Random rng, out bool[] keep, out int combo)
        {
            keep = new bool[5]; double now; combo = BestCombo(_current, _dice, out now);
            if (_rollsUsed >= RollsPerTurn) { combo = BotCombo(rng); return false; }
            int bestMask = 31; double bestValue = now;
            var options = new List<KeyValuePair<int, double>>(); var cache = new Dictionary<int, double>();
            for (int mask = 0; mask < 31; mask++)
            {
                double v = ExpectedAfter(_current, _dice, mask, cache) + (_rollsUsed == 1 ? 1.5 : 0);
                options.Add(new KeyValuePair<int, double>(mask, v));
                if (v > bestValue) { bestValue = v; bestMask = mask; }
            }
            if (rng.NextDouble() >= TierSkill[_tier])
            {
                // A weaker player: a random plan among the better half.
                options.Sort((a, b) => b.Value.CompareTo(a.Value));
                bestMask = rng.NextDouble() < .3 ? 31 : options[rng.Next(Math.Max(1, options.Count / 2))].Key;
            }
            if (bestMask == 31) { combo = BotCombo(rng); return false; }
            for (int i = 0; i < 5; i++) keep[i] = (bestMask & (1 << i)) != 0;
            return true;
        }

        public int BotCombo(Random rng)
        {
            double v; int best = BestCombo(_current, _dice, out v);
            if (rng.NextDouble() < TierSkill[_tier]) return best;
            var open = new List<int>();
            for (int c = 0; c < Combos; c++) if (Allowed(_current, c, _dice)) open.Add(c);
            open.Sort((a, b) => ScoreFor(_current, b, _dice).CompareTo(ScoreFor(_current, a, _dice)));
            return open[rng.Next(Math.Min(3, open.Count))];
        }

        // ---- save ----

        public void WriteTo(YatzyRefSave save)
        {
            save.version = 1; save.players = _players; save.vsBot = _vsBot; save.tier = _tier; save.multipleYatzies = _multiple;
            save.scores = (int[])_scores.Clone(); save.bonus = (int[])_bonus.Clone(); save.dice = (int[])_dice.Clone();
            save.held = (bool[])_held.Clone(); save.rollsUsed = _rollsUsed; save.current = _current; save.round = _round;
            save.starter = _starter; save.over = _over;
        }

        public static YatzyRefGame FromSave(YatzyRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Save version.");
            if (save.players != 1 && save.players != 2) throw new ArgumentException("Players.");
            if (save.tier < 0 || save.tier > 2) throw new ArgumentException("Tier.");
            var g = new YatzyRefGame(save.players, save.vsBot, save.tier, save.multipleYatzies, save.starter);
            if (save.scores == null || save.scores.Length != g._scores.Length || save.bonus == null || save.bonus.Length != g._players
                || save.dice == null || save.dice.Length != 5 || save.held == null || save.held.Length != 5) throw new ArgumentException("Arrays.");
            if (save.rollsUsed < 0 || save.rollsUsed > RollsPerTurn || save.current < 0 || save.current >= g._players || save.round < 0 || save.round > Combos)
                throw new ArgumentException("Turn.");
            if (save.starter != g._starter) throw new ArgumentException("Starter.");
            for (int i = 0; i < g._scores.Length; i++)
            {
                if (save.scores[i] < -1 || save.scores[i] > 50) throw new ArgumentException("Score.");
                g._scores[i] = save.scores[i];
            }
            for (int p = 0; p < g._players; p++) { if (save.bonus[p] < 0 || save.bonus[p] % ExtraYatzyBonus != 0) throw new ArgumentException("Bonus."); g._bonus[p] = save.bonus[p]; }
            for (int i = 0; i < 5; i++)
            {
                if (save.rollsUsed > 0 && (save.dice[i] < 1 || save.dice[i] > 6)) throw new ArgumentException("Dice.");
                g._dice[i] = save.dice[i]; g._held[i] = save.held[i];
            }
            g._rollsUsed = save.rollsUsed; g._current = save.current; g._round = save.round; g._over = save.over;
            // Filled boxes must match the round: every seat has `round` boxes (+1 for seats already played this round).
            for (int p = 0; p < g._players; p++)
            {
                int filled = 0; for (int c = 0; c < Combos; c++) if (g.Used(p, c)) filled++;
                int expected = g._round + (g._players == 2 && !g._over && ((p == g._starter && g._current != g._starter)) ? 1 : 0);
                if (filled != expected) throw new ArgumentException("Filled boxes.");
            }
            if (g._over != (g._round >= Combos)) throw new ArgumentException("Over flag.");
            return g;
        }
    }
}
