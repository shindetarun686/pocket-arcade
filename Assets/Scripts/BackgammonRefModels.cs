using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Backgammon (87_BACKGAMMON) rules, reimplemented independently from the
    // APK's gameplay data (UIReview/apk-ui-analysis-20261127/87_BACKGAMMON.md).
    // C# 5 only (compiled by the PowerShell model test).
    //   [D] 15 pieces each, two dice, doubles give four moves; a single
    //       opponent piece can be hit and sent to the centre (bar); pieces in
    //       the centre must re-enter in the opponent's home quadrant before any
    //       other piece moves; no landing on two or more opponent pieces; no
    //       move = turn lost; bear off only with every piece home, exact die, or
    //       a higher die when no piece sits on a higher point; ROLL / undo /
    //       COMPLETE turn flow; bot difficulty intervals Easy 0.35-0.65,
    //       Medium 0.65-0.9, Hard 0.9-1.0 with 20 % variation; no doubling cube
    //       or match score in the prefab or the strings.
    //   [I] standard opening position; the "use as many dice as possible /
    //       the larger die if only one" rule; the bot's position evaluation
    //       and the interval value used as the chance of its best sequence.
    // Coordinates: absolute points 1..24 numbered from RED's side; RED (seat 0)
    // moves 24 -> 1 and bears off below 1, BLUE (seat 1) moves 1 -> 24. A
    // player-relative point r (1..24, 25 = centre bar, 0 = borne off) maps to
    // absolute r for RED and 25 - r for BLUE.
    [Serializable]
    public sealed class BackgammonRefSave
    {
        public int version;
        public bool vsBot = true;
        public int tier;
        public int[] red;      // 26: [0] off, [1..24] points, [25] bar (absolute points)
        public int[] blue;
        public int current;
        public int phase;
        public int[] dice;     // remaining dice this turn
        public int die1, die2;
        public int winner = -1;
        public int starter;
        public int moves;
        public float strength;
        public bool counted;
        public int nextStarter;
        public int youWins, botWins, redWins, blueWins;
    }

    public sealed class BackgammonStep
    {
        public int From, To, Die;   // player-relative: From 25 = bar, To 0 = off
        public bool Hit;
        public BackgammonStep(int from, int to, int die, bool hit) { From = from; To = to; Die = die; Hit = hit; }
        public override string ToString() { return From + "/" + To + (Hit ? "*" : ""); }
    }

    public sealed class BackgammonRefGame
    {
        public const int Pieces = 15, Bar = 25, Off = 0;
        public const int PhaseRoll = 0, PhaseMove = 1;
        public static readonly float[] TierLow = { .35f, .65f, .9f };
        public static readonly float[] TierHigh = { .65f, .9f, 1f };
        public const float VariationPercentage = .2f;

        // _n[seat][r] counts in player-relative coordinates.
        private readonly int[][] _n = { new int[26], new int[26] };
        private readonly List<int> _dice = new List<int>();
        private readonly List<BackgammonStep> _turnSteps = new List<BackgammonStep>();
        private bool _vsBot;
        private int _tier, _current, _phase, _winner, _starter, _moves, _die1, _die2;
        private float _strength;

        public BackgammonRefGame(bool vsBot, int tier, int starter, Random rng)
        {
            _vsBot = vsBot; _tier = ClampTier(tier);
            for (int s = 0; s < 2; s++) { _n[s][24] = 2; _n[s][13] = 5; _n[s][8] = 3; _n[s][6] = 5; }
            _starter = starter == 1 ? 1 : 0; _current = _starter; _winner = -1; _phase = PhaseRoll;
            _strength = TierLow[_tier] + (float)rng.NextDouble() * (TierHigh[_tier] - TierLow[_tier]);
        }

        private BackgammonRefGame() { }

        public static int ClampTier(int tier) { return tier < 0 ? 0 : tier > 2 ? 2 : tier; }
        public bool VsBot { get { return _vsBot; } }
        public int Tier { get { return _tier; } }
        public int Current { get { return _current; } }
        public int Phase { get { return _phase; } }
        public int Winner { get { return _winner; } }
        public bool IsOver { get { return _winner >= 0; } }
        public int Starter { get { return _starter; } }
        public int Moves { get { return _moves; } }
        public float Strength { get { return _strength; } }
        public int Die1 { get { return _die1; } }
        public int Die2 { get { return _die2; } }
        public bool IsDouble { get { return _die1 > 0 && _die1 == _die2; } }
        public List<int> RemainingDice { get { return new List<int>(_dice); } }
        public int StepsThisTurn { get { return _turnSteps.Count; } }

        public static int Absolute(int seat, int relative) { return seat == 0 ? relative : 25 - relative; }
        public static int Relative(int seat, int absolute) { return seat == 0 ? absolute : 25 - absolute; }
        public int CountRel(int seat, int relative) { return _n[seat][relative]; }
        public int CountAt(int seat, int absolute) { return _n[seat][Relative(seat, absolute)]; }
        public int OnBar(int seat) { return _n[seat][Bar]; }
        public int BorneOff(int seat) { return _n[seat][Off]; }
        public int Pips(int seat) { int p = 0; for (int r = 1; r <= 25; r++) p += r * _n[seat][r]; return p; }

        // ---- turn flow ----

        public void Roll(int d1, int d2)
        {
            if (IsOver || _phase != PhaseRoll) throw new InvalidOperationException("Not waiting for a roll.");
            if (d1 < 1 || d1 > 6 || d2 < 1 || d2 > 6) throw new ArgumentException("Dice 1..6.");
            _die1 = d1; _die2 = d2; _dice.Clear(); _turnSteps.Clear();
            _dice.Add(d1); _dice.Add(d2);
            if (d1 == d2) { _dice.Add(d1); _dice.Add(d1); }
            _phase = PhaseMove;
        }

        public bool CanComplete { get { return _phase == PhaseMove && !IsOver && LegalSteps().Count == 0; } }
        public bool HasAnyMove { get { return LegalSteps().Count > 0; } }

        // Ends the turn (COMPLETE, or a turn with no legal move).
        public void Complete()
        {
            if (_phase != PhaseMove || IsOver) throw new InvalidOperationException("Not in a turn.");
            if (LegalSteps().Count > 0) throw new InvalidOperationException("Moves remain.");
            _current = 1 - _current; _phase = PhaseRoll; _dice.Clear(); _turnSteps.Clear(); _die1 = _die2 = 0;
        }

        public bool CanUndo { get { return _phase == PhaseMove && _turnSteps.Count > 0 && !IsOver; } }

        public BackgammonStep Undo()
        {
            if (!CanUndo) throw new InvalidOperationException("Nothing to undo.");
            var step = _turnSteps[_turnSteps.Count - 1];
            _turnSteps.RemoveAt(_turnSteps.Count - 1);
            UndoRaw(_current, step);
            _dice.Add(step.Die); _moves--;
            return step;
        }

        public BackgammonStep Apply(int from, int die)
        {
            foreach (var s in LegalSteps())
                if (s.From == from && s.Die == die) return Apply(s);
            throw new ArgumentException("Illegal step " + from + " by " + die + ".");
        }

        private BackgammonStep Apply(BackgammonStep step)
        {
            ApplyRaw(_current, step);
            _dice.Remove(step.Die); _turnSteps.Add(step); _moves++;
            if (_n[_current][Off] == Pieces) { _winner = _current; _phase = PhaseRoll; _dice.Clear(); }
            return step;
        }

        private void ApplyRaw(int seat, BackgammonStep step)
        {
            _n[seat][step.From]--; _n[seat][step.To]++;
            if (step.Hit) { int opp = 1 - seat; _n[opp][25 - step.To]--; _n[opp][Bar]++; }
        }

        private void UndoRaw(int seat, BackgammonStep step)
        {
            _n[seat][step.To]--; _n[seat][step.From]++;
            if (step.Hit) { int opp = 1 - seat; _n[opp][Bar]--; _n[opp][25 - step.To]++; }
        }

        // ---- move generation ----

        private bool AllHome(int seat)
        {
            if (_n[seat][Bar] > 0) return false;
            for (int r = 7; r <= 24; r++) if (_n[seat][r] > 0) return false;
            return true;
        }

        private BackgammonStep Single(int seat, int from, int die)
        {
            if (_n[seat][from] <= 0) return null;
            if (_n[seat][Bar] > 0 && from != Bar) return null;
            int to = from - die, opp = 1 - seat;
            if (to >= 1)
            {
                int there = _n[opp][25 - to];
                if (there >= 2) return null;
                return new BackgammonStep(from, to, die, there == 1);
            }
            if (!AllHome(seat)) return null;
            if (to == 0) return new BackgammonStep(from, Off, die, false);
            for (int r = from + 1; r <= 6; r++) if (_n[seat][r] > 0) return null;
            return new BackgammonStep(from, Off, die, false);
        }

        private List<BackgammonStep> SinglesFor(int seat, List<int> dice)
        {
            var list = new List<BackgammonStep>(); var seen = new HashSet<int>();
            foreach (int d in dice)
            {
                if (!seen.Add(d)) continue;
                for (int r = 25; r >= 1; r--) { var s = Single(seat, r, d); if (s != null) list.Add(s); }
            }
            return list;
        }

        private int MaxDepth(int seat, List<int> dice)
        {
            if (dice.Count == 0) return 0;
            int best = 0;
            foreach (var s in SinglesFor(seat, dice))
            {
                ApplyRaw(seat, s); var rest = new List<int>(dice); rest.Remove(s.Die);
                int depth = 1 + MaxDepth(seat, rest);
                UndoRaw(seat, s);
                if (depth > best) best = depth;
                if (best == dice.Count) break;
            }
            return best;
        }

        // Steps allowed now: each must begin a sequence that uses as many dice
        // as possible; with one usable die out of two, the larger one [I standard].
        public List<BackgammonStep> LegalSteps()
        {
            var result = new List<BackgammonStep>();
            if (_phase != PhaseMove || IsOver || _dice.Count == 0) return result;
            int seat = _current;
            var singles = SinglesFor(seat, _dice);
            if (singles.Count == 0) return result;
            int max = 0; var depths = new int[singles.Count];
            for (int i = 0; i < singles.Count; i++)
            {
                var s = singles[i]; ApplyRaw(seat, s); var rest = new List<int>(_dice); rest.Remove(s.Die);
                depths[i] = 1 + MaxDepth(seat, rest); UndoRaw(seat, s);
                if (depths[i] > max) max = depths[i];
            }
            int largest = 0;
            if (max == 1 && _dice.Count == 2 && _dice[0] != _dice[1])
                for (int i = 0; i < singles.Count; i++) largest = Math.Max(largest, singles[i].Die);
            for (int i = 0; i < singles.Count; i++)
                if (depths[i] == max && (largest == 0 || singles[i].Die == largest)) result.Add(singles[i]);
            return result;
        }

        public List<int> SelectableFrom()
        {
            var list = new List<int>();
            foreach (var s in LegalSteps()) if (!list.Contains(s.From)) list.Add(s.From);
            return list;
        }

        public List<BackgammonStep> StepsFrom(int from)
        {
            var list = new List<BackgammonStep>();
            foreach (var s in LegalSteps()) if (s.From == from) list.Add(s);
            return list;
        }

        // ---- bot ----

        // Every full sequence for the current dice (distinct end positions).
        public List<List<BackgammonStep>> Sequences()
        {
            var all = new List<List<BackgammonStep>>(); var seen = new HashSet<string>();
            Collect(new List<BackgammonStep>(), all, seen);
            return all;
        }

        private void Collect(List<BackgammonStep> path, List<List<BackgammonStep>> all, HashSet<string> seen)
        {
            var steps = LegalSteps();
            if (steps.Count == 0 || IsOver)
            {
                if (path.Count > 0 && seen.Add(Key())) all.Add(new List<BackgammonStep>(path));
                return;
            }
            var tried = new HashSet<string>();
            foreach (var s in steps)
            {
                if (!tried.Add(s.From + ":" + s.Die)) continue;
                int winner = _winner, phase = _phase; var diceBefore = new List<int>(_dice);
                Apply(s); path.Add(s);
                Collect(path, all, seen);
                path.RemoveAt(path.Count - 1);
                _turnSteps.RemoveAt(_turnSteps.Count - 1);
                UndoRaw(_current, s); _moves--;
                _dice.Clear(); _dice.AddRange(diceBefore); _winner = winner; _phase = phase;
            }
        }

        private string Key()
        {
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < 2; s++) for (int r = 0; r < 26; r++) sb.Append((char)('a' + _n[s][r]));
            return sb.ToString();
        }

        public double Evaluate(int seat)
        {
            int opp = 1 - seat;
            if (_n[seat][Off] == Pieces) return 10000;
            double v = (Pips(opp) - Pips(seat)) * 1.0;
            v += _n[opp][Bar] * 9 - _n[seat][Bar] * 9;
            v += (_n[seat][Off] - _n[opp][Off]) * 3;
            int run = 0, bestRun = 0;
            for (int r = 1; r <= 24; r++)
            {
                int c = _n[seat][r];
                if (c >= 2) { v += r <= 6 ? 4.5 : r <= 11 ? 3 : 1.5; run++; if (run > bestRun) bestRun = run; }
                else run = 0;
                if (c == 1)
                {
                    int shots = 0;
                    // Opponent pieces "behind" this blot from the opponent's direction (they move towards our high points).
                    int oppRel = 25 - r;
                    for (int k = 1; k <= 12; k++)
                    {
                        int from = oppRel + k; if (from > 25) break;
                        shots += _n[opp][from] > 0 ? (k <= 6 ? 3 : 1) : 0;
                    }
                    bool racing = Pips(seat) + Pips(opp) > 0 && ContactOver(seat);
                    if (!racing) v -= 2 + shots * (r <= 6 ? 1.6 : 1.1);
                }
            }
            v += bestRun >= 3 ? bestRun * 2.5 : 0;
            return v;
        }

        // True when no contact remains (every own piece past every opponent piece).
        private bool ContactOver(int seat)
        {
            int opp = 1 - seat, myBack = 0, oppBackAbsFromMe = 26;
            for (int r = 25; r >= 0; r--) if (_n[seat][r] > 0) { myBack = r; break; }
            for (int r = 25; r >= 0; r--) if (_n[opp][r] > 0) { oppBackAbsFromMe = 25 - r; break; }
            return myBack < oppBackAbsFromMe;
        }

        public List<BackgammonStep> ChooseBotSequence(Random rng)
        {
            var all = Sequences();
            if (all.Count == 0) return new List<BackgammonStep>();
            float strength = _strength * (1 + VariationPercentage * (float)(rng.NextDouble() * 2 - 1));
            int seat = _current, best = 0; double bestValue = double.MinValue;
            for (int i = 0; i < all.Count; i++)
            {
                foreach (var s in all[i]) ApplyRaw(seat, s);
                double v = Evaluate(seat) + rng.NextDouble() * .01;
                for (int k = all[i].Count - 1; k >= 0; k--) UndoRaw(seat, all[i][k]);
                if (v > bestValue) { bestValue = v; best = i; }
            }
            if (rng.NextDouble() < strength) return all[best];
            return all[rng.Next(all.Count)];
        }

        // ---- save ----

        public void WriteTo(BackgammonRefSave save)
        {
            save.version = 1; save.vsBot = _vsBot; save.tier = _tier;
            save.red = new int[26]; save.blue = new int[26];
            // Mid-turn steps are not saved: a reload restarts the turn with the same dice.
            var n = new int[2][]; n[0] = (int[])_n[0].Clone(); n[1] = (int[])_n[1].Clone();
            for (int k = _turnSteps.Count - 1; k >= 0; k--)
            {
                var st = _turnSteps[k]; int seat = _current, opp = 1 - seat;
                n[seat][st.To]--; n[seat][st.From]++;
                if (st.Hit) { n[opp][Bar]--; n[opp][25 - st.To]++; }
            }
            for (int r = 0; r < 26; r++)
            {
                save.red[r == Bar ? 25 : r] = n[0][r];
                save.blue[r == Bar ? 25 : r == Off ? 0 : 25 - r] = n[1][r];
            }
            save.current = _current; save.phase = _winner >= 0 ? PhaseRoll : _phase;
            save.die1 = _phase == PhaseMove ? _die1 : 0; save.die2 = _phase == PhaseMove ? _die2 : 0;
            save.dice = null; save.winner = _winner; save.starter = _starter; save.moves = _moves - _turnSteps.Count; save.strength = _strength;
        }

        public static BackgammonRefGame FromSave(BackgammonRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Save version.");
            if (save.red == null || save.blue == null || save.red.Length != 26 || save.blue.Length != 26) throw new ArgumentException("Board.");
            if (save.tier < 0 || save.tier > 2) throw new ArgumentException("Tier.");
            if (save.current < 0 || save.current > 1 || save.starter < 0 || save.starter > 1) throw new ArgumentException("Seat.");
            if (save.phase < 0 || save.phase > 1) throw new ArgumentException("Phase.");
            if (save.strength < 0 || save.strength > 1 || save.moves < 0) throw new ArgumentException("Values.");
            var g = new BackgammonRefGame();
            int[] tr = new int[2];
            for (int a = 0; a < 26; a++)
            {
                if (save.red[a] < 0 || save.blue[a] < 0) throw new ArgumentException("Negative count.");
                g._n[0][a] = save.red[a];
                g._n[1][a == 25 ? Bar : a == 0 ? Off : 25 - a] = save.blue[a];
                tr[0] += save.red[a]; tr[1] += save.blue[a];
            }
            if (tr[0] != Pieces || tr[1] != Pieces) throw new ArgumentException("Piece count.");
            for (int a = 1; a <= 24; a++) if (save.red[a] > 0 && save.blue[a] > 0) throw new ArgumentException("Shared point.");
            g._vsBot = save.vsBot; g._tier = save.tier; g._current = save.current; g._starter = save.starter;
            g._moves = save.moves; g._strength = save.strength; g._phase = PhaseRoll; g._winner = -1;
            for (int s = 0; s < 2; s++) if (g._n[s][Off] == Pieces) { if (g._winner >= 0) throw new ArgumentException("Two winners."); g._winner = s; }
            if (save.winner != g._winner) throw new ArgumentException("Winner.");
            if (save.phase == PhaseMove && g._winner < 0)
            {
                if (save.die1 < 1 || save.die1 > 6 || save.die2 < 1 || save.die2 > 6) throw new ArgumentException("Dice.");
                g.Roll(save.die1, save.die2);
            }
            return g;
        }
    }
}
