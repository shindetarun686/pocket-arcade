using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    [Serializable]
    public sealed class SnakeArcadeSave
    {
        public int version = 1, difficulty, width, height, direction, food, score, moves;
        public bool alive;
        public int[] body;
    }

    public sealed class SnakeArcadeBoard
    {
        public int Difficulty, Width, Height, Direction, Food, Score, Moves;
        public bool Alive = true;
        public List<int> Body = new List<int>();
        public SnakeArcadeBoard(int difficulty)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty)); Width = 11; Height = 15;
            int y = Height / 2, x = Width / 2; Direction = 1;
            Body.Add(y * Width + x); Body.Add(y * Width + x - 1); Body.Add(y * Width + x - 2);
            PlaceFood();
        }
        public bool Move(int direction)
        {
            if (!Alive || direction < 0 || direction > 3) return false;
            if ((Direction + 2) % 4 != direction || Body.Count == 1) Direction = direction;
            int head = Body[0], x = head % Width, y = head / Width;
            if (Direction == 0) y--; else if (Direction == 1) x++; else if (Direction == 2) y++; else x--;
            Moves++;
            if (x < 0 || x >= Width || y < 0 || y >= Height) { Alive = false; return true; }
            int next = y * Width + x, tail = Body[Body.Count - 1];
            bool eating = next == Food;
            if (Body.Contains(next) && (eating || next != tail)) { Alive = false; return true; }
            Body.Insert(0, next);
            if (eating) { Score += 10 + Difficulty * 2; PlaceFood(); }
            else Body.RemoveAt(Body.Count - 1);
            return true;
        }
        void PlaceFood()
        {
            int start = Math.Abs(Moves * 37 + Score * 11 + Difficulty * 29 + 17) % (Width * Height);
            for (int n = 0; n < Width * Height; n++) { int cell = (start + n * 23) % (Width * Height); if (!Body.Contains(cell)) { Food = cell; return; } }
            Alive = false;
        }
        public SnakeArcadeSave Save() { return new SnakeArcadeSave { difficulty = Difficulty, width = Width, height = Height, direction = Direction, food = Food, score = Score, moves = Moves, alive = Alive, body = Body.ToArray() }; }
        public static SnakeArcadeBoard FromSave(SnakeArcadeSave s)
        {
            if (s == null || s.version != 1 || s.body == null || s.body.Length < 1) throw new ArgumentException();
            var b = new SnakeArcadeBoard(s.difficulty); if (s.width != b.Width || s.height != b.Height) throw new ArgumentException();
            b.Direction = s.direction; b.Food = s.food; b.Score = s.score; b.Moves = s.moves; b.Alive = s.alive; b.Body = s.body.ToList(); return b;
        }
    }

    [Serializable]
    public sealed class BallRunSave
    {
        public int version = 1, difficulty, lane, distance, score, seed;
        public bool alive;
    }

    public sealed class BallRunBoard
    {
        public int Difficulty, Lane = 2, Distance, Score, Seed;
        public bool Alive = true;
        public const int Lanes = 5;
        public BallRunBoard(int seed, int difficulty) { Seed = seed; Difficulty = Math.Max(0, Math.Min(4, difficulty)); }
        public int ObstacleLane(int ahead)
        {
            int row = Distance + ahead;
            if (row < 3 || row % Math.Max(3, 7 - Difficulty) != 0) return -1;
            return Math.Abs(Seed * 17 + row * 31 + Difficulty * 13) % Lanes;
        }
        public bool Step(int lateral)
        {
            if (!Alive || lateral < -1 || lateral > 1) return false;
            Lane = Math.Max(0, Math.Min(Lanes - 1, Lane + lateral)); Distance++;
            if (ObstacleLane(0) == Lane) { Alive = false; return true; }
            Score += 1 + Difficulty; if (Distance % 12 == 0) Score += 5; return true;
        }
        public BallRunSave Save() { return new BallRunSave { difficulty = Difficulty, lane = Lane, distance = Distance, score = Score, seed = Seed, alive = Alive }; }
        public static BallRunBoard FromSave(BallRunSave s)
        {
            if (s == null || s.version != 1 || s.lane < 0 || s.lane >= Lanes) throw new ArgumentException();
            var b = new BallRunBoard(s.seed, s.difficulty); b.Lane = s.lane; b.Distance = s.distance; b.Score = s.score; b.Alive = s.alive; return b;
        }
    }

    [Serializable]
    public sealed class TowerArcadeSave
    {
        public int version = 1, difficulty, score, offset, direction;
        public bool alive;
        public int[] centers, widths;
    }

    public sealed class TowerArcadeBoard
    {
        public int Difficulty, Score, Offset, Direction = 1;
        public bool Alive = true;
        public List<int> Centers = new List<int>(), Widths = new List<int>();
        public int CurrentWidth { get { return Widths[Widths.Count - 1]; } }
        public int PreviewCenter { get { return 500 + Offset; } }
        public TowerArcadeBoard(int difficulty) { Difficulty = Math.Max(0, Math.Min(4, difficulty)); Centers.Add(500); Widths.Add(700); Offset = -360; }
        public bool Nudge(int direction)
        {
            if (!Alive || (direction != -1 && direction != 1)) return false;
            int step = 70 + Difficulty * 10; Offset += direction * step;
            if (Offset < -420) { Offset = -420; Direction = 1; } if (Offset > 420) { Offset = 420; Direction = -1; }
            return true;
        }
        public bool Drop()
        {
            if (!Alive) return false;
            int lastCenter = Centers[Centers.Count - 1], lastWidth = Widths[Widths.Count - 1];
            int left = Math.Max(lastCenter - lastWidth / 2, PreviewCenter - lastWidth / 2);
            int right = Math.Min(lastCenter + lastWidth / 2, PreviewCenter + lastWidth / 2);
            int overlap = right - left;
            if (overlap <= 0) { Alive = false; return true; }
            bool perfect = Math.Abs(PreviewCenter - lastCenter) <= 22 + Math.Max(0, 3 - Difficulty) * 4;
            int width = perfect ? lastWidth : overlap, center = perfect ? lastCenter : (left + right) / 2;
            Centers.Add(center); Widths.Add(width); Score += perfect ? 3 : 1;
            Offset = Direction > 0 ? -420 : 420; Direction = -Direction;
            return true;
        }
        public TowerArcadeSave Save() { return new TowerArcadeSave { difficulty = Difficulty, score = Score, offset = Offset, direction = Direction, alive = Alive, centers = Centers.ToArray(), widths = Widths.ToArray() }; }
        public static TowerArcadeBoard FromSave(TowerArcadeSave s)
        {
            if (s == null || s.version != 1 || s.centers == null || s.widths == null || s.centers.Length != s.widths.Length || s.centers.Length < 1) throw new ArgumentException();
            var b = new TowerArcadeBoard(s.difficulty); b.Score = s.score; b.Offset = s.offset; b.Direction = s.direction; b.Alive = s.alive; b.Centers = s.centers.ToList(); b.Widths = s.widths.ToList(); return b;
        }
    }
}
