using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketArcade
{
    [Serializable]
    public sealed class PingPongSave
    {
        public int version = 1, difficulty, playerX, cpuX, ballX, ballY, ballVX, ballVY, playerScore, cpuScore, rallies;
        public bool serving, complete;
    }

    // Independent fixed-step table-tennis model. Static metadata establishes
    // paddles, CPU movement, ball spin/power/bounce and a seven-point target;
    // the exact original physics constants remain unknown.
    public sealed class PingPongBoard
    {
        public int Difficulty, PlayerX = 500, CpuX = 500, BallX = 500, BallY = 790;
        public int BallVX, BallVY, PlayerScore, CpuScore, Rallies;
        public bool Serving = true, Complete;
        public int PaddleWidth { get { return Math.Max(150, 250 - Difficulty * 18); } }

        public PingPongBoard(int difficulty) { Difficulty = Math.Max(0, Math.Min(4, difficulty)); }

        public bool MovePlayer(int direction)
        {
            if (Complete || (direction != -1 && direction != 1)) return false;
            PlayerX = Math.Max(PaddleWidth / 2, Math.Min(1000 - PaddleWidth / 2, PlayerX + direction * 105));
            return true;
        }

        public bool Serve()
        {
            if (Complete || !Serving) return false;
            Serving = false; BallX = PlayerX; BallY = 790;
            BallVX = ((PlayerScore + CpuScore) % 3 - 1) * 16;
            BallVY = -(42 + Difficulty * 3); return true;
        }

        public bool Step()
        {
            if (Complete) return false; if (Serving) return Serve();
            int cpuStep = 28 + Difficulty * 7;
            if (BallX < CpuX - 10) CpuX -= cpuStep; else if (BallX > CpuX + 10) CpuX += cpuStep;
            CpuX = Math.Max(PaddleWidth / 2, Math.Min(1000 - PaddleWidth / 2, CpuX));
            BallX += BallVX; BallY += BallVY;
            if (BallX < 24) { BallX = 24; BallVX = Math.Abs(BallVX); }
            if (BallX > 976) { BallX = 976; BallVX = -Math.Abs(BallVX); }
            if (BallVY > 0 && BallY >= 815 && BallY <= 900 && Math.Abs(BallX - PlayerX) <= PaddleWidth / 2)
            {
                BallY = 814; BallVY = -Math.Abs(BallVY) - (Rallies % 4 == 3 ? 2 : 0);
                BallVX += (BallX - PlayerX) / 7; BallVX = Math.Max(-45, Math.Min(45, BallVX)); Rallies++;
            }
            if (BallVY < 0 && BallY <= 185 && BallY >= 100 && Math.Abs(BallX - CpuX) <= PaddleWidth / 2)
            {
                BallY = 186; BallVY = Math.Abs(BallVY) + (Rallies % 5 == 4 ? 2 : 0);
                BallVX += (BallX - CpuX) / 9; BallVX = Math.Max(-45, Math.Min(45, BallVX)); Rallies++;
            }
            if (BallY < -20) ScorePoint(true); else if (BallY > 1020) ScorePoint(false);
            return true;
        }

        void ScorePoint(bool player)
        {
            if (player) PlayerScore++; else CpuScore++;
            Complete = PlayerScore >= 7 || CpuScore >= 7; Serving = !Complete;
            BallX = 500; BallY = 790; BallVX = BallVY = 0;
        }

        public PingPongSave Save()
        {
            return new PingPongSave { difficulty = Difficulty, playerX = PlayerX, cpuX = CpuX, ballX = BallX, ballY = BallY, ballVX = BallVX, ballVY = BallVY, playerScore = PlayerScore, cpuScore = CpuScore, rallies = Rallies, serving = Serving, complete = Complete };
        }

        public static PingPongBoard FromSave(PingPongSave s)
        {
            if (s == null || s.version != 1 || s.playerX < 0 || s.playerX > 1000 || s.cpuX < 0 || s.cpuX > 1000) throw new ArgumentException();
            var b = new PingPongBoard(s.difficulty); b.PlayerX = s.playerX; b.CpuX = s.cpuX; b.BallX = s.ballX; b.BallY = s.ballY; b.BallVX = s.ballVX; b.BallVY = s.ballVY; b.PlayerScore = s.playerScore; b.CpuScore = s.cpuScore; b.Rallies = s.rallies; b.Serving = s.serving; b.Complete = s.complete; return b;
        }
    }

    [Serializable]
    public sealed class MancalaSave
    {
        public int version = 1, difficulty, currentPlayer, winner = -1, moves;
        public int[] holes;
    }

    // Standard Kalah board: user pits 0..5/store 6, CPU pits 7..12/store 13.
    public sealed class MancalaBoard
    {
        public int Difficulty, CurrentPlayer, Winner = -1, Moves;
        public int[] Holes = new int[14];
        public bool Complete { get { return Winner >= 0; } }

        public MancalaBoard(int difficulty)
        {
            Difficulty = Math.Max(0, Math.Min(4, difficulty));
            for (int i = 0; i < 6; i++) { Holes[i] = 4; Holes[7 + i] = 4; }
        }

        public bool Legal(int pit)
        {
            return !Complete && ((CurrentPlayer == 0 && pit >= 0 && pit < 6) || (CurrentPlayer == 1 && pit >= 7 && pit < 13)) && Holes[pit] > 0;
        }

        public bool PlayUser(int pit)
        {
            if (CurrentPlayer != 0 || !Sow(pit)) return false;
            int guard = 0; while (!Complete && CurrentPlayer == 1 && guard++ < 12) Sow(ChooseCpuPit()); return true;
        }

        public bool Sow(int pit)
        {
            if (!Legal(pit)) return false; int player = CurrentPlayer, stones = Holes[pit], at = pit; Holes[pit] = 0;
            while (stones-- > 0) { do { at = (at + 1) % 14; } while ((player == 0 && at == 13) || (player == 1 && at == 6)); Holes[at]++; }
            Moves++;
            if (player == 0 && at >= 0 && at < 6 && Holes[at] == 1 && Holes[12 - at] > 0) { Holes[6] += Holes[12 - at] + 1; Holes[12 - at] = 0; Holes[at] = 0; }
            if (player == 1 && at >= 7 && at < 13 && Holes[at] == 1 && Holes[12 - at] > 0) { Holes[13] += Holes[12 - at] + 1; Holes[12 - at] = 0; Holes[at] = 0; }
            FinishIfNeeded();
            if (!Complete && !((player == 0 && at == 6) || (player == 1 && at == 13))) CurrentPlayer = 1 - player;
            return true;
        }

        int ChooseCpuPit()
        {
            var legal = Enumerable.Range(7, 6).Where(i => Holes[i] > 0).ToArray(); if (legal.Length == 0) return 7;
            if (Difficulty == 0) return legal[(Moves + Holes[13]) % legal.Length];
            int best = legal[0], bestValue = -999;
            foreach (int pit in legal)
            {
                int landing = pit, stones = Holes[pit]; while (stones-- > 0) { do { landing = (landing + 1) % 14; } while (landing == 6); }
                int value = Holes[pit] + (landing == 13 ? 30 : 0);
                if (landing >= 7 && landing < 13 && Holes[landing] == 0) value += Holes[12 - landing] * (2 + Difficulty);
                if (value > bestValue) { bestValue = value; best = pit; }
            }
            return best;
        }

        void FinishIfNeeded()
        {
            int user = 0, cpu = 0; for (int i = 0; i < 6; i++) user += Holes[i]; for (int i = 7; i < 13; i++) cpu += Holes[i];
            if (user > 0 && cpu > 0) return;
            for (int i = 0; i < 6; i++) { Holes[6] += Holes[i]; Holes[i] = 0; }
            for (int i = 7; i < 13; i++) { Holes[13] += Holes[i]; Holes[i] = 0; }
            Winner = Holes[6] == Holes[13] ? 2 : Holes[6] > Holes[13] ? 0 : 1;
        }

        public MancalaSave Save() { return new MancalaSave { difficulty = Difficulty, currentPlayer = CurrentPlayer, winner = Winner, moves = Moves, holes = (int[])Holes.Clone() }; }
        public static MancalaBoard FromSave(MancalaSave s)
        {
            if (s == null || s.version != 1 || s.holes == null || s.holes.Length != 14 || s.holes.Any(v => v < 0) || s.holes.Sum() != 48) throw new ArgumentException();
            var b = new MancalaBoard(s.difficulty); b.CurrentPlayer = s.currentPlayer; b.Winner = s.winner; b.Moves = s.moves; b.Holes = (int[])s.holes.Clone(); return b;
        }
    }

    [Serializable]
    public sealed class DartsSave
    {
        public int version = 1, difficulty, aimX, aimY, playerRemaining = 301, cpuRemaining = 301, darts, turnStart = 301, throws;
        public int winner = -1;
    }

    public sealed class DartsBoard
    {
        static readonly int[] Sectors = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
        public int Difficulty, AimX, AimY, PlayerRemaining = 301, CpuRemaining = 301, Darts, TurnStart = 301, Throws, Winner = -1, LastScore;
        public bool Complete { get { return Winner >= 0; } }
        public DartsBoard(int difficulty) { Difficulty = Math.Max(0, Math.Min(4, difficulty)); }

        public bool Aim(int dx, int dy)
        {
            if (Complete) return false; AimX = Math.Max(-105, Math.Min(105, AimX + dx)); AimY = Math.Max(-105, Math.Min(105, AimY + dy)); return true;
        }

        public static int ScoreAt(int x, int y)
        {
            double radius = Math.Sqrt(x * x + y * y); if (radius > 100) return 0; if (radius <= 9) return 50; if (radius <= 17) return 25;
            double angle = Math.Atan2(x, -y); if (angle < 0) angle += Math.PI * 2;
            int sector = Sectors[(int)Math.Floor((angle + Math.PI / 20) / (Math.PI / 10)) % 20];
            if (radius >= 45 && radius <= 55) return sector * 3; if (radius >= 84) return sector * 2; return sector;
        }

        public bool Throw()
        {
            if (Complete) return false; LastScore = ScoreAt(AimX, AimY); Throws++; Darts++;
            if (LastScore == PlayerRemaining) { PlayerRemaining = 0; Winner = 0; return true; }
            if (LastScore > PlayerRemaining) { PlayerRemaining = TurnStart; Darts = 3; }
            else PlayerRemaining -= LastScore;
            if (Darts >= 3) EndUserTurn(); return true;
        }

        void EndUserTurn()
        {
            Darts = 0; int start = CpuRemaining;
            for (int n = 0; n < 3 && Winner < 0; n++)
            {
                int hit = CpuHit(n); if (hit == CpuRemaining) { CpuRemaining = 0; Winner = 1; break; }
                if (hit > CpuRemaining) { CpuRemaining = start; break; } CpuRemaining -= hit;
            }
            TurnStart = PlayerRemaining; AimX = AimY = 0;
        }

        int CpuHit(int dart)
        {
            if (CpuRemaining <= 50 && Difficulty >= 2) return CpuRemaining;
            int baseHit = Difficulty >= 3 ? 60 : Difficulty >= 1 ? 40 : 20;
            int wobble = Math.Abs(Throws * 7 + dart * 11 + CpuRemaining) % Math.Max(2, 8 - Difficulty);
            return Math.Max(0, baseHit - wobble);
        }

        public DartsSave Save() { return new DartsSave { difficulty = Difficulty, aimX = AimX, aimY = AimY, playerRemaining = PlayerRemaining, cpuRemaining = CpuRemaining, darts = Darts, turnStart = TurnStart, throws = Throws, winner = Winner }; }
        public static DartsBoard FromSave(DartsSave s)
        {
            if (s == null || s.version != 1 || s.playerRemaining < 0 || s.playerRemaining > 301 || s.cpuRemaining < 0 || s.cpuRemaining > 301 || s.darts < 0 || s.darts > 2) throw new ArgumentException();
            var b = new DartsBoard(s.difficulty); b.AimX = s.aimX; b.AimY = s.aimY; b.PlayerRemaining = s.playerRemaining; b.CpuRemaining = s.cpuRemaining; b.Darts = s.darts; b.TurnStart = s.turnStart; b.Throws = s.throws; b.Winner = s.winner; return b;
        }
    }
}
