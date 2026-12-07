using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Snake (79_SNAKE2) reference rules, written independently from the
    // serialized SnakeGame settings of the original prefab
    // (UIReview/apk-ui-analysis-20261125/79_SNAKE2.md):
    //   movesPerSecond 5 / 7.5 / 10, numFood 3 / 2 / 2,
    //   avoidFoodOnEdgesProb 0.8 / 0.4 / 0, sizeIncreasePerEat 2,
    //   initialSize 4, start direction (1, 0) = right.
    // Grid sizes 14x21 / 17x25 / 17x25 are inferred from the camera sizes and
    // nSquaresAdj values; one point per food is inferred. Walls and the
    // snake's own body end the run. Save: snake.v2.<tier> (the prototype's
    // snake2.v1.* saves are untouched). C# 5 only.
    [Serializable]
    public sealed class SnakeRefSave
    {
        public int version, tier, width, height, direction, score, eaten, steps, pendingGrowth;
        public uint seed;
        public bool over, started;
        public int[] body, food;
    }

    public sealed class SnakeRefBoard
    {
        public const int Up = 0, Right = 1, Down = 2, Left = 3;
        public const int InitialSize = 4, GrowthPerFood = 2, MaxQueued = 3, Tiers = 3;
        public static readonly int[] TierColumns = { 14, 17, 17 };
        public static readonly int[] TierRows = { 21, 25, 25 };
        public static readonly float[] TierMovesPerSecond = { 5f, 7.5f, 10f };
        public static readonly int[] TierFood = { 3, 2, 2 };
        public static readonly float[] TierAvoidEdges = { .8f, .4f, 0f };

        public enum StepResult { Idle, Moved, Ate, Crashed }

        public int Tier, Width, Height, Direction, Score, Eaten, Steps, PendingGrowth;
        public bool Over, Started;
        public List<int> Body = new List<int>();   // head first
        public List<int> Food = new List<int>();
        public int[] PreviousBody = new int[0];    // body before the last step (for interpolation)
        public int LastEatenCell = -1, LastCrashCell = -1, LastTurn = -1;
        public bool LastCrashWall;
        private readonly List<int> _queue = new List<int>();
        private uint _seed;

        public SnakeRefBoard(int tier, uint seed)
        {
            if (tier < 0 || tier >= Tiers) throw new ArgumentException("tier");
            Tier = tier; Width = TierColumns[tier]; Height = TierRows[tier];
            _seed = seed == 0 ? 2463534242u : seed;
            Direction = Right;
            int row = Height / 2, head = Width / 2;
            for (int i = 0; i < InitialSize; i++) Body.Add(row * Width + head - i);
            PreviousBody = Body.ToArray();
            while (Food.Count < TierFood[tier] && PlaceFood()) { }
        }

        public float MovesPerSecond { get { return TierMovesPerSecond[Tier]; } }
        public float StepSeconds { get { return 1f / TierMovesPerSecond[Tier]; } }
        public int Length { get { return Body.Count; } }
        public int Head { get { return Body[0]; } }
        public int QueuedCount { get { return _queue.Count; } }

        // Direction the next queued turn will be compared with.
        public int PlannedDirection { get { return _queue.Count > 0 ? _queue[_queue.Count - 1] : Direction; } }

        public static int Opposite(int direction) { return (direction + 2) % 4; }
        public static int DeltaX(int direction) { return direction == Right ? 1 : direction == Left ? -1 : 0; }
        public static int DeltaY(int direction) { return direction == Down ? 1 : direction == Up ? -1 : 0; }

        public void Start() { if (!Over) Started = true; }

        // Swipe / key / button: queue a turn. Same or reverse direction is ignored.
        public bool QueueTurn(int direction)
        {
            if (Over || direction < 0 || direction > 3) return false;
            Started = true;
            int planned = PlannedDirection;
            if (direction == planned || direction == Opposite(planned)) return false;
            if (_queue.Count >= MaxQueued) return false;
            _queue.Add(direction);
            return true;
        }

        // Tap: always turns at right angles, toward the side of the tap
        // (tapControlsAlwaysLeadToChangeInDirection = 1). dx/dy in cells from the head.
        public bool TapTurn(float dx, float dy)
        {
            if (Over) return false;
            int planned = PlannedDirection;
            int turn = planned == Up || planned == Down ? (dx < 0 ? Left : Right) : (dy < 0 ? Up : Down);
            return QueueTurn(turn);
        }

        public StepResult Step()
        {
            LastEatenCell = -1; LastTurn = -1;
            if (Over || !Started) return StepResult.Idle;
            if (_queue.Count > 0)
            {
                int next = _queue[0]; _queue.RemoveAt(0);
                if (next != Opposite(Direction) && next != Direction) { Direction = next; LastTurn = next; }
            }
            int head = Body[0], x = head % Width + DeltaX(Direction), y = head / Width + DeltaY(Direction);
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                Over = true; LastCrashWall = true; LastCrashCell = head; PreviousBody = Body.ToArray(); _queue.Clear();
                return StepResult.Crashed;
            }
            int target = y * Width + x;
            bool tailMoves = PendingGrowth == 0;
            int hit = Body.IndexOf(target);
            if (hit >= 0 && !(tailMoves && hit == Body.Count - 1))
            {
                Over = true; LastCrashWall = false; LastCrashCell = target; PreviousBody = Body.ToArray(); _queue.Clear();
                return StepResult.Crashed;
            }
            PreviousBody = Body.ToArray();
            Body.Insert(0, target);
            if (PendingGrowth > 0) PendingGrowth--; else Body.RemoveAt(Body.Count - 1);
            Steps++;
            int food = Food.IndexOf(target);
            if (food < 0) return StepResult.Moved;
            Food.RemoveAt(food);
            Score++; Eaten++; PendingGrowth += GrowthPerFood; LastEatenCell = target;
            while (Food.Count < TierFood[Tier] && PlaceFood()) { }
            if (Food.Count == 0 && Body.Count + PendingGrowth >= Width * Height) Over = true; // board filled
            return StepResult.Ate;
        }

        private uint NextRandom()
        {
            // xorshift32
            uint v = _seed; v ^= v << 13; v ^= v >> 17; v ^= v << 5; _seed = v; return v;
        }

        public bool IsEdge(int cell)
        {
            int x = cell % Width, y = cell / Width;
            return x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
        }

        private bool PlaceFood()
        {
            var free = new List<int>(); var inner = new List<int>();
            for (int i = 0; i < Width * Height; i++)
            {
                if (Body.Contains(i) || Food.Contains(i)) continue;
                free.Add(i); if (!IsEdge(i)) inner.Add(i);
            }
            if (free.Count == 0) return false;
            bool avoidEdges = inner.Count > 0 && (NextRandom() % 1000u) < (uint)Math.Round(TierAvoidEdges[Tier] * 1000);
            var pool = avoidEdges ? inner : free;
            Food.Add(pool[(int)(NextRandom() % (uint)pool.Count)]);
            return true;
        }

        // Test helper: replaces the body/food/direction for deterministic checks.
        public void SetForTest(int[] body, int[] food, int direction)
        {
            Body = new List<int>(body); Food = new List<int>(food); Direction = direction;
            PreviousBody = Body.ToArray(); _queue.Clear(); PendingGrowth = 0; Over = false; Started = true;
        }

        public SnakeRefSave Save()
        {
            var s = new SnakeRefSave();
            s.version = 2; s.tier = Tier; s.width = Width; s.height = Height; s.direction = Direction; s.score = Score; s.eaten = Eaten;
            s.steps = Steps; s.pendingGrowth = PendingGrowth; s.seed = _seed; s.over = Over; s.started = Started;
            s.body = Body.ToArray(); s.food = Food.ToArray();
            return s;
        }

        public static SnakeRefBoard FromSave(SnakeRefSave s)
        {
            if (s == null || s.version != 2 || s.body == null || s.food == null || s.body.Length < 1) throw new ArgumentException("save");
            var b = new SnakeRefBoard(s.tier, s.seed);
            if (s.width != b.Width || s.height != b.Height || s.direction < 0 || s.direction > 3) throw new ArgumentException("size");
            var seen = new HashSet<int>();
            foreach (int c in s.body) if (c < 0 || c >= b.Width * b.Height || !seen.Add(c)) throw new ArgumentException("body");
            foreach (int c in s.food) if (c < 0 || c >= b.Width * b.Height || seen.Contains(c)) throw new ArgumentException("food");
            for (int i = 1; i < s.body.Length; i++)
            {
                int a = s.body[i - 1], c = s.body[i];
                if (Math.Abs(a % b.Width - c % b.Width) + Math.Abs(a / b.Width - c / b.Width) != 1) throw new ArgumentException("gap");
            }
            b.Body = new List<int>(s.body); b.Food = new List<int>(s.food); b.Direction = s.direction; b.Score = Math.Max(0, s.score);
            b.Eaten = Math.Max(0, s.eaten); b.Steps = Math.Max(0, s.steps); b.PendingGrowth = Math.Max(0, Math.Min(s.pendingGrowth, 64));
            b.Over = s.over; b.Started = false; // a resumed run waits for the next swipe
            b._seed = s.seed == 0 ? 2463534242u : s.seed;
            b.PreviousBody = b.Body.ToArray();
            return b;
        }
    }
}
