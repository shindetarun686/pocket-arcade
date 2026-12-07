using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Dominoes (107_DOMINO) rules, independently implemented. The original APK
    // is used only as a gameplay guide (evidence sheet
    // UIReview/apk-ui-analysis-20261127/107_DOMINO.md).
    // [D] double-six set (28 DominoPieceControllers), two players (you vs a
    //   bot, canPlayVsHuman 0), 7 dominoes each, a boneyard, the highest
    //   double starts, a spinner with four sides (Up/Right/Down/Left; the
    //   up/down sides open once both left and right are used), placing scores
    //   the sum of the open ends when it is a multiple of 5, blocked players
    //   draw until they can play and pass when the boneyard is empty, a round
    //   ends when a hand is empty or both players are blocked, each player
    //   then also scores the pips left in the opponent's hand, rounds continue
    //   to a target score, three bot tiers with difficulty intervals
    //   Easy 0.1-0.4 / Medium 0.5-0.75 / Hard 0.75-1.0 and 20 % variation,
    //   board legs turning after [2,3,2,3] then [8,7,8,7] pieces per side.
    // [D] target score (match pass 2026-11-30): the tutorial prefab's
    //   DominoTutorialABBasedEnabler switches between GoalScore150 / 200 / 250
    //   / 300 (and matching end-row values), with the 150 objects active by
    //   default; the "100" in the round popup note is only the prefab's
    //   placeholder text (overwritten at runtime by targetScoreText). We use
    //   150; which A/B variant a live install receives stays [?].
    // [I] our own design: doubles counted twice at an open end, the spinner
    //   counted once (both halves) while one of its long sides is still open,
    //   opening with the highest piece when nobody holds a double, a tie at
    //   the target plays another round, the bot's move choice, layout corner
    //   geometry. Written for C# 5 (model test compiler); one seeded Random.
    [Serializable]
    public sealed class DominoRefSave
    {
        public int version = 1;
        public int tier;
        public int[] hand0;
        public int[] hand1;
        public int[] boneyard;
        public int root = -1;
        public int[] branchTiles;      // tile ids, branch by branch
        public int[] branchCounts;     // 4 counts
        public int current;
        public int passes;
        public int[] scores;
        public int[] roundScores;
        public int round;
        public int winner = -1;
        public bool roundOver;
        public int seed;
        public float difficulty;
        public int target;
        public int[] wins;
    }

    public struct DominoRefMove
    {
        public int Tile, Branch;
        public DominoRefMove(int tile, int branch) { Tile = tile; Branch = branch; }
    }

    // A tile in the layout (board units: a domino is 2 x 1).
    public struct DominoRefPlaced
    {
        public int Tile;
        public float X, Y;              // centre
        public bool Vertical;           // long axis vertical
        public bool Flip;               // first pip value at the far (outward) end when false
        public int Near, Far;           // pip value touching the chain / open value
        public bool NearFirst;          // the near half is the top (vertical) / left (horizontal) half
    }

    public static class DominoRefTiles
    {
        public const int Count = 28;
        private static int[] _a, _b;
        private static void Build()
        {
            if (_a != null) return;
            _a = new int[Count]; _b = new int[Count];
            int k = 0;
            for (int i = 0; i <= 6; i++) for (int j = i; j <= 6; j++) { _a[k] = i; _b[k] = j; k++; }
        }
        public static int A(int id) { Build(); return _a[id]; }
        public static int B(int id) { Build(); return _b[id]; }
        public static int Pips(int id) { return A(id) + B(id); }
        public static bool IsDouble(int id) { return A(id) == B(id); }
        public static bool Has(int id, int v) { return A(id) == v || B(id) == v; }
        public static int Other(int id, int v) { return A(id) == v ? B(id) : A(id); }
        public static int Id(int a, int b)
        {
            if (a > b) { int t = a; a = b; b = t; }
            Build();
            for (int i = 0; i < Count; i++) if (_a[i] == a && _b[i] == b) return i;
            throw new ArgumentException("tile");
        }
    }

    public sealed class DominoRefBoard
    {
        public const int Up = 0, Right = 1, Down = 2, Left = 3;
        public static readonly int[] FirstTurn = { 2, 3, 2, 3 };    // [D] turnAfterSizeFirstTurn
        public static readonly int[] SecondTurn = { 8, 7, 8, 7 };   // [D] turnAfterSizeSecondTurn
        public int Root = -1;
        public readonly List<int>[] Branches = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        public readonly List<int>[] Values = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };   // open value after each tile

        public bool Empty { get { return Root < 0; } }
        public bool Spinner { get { return Root >= 0 && DominoRefTiles.IsDouble(Root); } }
        public int Count { get { int n = Root >= 0 ? 1 : 0; foreach (var b in Branches) n += b.Count; return n; } }

        public bool SidesOpen { get { return Spinner && Branches[Left].Count > 0 && Branches[Right].Count > 0; } }

        public bool Active(int branch)
        {
            if (Root < 0) return false;
            if (branch == Left || branch == Right) return true;
            return SidesOpen;
        }

        // Value a new tile must match on this branch.
        public int EndValue(int branch)
        {
            var v = Values[branch];
            if (v.Count > 0) return v[v.Count - 1];
            if (branch == Left) return DominoRefTiles.A(Root);
            if (branch == Right) return DominoRefTiles.B(Root);
            return DominoRefTiles.A(Root);
        }

        public bool CanPlay(int tile, int branch)
        {
            if (Root < 0) return false;
            if (!Active(branch)) return false;
            return DominoRefTiles.Has(tile, EndValue(branch));
        }

        public void SetRoot(int tile) { Root = tile; foreach (var b in Branches) b.Clear(); foreach (var v in Values) v.Clear(); }

        public void Play(int tile, int branch)
        {
            if (!CanPlay(tile, branch)) throw new ArgumentException("move");
            int end = EndValue(branch);
            Branches[branch].Add(tile);
            Values[branch].Add(DominoRefTiles.Other(tile, end));
        }

        // Sum of the open ends (see the class notes for the double / spinner rule).
        public int Points()
        {
            if (Root < 0) return 0;
            int sum = 0;
            if (Spinner)
            {
                int pip = DominoRefTiles.A(Root);
                if (Branches[Left].Count == 0 || Branches[Right].Count == 0) sum += pip * 2;
                for (int b = 0; b < 4; b++)
                {
                    if (Branches[b].Count == 0) continue;
                    sum += EndCount(b);
                }
                return sum;
            }
            for (int b = 0; b < 4; b++)
            {
                if (b == Up || b == Down) continue;
                if (Branches[b].Count == 0) sum += EndValue(b);
                else sum += EndCount(b);
            }
            return sum;
        }

        private int EndCount(int b)
        {
            var list = Branches[b];
            int last = list[list.Count - 1];
            return DominoRefTiles.IsDouble(last) ? DominoRefTiles.Pips(last) : Values[b][Values[b].Count - 1];
        }

        public static int Scoring(int points) { return points > 0 && points % 5 == 0 ? points : 0; }

        public int PointsIf(int tile, int branch)
        {
            var copy = Clone();
            copy.Play(tile, branch);
            return copy.Points();
        }

        public DominoRefBoard Clone()
        {
            var c = new DominoRefBoard();
            c.Root = Root;
            for (int b = 0; b < 4; b++) { c.Branches[b].AddRange(Branches[b]); c.Values[b].AddRange(Values[b]); }
            return c;
        }

        // ---- layout: pinwheel snake, every leg turning clockwise ----

        private static void Dir(int branch, out int dx, out int dy)
        {
            switch (branch) { case Up: dx = 0; dy = 1; break; case Right: dx = 1; dy = 0; break; case Down: dx = 0; dy = -1; break; default: dx = -1; dy = 0; break; }
        }

        public List<DominoRefPlaced> Layout()
        {
            var result = new List<DominoRefPlaced>();
            if (Root < 0) return result;
            bool spinner = Spinner;
            var root = new DominoRefPlaced();
            root.Tile = Root; root.X = 0; root.Y = 0; root.Vertical = spinner; root.Near = DominoRefTiles.A(Root); root.Far = DominoRefTiles.B(Root); root.NearFirst = true;
            result.Add(root);
            for (int b = 0; b < 4; b++)
            {
                if (Branches[b].Count == 0) continue;
                int dx, dy; Dir(b, out dx, out dy);
                // Open edge of the root on this side.
                float halfAlong = (b == Left || b == Right) ? (spinner ? .5f : 1f) : (spinner ? 1f : .5f);
                float px = dx * halfAlong, py = dy * halfAlong;
                float sideHalf = (b == Left || b == Right) ? (spinner ? 1f : .5f) : (spinner ? .5f : 1f);
                int leg = 0, turns = 0;
                int prevEnd = EndValueBefore(b, 0);
                for (int i = 0; i < Branches[b].Count; i++)
                {
                    int tile = Branches[b][i];
                    int limit = turns == 0 ? FirstTurn[b] : SecondTurn[b];
                    bool turnNow = turns < 2 && leg >= limit;
                    if (turnNow)
                    {
                        // Clockwise turn: (dx, dy) -> (dy, -dx).
                        int ndx = dy, ndy = -dx;
                        // New leg starts beside the last tile's end half.
                        px = px - dx * .5f + ndx * sideHalf;
                        py = py - dy * .5f + ndy * sideHalf;
                        dx = ndx; dy = ndy; leg = 0; turns++;
                    }
                    bool dbl = DominoRefTiles.IsDouble(tile);
                    bool cross = dbl && !turnNow;       // doubles lie across the line, except right after a turn
                    float along = cross ? 1f : 2f;
                    var p = new DominoRefPlaced();
                    p.Tile = tile;
                    p.X = px + dx * along / 2; p.Y = py + dy * along / 2;
                    bool alongVertical = dx == 0;
                    p.Vertical = cross ? !alongVertical : alongVertical;
                    p.Near = prevEnd; p.Far = DominoRefTiles.Other(tile, prevEnd);
                    p.NearFirst = cross || (alongVertical ? dy < 0 : dx > 0);
                    result.Add(p);
                    px += dx * along; py += dy * along;
                    sideHalf = cross ? 1f : .5f;
                    prevEnd = p.Far;
                    leg++;
                }
            }
            return result;
        }

        private int EndValueBefore(int branch, int index)
        {
            if (index > 0) return Values[branch][index - 1];
            if (branch == Left) return DominoRefTiles.A(Root);
            if (branch == Right) return DominoRefTiles.B(Root);
            return DominoRefTiles.A(Root);
        }

        // Where a tile played on `branch` would go (centre + orientation), for placeholders.
        public DominoRefPlaced Preview(int tile, int branch)
        {
            var copy = Clone();
            copy.Play(tile, branch);
            var layout = copy.Layout();
            // The last tile of that branch is the preview.
            int index = 1;
            for (int b = 0; b < branch; b++) index += copy.Branches[b].Count;
            index += copy.Branches[branch].Count - 1;
            return layout[index];
        }
    }

    public sealed class DominoRefMatch
    {
        public const int Tiers = 3;
        public const int HandSize = 7;
        public const int DefaultTarget = 150;
        public static readonly float[] TierLow = { .1f, .5f, .75f };
        public static readonly float[] TierHigh = { .4f, .75f, 1f };
        public const float Variation = .2f;

        public int Tier;
        public readonly List<int>[] Hands = { new List<int>(), new List<int>() };
        public readonly List<int> Boneyard = new List<int>();
        public DominoRefBoard Board = new DominoRefBoard();
        public int Current;                 // 0 = you (red, bottom), 1 = bot (blue, top)
        public int Passes;                  // consecutive passes
        public int[] Scores = new int[2];
        public int[] RoundScores = new int[2];
        public int[] HandBonus = new int[2];  // points from the rival's hand at the end of the round
        public int Round = 1;
        public int Winner = -1;
        public bool RoundOver;
        public int Seed;
        public float Difficulty;
        public int Target = DefaultTarget;
        public int[] Wins = new int[2];
        public int LastPoints;              // points scored by the last placement
        public int LastPlayer = -1;
        public DominoRefMove LastMove = new DominoRefMove(-1, -1);
        private Random _random;

        public bool Over { get { return Winner >= 0; } }

        public static DominoRefMatch New(int tier, int seed)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("tier");
            var m = new DominoRefMatch();
            m.Tier = tier; m.Seed = seed; m._random = new Random(seed);
            m.Difficulty = TierLow[tier] + (float)m._random.NextDouble() * (TierHigh[tier] - TierLow[tier]);
            m.Deal();
            return m;
        }

        // Shuffle, deal 7 each, the holder of the highest double opens with it.
        public void Deal()
        {
            var ids = new List<int>();
            for (int i = 0; i < DominoRefTiles.Count; i++) ids.Add(i);
            for (int i = ids.Count - 1; i > 0; i--) { int k = _random.Next(i + 1); int t = ids[i]; ids[i] = ids[k]; ids[k] = t; }
            Hands[0].Clear(); Hands[1].Clear(); Boneyard.Clear();
            for (int i = 0; i < HandSize; i++) { Hands[0].Add(ids[i]); Hands[1].Add(ids[HandSize + i]); }
            for (int i = HandSize * 2; i < ids.Count; i++) Boneyard.Add(ids[i]);
            Board = new DominoRefBoard();
            Passes = 0; RoundOver = false; RoundScores[0] = RoundScores[1] = 0; HandBonus[0] = HandBonus[1] = 0;
            LastPoints = 0; LastPlayer = -1; LastMove = new DominoRefMove(-1, -1);
            int opener, tile;
            Opening(out opener, out tile);
            Hands[opener].Remove(tile);
            Board.SetRoot(tile);
            Award(opener, DominoRefBoard.Scoring(Board.Points()));
            LastPlayer = opener; LastMove = new DominoRefMove(tile, -1);
            Current = 1 - opener;
        }

        public void Opening(out int player, out int tile)
        {
            player = 0; tile = -1; int best = -1;
            for (int p = 0; p < 2; p++)
                foreach (int t in Hands[p])
                    if (DominoRefTiles.IsDouble(t) && DominoRefTiles.A(t) > best) { best = DominoRefTiles.A(t); player = p; tile = t; }
            if (tile >= 0) return;
            best = -1;
            for (int p = 0; p < 2; p++)
                foreach (int t in Hands[p])
                {
                    int v = DominoRefTiles.Pips(t) * 10 + Math.Max(DominoRefTiles.A(t), DominoRefTiles.B(t));
                    if (v > best) { best = v; player = p; tile = t; }
                }
        }

        private void Award(int player, int points)
        {
            LastPoints = points;
            if (points <= 0) return;
            Scores[player] += points; RoundScores[player] += points;
        }

        public List<DominoRefMove> Moves(int player)
        {
            var list = new List<DominoRefMove>();
            foreach (int t in Hands[player])
                for (int b = 0; b < 4; b++)
                {
                    if (!Board.CanPlay(t, b)) continue;
                    // Same end value on two branches with an empty spinner side: both are offered (different scores).
                    list.Add(new DominoRefMove(t, b));
                }
            return list;
        }

        public bool CanPlay(int player) { return Moves(player).Count > 0; }
        public bool MustDraw(int player) { return !CanPlay(player) && Boneyard.Count > 0; }

        // Draws one domino for a blocked player. Returns the tile or -1.
        public int Draw(int player)
        {
            if (Over || RoundOver || player != Current || CanPlay(player) || Boneyard.Count == 0) return -1;
            int t = Boneyard[Boneyard.Count - 1];
            Boneyard.RemoveAt(Boneyard.Count - 1);
            Hands[player].Add(t);
            return t;
        }

        // Pass when blocked with an empty boneyard. Returns true if the round ended (both blocked).
        public bool Pass(int player)
        {
            if (Over || RoundOver || player != Current || CanPlay(player) || Boneyard.Count > 0) throw new InvalidOperationException("pass");
            Passes++;
            LastPoints = 0;
            if (Passes >= 2) { EndRound(); return true; }
            Current = 1 - player;
            return false;
        }

        // Places a domino; returns the points scored.
        public int Play(int player, int tile, int branch)
        {
            if (Over || RoundOver || player != Current) throw new InvalidOperationException("turn");
            if (!Hands[player].Contains(tile) || !Board.CanPlay(tile, branch)) throw new ArgumentException("move");
            Hands[player].Remove(tile);
            Board.Play(tile, branch);
            Passes = 0;
            int points = DominoRefBoard.Scoring(Board.Points());
            Award(player, points);
            LastPlayer = player; LastMove = new DominoRefMove(tile, branch);
            if (Hands[player].Count == 0) EndRound();
            else Current = 1 - player;
            return points;
        }

        public static int HandPips(List<int> hand) { int n = 0; foreach (int t in hand) n += DominoRefTiles.Pips(t); return n; }

        private void EndRound()
        {
            RoundOver = true;
            // Each player also scores the pips left in the rival's hand.
            for (int p = 0; p < 2; p++)
            {
                HandBonus[p] = HandPips(Hands[1 - p]);
                Scores[p] += HandBonus[p]; RoundScores[p] += HandBonus[p];
            }
            if ((Scores[0] >= Target || Scores[1] >= Target) && Scores[0] != Scores[1])
            {
                Winner = Scores[0] > Scores[1] ? 0 : 1;
                Wins[Winner]++;
            }
        }

        public void NextRound()
        {
            if (!RoundOver || Over) throw new InvalidOperationException("round");
            Round++;
            Deal();
        }

        public DominoRefMatch Rematch()
        {
            var m = New(Tier, Seed + 104729);
            m.Wins = new[] { Wins[0], Wins[1] };
            m.Target = Target;
            return m;
        }

        // ---- bot ----

        public float MoveDifficulty()
        {
            float v = Difficulty * (1 + Variation * (float)(_random.NextDouble() * 2 - 1));
            return Math.Max(0f, Math.Min(1f, v));
        }

        // Heuristic value of a move for `player` (higher is better).
        public double Value(int player, DominoRefMove move, bool lookAhead)
        {
            var board = Board.Clone();
            board.Play(move.Tile, move.Branch);
            int points = DominoRefBoard.Scoring(board.Points());
            double v = points * 10 + DominoRefTiles.Pips(move.Tile) * 1.5;
            if (DominoRefTiles.IsDouble(move.Tile)) v += 4;
            if (Hands[player].Count == 1) v += 200;                   // domino out
            // Keep options: count own tiles still playable afterwards.
            int options = 0;
            foreach (int t in Hands[player])
            {
                if (t == move.Tile) continue;
                for (int b = 0; b < 4; b++) if (board.CanPlay(t, b)) { options++; break; }
            }
            v += options * 2;
            if (lookAhead)
            {
                // Rival's best scoring reply over the tiles it could hold (unknown to us: all unseen tiles).
                int worst = 0;
                var seen = new HashSet<int>(Hands[player]);
                for (int t = 0; t < DominoRefTiles.Count; t++)
                {
                    if (seen.Contains(t) || IsOnBoard(t) || t == move.Tile) continue;
                    for (int b = 0; b < 4; b++)
                    {
                        if (!board.CanPlay(t, b)) continue;
                        int p = DominoRefBoard.Scoring(board.PointsIf(t, b));
                        if (p > worst) worst = p;
                    }
                }
                v -= worst * 4;
            }
            return v;
        }

        private bool IsOnBoard(int tile)
        {
            if (Board.Root == tile) return true;
            foreach (var b in Board.Branches) if (b.Contains(tile)) return true;
            return false;
        }

        // With probability = difficulty the bot plays its best move (the Hard
        // tier also looks at the rival's best reply), otherwise a random legal one.
        public DominoRefMove ChooseBot()
        {
            var moves = Moves(Current);
            if (moves.Count == 0) throw new InvalidOperationException("blocked");
            float d = MoveDifficulty();
            if (_random.NextDouble() >= d) return moves[_random.Next(moves.Count)];
            bool look = Tier == 2;
            DominoRefMove best = moves[0]; double bestValue = double.MinValue;
            foreach (var m in moves)
            {
                double v = Value(Current, m, look);
                if (v > bestValue) { bestValue = v; best = m; }
            }
            return best;
        }

        // Plays the whole bot turn (draws until playable, plays or passes). Returns a log string.
        public string BotTurn()
        {
            int me = Current;
            int drawn = 0;
            while (MustDraw(me)) { Draw(me); drawn++; }
            if (!CanPlay(me)) { Pass(me); return "pass drawn=" + drawn; }
            var move = ChooseBot();
            int points = Play(me, move.Tile, move.Branch);
            return "play " + DominoRefTiles.A(move.Tile) + "-" + DominoRefTiles.B(move.Tile) + " branch=" + move.Branch + " points=" + points + " drawn=" + drawn;
        }

        // ---- saves ----

        public DominoRefSave ToSave()
        {
            var s = new DominoRefSave();
            s.tier = Tier; s.hand0 = Hands[0].ToArray(); s.hand1 = Hands[1].ToArray(); s.boneyard = Boneyard.ToArray();
            s.root = Board.Root;
            var tiles = new List<int>(); s.branchCounts = new int[4];
            for (int b = 0; b < 4; b++) { tiles.AddRange(Board.Branches[b]); s.branchCounts[b] = Board.Branches[b].Count; }
            s.branchTiles = tiles.ToArray();
            s.current = Current; s.passes = Passes; s.scores = new[] { Scores[0], Scores[1] }; s.roundScores = new[] { RoundScores[0], RoundScores[1] };
            s.round = Round; s.winner = Winner; s.roundOver = RoundOver; s.seed = Seed + Round * 977 + Board.Count * 31; s.difficulty = Difficulty; s.target = Target;
            s.wins = new[] { Wins[0], Wins[1] };
            return s;
        }

        public static DominoRefMatch FromSave(DominoRefSave s)
        {
            if (s == null || s.version != 1) throw new ArgumentException("save");
            if (s.tier < 0 || s.tier >= Tiers) throw new ArgumentException("tier");
            if (s.hand0 == null || s.hand1 == null || s.boneyard == null || s.branchTiles == null || s.branchCounts == null || s.branchCounts.Length != 4) throw new ArgumentException("lists");
            if (s.scores == null || s.scores.Length != 2 || s.scores[0] < 0 || s.scores[1] < 0) throw new ArgumentException("scores");
            if (s.current < 0 || s.current > 1 || s.winner < -1 || s.winner > 1 || s.target < 50 || s.target > 1000) throw new ArgumentException("state");
            var used = new bool[DominoRefTiles.Count];
            Action<int> use = t => { if (t < 0 || t >= DominoRefTiles.Count || used[t]) throw new ArgumentException("tile"); used[t] = true; };
            foreach (int t in s.hand0) use(t);
            foreach (int t in s.hand1) use(t);
            foreach (int t in s.boneyard) use(t);
            foreach (int t in s.branchTiles) use(t);
            if (s.root >= 0) use(s.root);
            foreach (bool u in used) if (!u) throw new ArgumentException("set");
            var m = new DominoRefMatch();
            m.Tier = s.tier; m.Hands[0].AddRange(s.hand0); m.Hands[1].AddRange(s.hand1); m.Boneyard.AddRange(s.boneyard);
            m.Board = new DominoRefBoard();
            if (s.root >= 0)
            {
                m.Board.SetRoot(s.root);
                int k = 0, total = 0;
                foreach (int c in s.branchCounts) { if (c < 0) throw new ArgumentException("counts"); total += c; }
                if (total != s.branchTiles.Length) throw new ArgumentException("counts");
                var start = new int[4];
                for (int b = 1; b < 4; b++) start[b] = start[b - 1] + s.branchCounts[b - 1];
                // Left/right first: the spinner's up/down sides only open after both are used.
                foreach (int b in new[] { DominoRefBoard.Right, DominoRefBoard.Left, DominoRefBoard.Up, DominoRefBoard.Down })
                    for (int i = 0; i < s.branchCounts[b]; i++) { m.Board.Play(s.branchTiles[start[b] + i], b); k++; }   // validates the chain
            }
            else if (s.branchTiles.Length > 0) throw new ArgumentException("board");
            m.Current = s.current; m.Passes = Math.Max(0, Math.Min(1, s.passes));
            m.Scores = new[] { s.scores[0], s.scores[1] };
            m.RoundScores = s.roundScores != null && s.roundScores.Length == 2 ? new[] { s.roundScores[0], s.roundScores[1] } : new int[2];
            m.Round = Math.Max(1, s.round); m.Winner = s.winner; m.RoundOver = s.roundOver; m.Seed = s.seed;
            m.Difficulty = Math.Max(0f, Math.Min(1f, s.difficulty)); m.Target = s.target;
            m.Wins = s.wins != null && s.wins.Length == 2 ? new[] { Math.Max(0, s.wins[0]), Math.Max(0, s.wins[1]) } : new int[2];
            m._random = new Random(m.Seed);
            return m;
        }
    }
}
