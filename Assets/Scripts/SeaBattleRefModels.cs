using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // SEA BATTLE (84_BATTLESHIP) rules, reimplemented independently from the
    // APK's serialized data (UIReview/apk-ui-analysis-20261130/84_BATTLESHIP.md).
    // C# 5 only (also compiled by Windows PowerShell in the model test).
    //   [D] 1v1 board 9 x 7 cells per player (ControllerBattleship
    //       _1v1DifficultySettings.BoardSize); fleet of five ships 2, 3, 3,
    //       4, 5 (_placementShips -> BattleshipShip._size); no gap required
    //       between ships (_gapBetweenShips 0); drag / tap to rotate /
    //       random placement, then save; a hit gives another shot, a miss
    //       ends the turn; sink every enemy ship to win; three bot tiers with
    //       difficulty intervals easy 0-0.1, medium 0-0.25, hard 0-0.5 and
    //       +-20 % variation (difficultyRandomVariationPercentage 0.2).
    //   [I] what the interval value controls: here it is the chance that a
    //       bot shot is aimed at a known ship cell (the bot has a
    //       GetRandomShipCell method); otherwise the bot hunts at random and
    //       follows up hits along a line (GetCellAdjacentToLastHit /
    //       GetBotDirection). Starter alternation between games.
    [Serializable]
    public sealed class SeaBattleRefSave
    {
        public int version;
        public int tier;
        public bool vsBot = true;
        public int phase;          // 0 placement, 1 battle, 2 over
        public int[] ships;        // 2 players x 5 ships x {x, y, vertical(0/1), placed(0/1)}
        public int[] shots;        // 2 boards x 63 cells: 0 none, 1 miss, 2 hit
        public bool[] ready;
        public int current;
        public int starter;
        public int winner = -1;
        public float skill;
        public int shotsFired, hitsMade;
        public bool counted;
        public int nextStarter;
        public int youWins, botWins, redWins, blueWins;
    }

    public struct SeaBattleRefShot
    {
        public int Board, Cell, Result, Ship;   // Result: 1 miss, 2 hit, 3 sunk
        public bool TurnPasses, GameOver;
    }

    public sealed class SeaBattleRefGame
    {
        public const int Width = 9, Height = 7, Cells = Width * Height, Ships = 5, Tiers = 3;
        public static readonly int[] ShipSizes = { 2, 3, 3, 4, 5 };                      // [D]
        public static readonly float[] TierMin = { 0f, 0f, 0f }, TierMax = { .1f, .25f, .5f };   // [D] intervals
        public const float Variation = .2f;                                               // [D]
        public const int Placement = 0, Battle = 1, Over = 2;
        public const int None = 0, Miss = 1, Hit = 2, Sunk = 3;

        private readonly int[,] _x = new int[2, Ships], _y = new int[2, Ships];
        private readonly bool[,] _vertical = new bool[2, Ships], _placed = new bool[2, Ships];
        private readonly int[][] _shots = { new int[Cells], new int[Cells] };   // _shots[b] = shots received by board b
        private readonly bool[] _ready = new bool[2];
        private int _tier, _phase, _current, _starter, _winner = -1, _shotsFired, _hitsMade;
        private bool _vsBot;
        private float _skill;

        public int Tier { get { return _tier; } }
        public bool VsBot { get { return _vsBot; } }
        public int Phase { get { return _phase; } }
        public int Current { get { return _current; } }
        public int Starter { get { return _starter; } }
        public int Winner { get { return _winner; } }
        public float Skill { get { return _skill; } }
        public int ShotsFired { get { return _shotsFired; } }
        public int HitsMade { get { return _hitsMade; } }
        public bool IsOver { get { return _phase == Over; } }
        public bool IsBotTurn { get { return _vsBot && _phase == Battle && _current == 1; } }
        public bool IsReady(int player) { return _ready[player]; }

        public static int ClampTier(int tier) { return Math.Max(0, Math.Min(Tiers - 1, tier)); }

        public SeaBattleRefGame(int tier, bool vsBot, int starter, Random random)
        {
            _tier = ClampTier(tier); _vsBot = vsBot; _starter = starter == 1 ? 1 : 0; _current = _starter;
            _skill = DrawSkill(_tier, random);
            for (int p = 0; p < 2; p++) for (int s = 0; s < Ships; s++) { _x[p, s] = -1; _y[p, s] = -1; }
            if (_vsBot) { RandomPlace(1, random); _ready[1] = true; }
        }

        private SeaBattleRefGame() { }

        // [D] interval with +-20 % variation; clamped to 0..1.
        public static float DrawSkill(int tier, Random random)
        {
            tier = ClampTier(tier);
            float v = TierMin[tier] + (float)random.NextDouble() * (TierMax[tier] - TierMin[tier]);
            v *= 1 + Variation * ((float)random.NextDouble() * 2 - 1);
            return Math.Max(0, Math.Min(1, v));
        }

        // ---- ships ----

        public int ShipX(int p, int s) { return _x[p, s]; }
        public int ShipY(int p, int s) { return _y[p, s]; }
        public bool ShipVertical(int p, int s) { return _vertical[p, s]; }
        public bool ShipPlaced(int p, int s) { return _placed[p, s]; }
        public bool AllPlaced(int p) { for (int s = 0; s < Ships; s++) if (!_placed[p, s]) return false; return true; }

        public int ShipCell(int p, int s, int k) { return _vertical[p, s] ? (_y[p, s] + k) * Width + _x[p, s] : _y[p, s] * Width + _x[p, s] + k; }

        // Ship index at a cell of board p (placed ships only), or -1.
        public int ShipAt(int p, int cell)
        {
            for (int s = 0; s < Ships; s++)
            {
                if (!_placed[p, s]) continue;
                for (int k = 0; k < ShipSizes[s]; k++) if (ShipCell(p, s, k) == cell) return s;
            }
            return -1;
        }

        public bool CanPlace(int p, int s, int x, int y, bool vertical)
        {
            int len = ShipSizes[s];
            if (x < 0 || y < 0) return false;
            if (vertical ? (x >= Width || y + len > Height) : (x + len > Width || y >= Height)) return false;
            for (int k = 0; k < len; k++)
            {
                int cell = vertical ? (y + k) * Width + x : y * Width + x + k;
                int other = ShipAt(p, cell);
                if (other >= 0 && other != s) return false;
            }
            return true;
        }

        public bool Place(int p, int s, int x, int y, bool vertical)
        {
            if (_phase != Placement || _ready[p] || !CanPlace(p, s, x, y, vertical)) return false;
            _x[p, s] = x; _y[p, s] = y; _vertical[p, s] = vertical; _placed[p, s] = true;
            return true;
        }

        public void Remove(int p, int s)
        {
            if (_phase != Placement || _ready[p]) return;
            _placed[p, s] = false; _x[p, s] = -1; _y[p, s] = -1;
        }

        // Tap on a placed ship: turn it about its first cell, or shift it back inside.
        public bool Rotate(int p, int s)
        {
            if (_phase != Placement || _ready[p] || !_placed[p, s]) return false;
            bool vertical = !_vertical[p, s]; int len = ShipSizes[s];
            int x = _x[p, s], y = _y[p, s];
            for (int shift = 0; shift < len; shift++)
            {
                int tx = x, ty = y;
                if (vertical) ty = Math.Max(0, Math.Min(y, Height - len) - shift); else tx = Math.Max(0, Math.Min(x, Width - len) - shift);
                if (CanPlace(p, s, tx, ty, vertical)) { _x[p, s] = tx; _y[p, s] = ty; _vertical[p, s] = vertical; return true; }
            }
            return false;
        }

        // Random placement of every ship still off the board (all ships when clear is true).
        public void RandomPlace(int p, Random random, bool clear = true)
        {
            if (_phase != Placement || _ready[p]) return;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                if (clear) for (int s = 0; s < Ships; s++) Remove(p, s);
                bool ok = true;
                for (int s = Ships - 1; s >= 0 && ok; s--)
                {
                    if (_placed[p, s]) continue;
                    var spots = new List<int>();
                    for (int v = 0; v < 2; v++)
                        for (int y = 0; y < Height; y++)
                            for (int x = 0; x < Width; x++)
                                if (CanPlace(p, s, x, y, v == 1)) spots.Add((v * Height + y) * Width + x);
                    if (spots.Count == 0) { ok = false; break; }
                    int pick = spots[random.Next(spots.Count)];
                    Place(p, s, pick % Width, (pick / Width) % Height, pick / Cells == 1);
                }
                if (ok) return;
                clear = true;
            }
            throw new InvalidOperationException("Random placement failed.");
        }

        public bool Confirm(int p)
        {
            if (_phase != Placement || _ready[p] || !AllPlaced(p)) return false;
            _ready[p] = true;
            if (_ready[0] && _ready[1]) { _phase = Battle; _current = _starter; }
            return true;
        }

        // ---- battle ----

        public int ShotAt(int board, int cell) { return _shots[board][cell]; }

        public bool IsSunk(int board, int s)
        {
            for (int k = 0; k < ShipSizes[s]; k++) if (_shots[board][ShipCell(board, s, k)] != Hit) return false;
            return true;
        }

        public int ShipsLeft(int board) { int n = 0; for (int s = 0; s < Ships; s++) if (!IsSunk(board, s)) n++; return n; }

        public bool CanFire(int cell) { return _phase == Battle && cell >= 0 && cell < Cells && _shots[1 - _current][cell] == None; }

        // The current player fires at the other player's board.
        public SeaBattleRefShot Fire(int cell)
        {
            if (!CanFire(cell)) throw new InvalidOperationException("Illegal shot.");
            int board = 1 - _current;
            var shot = new SeaBattleRefShot { Board = board, Cell = cell, Ship = ShipAt(board, cell) };
            _shotsFired += _current == 0 ? 1 : 0;
            if (shot.Ship < 0)
            {
                _shots[board][cell] = Miss; shot.Result = Miss;
                shot.TurnPasses = true; _current = board;          // [D] a miss ends the turn
                return shot;
            }
            _shots[board][cell] = Hit; if (_current == 0) _hitsMade++;
            shot.Result = IsSunk(board, shot.Ship) ? Sunk : Hit;  // [D] a hit gives another shot
            if (ShipsLeft(board) == 0) { _phase = Over; _winner = 1 - board; shot.GameOver = true; }
            return shot;
        }

        // ---- bot ----

        public int BotTarget(Random random)
        {
            int board = 1 - _current;
            var open = new List<int>();
            for (int c = 0; c < Cells; c++) if (_shots[board][c] == None) open.Add(c);
            if (open.Count == 0) return -1;
            // [I] the tier value is the chance of a shot aimed at a hidden ship cell.
            if (random.NextDouble() < _skill)
            {
                var ship = new List<int>();
                foreach (int c in open) if (ShipAt(board, c) >= 0) ship.Add(c);
                if (ship.Count > 0) return ship[random.Next(ship.Count)];
            }
            // Follow up hits of ships not yet sunk.
            var wounded = new List<int>();
            for (int c = 0; c < Cells; c++)
                if (_shots[board][c] == Hit) { int s = ShipAt(board, c); if (s >= 0 && !IsSunk(board, s)) wounded.Add(c); }
            if (wounded.Count > 0)
            {
                var lined = new List<int>(); var adjacent = new List<int>();
                foreach (int c in wounded)
                {
                    int x = c % Width, y = c / Width;
                    for (int d = 0; d < 4; d++)
                    {
                        int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dy = d == 2 ? 1 : d == 3 ? -1 : 0;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                        int n = ny * Width + nx;
                        if (_shots[board][n] != None) continue;
                        // A wounded neighbour on the opposite side means this cell continues a line.
                        int bx = x - dx, by = y - dy;
                        bool line = bx >= 0 && by >= 0 && bx < Width && by < Height && wounded.Contains(by * Width + bx);
                        if (line) { if (!lined.Contains(n)) lined.Add(n); }
                        else if (!adjacent.Contains(n)) adjacent.Add(n);
                    }
                }
                if (lined.Count > 0) return lined[random.Next(lined.Count)];
                if (adjacent.Count > 0) return adjacent[random.Next(adjacent.Count)];
            }
            // Hunt: prefer cells where the smallest live ship still fits.
            int smallest = 99;
            for (int s = 0; s < Ships; s++) if (!IsSunk(board, s)) smallest = Math.Min(smallest, ShipSizes[s]);
            var fits = new List<int>();
            foreach (int c in open)
            {
                int x = c % Width, y = c / Width, run = 1;
                for (int k = x - 1; k >= 0 && _shots[board][y * Width + k] == None; k--) run++;
                for (int k = x + 1; k < Width && _shots[board][y * Width + k] == None; k++) run++;
                int col = 1;
                for (int k = y - 1; k >= 0 && _shots[board][k * Width + x] == None; k--) col++;
                for (int k = y + 1; k < Height && _shots[board][k * Width + x] == None; k++) col++;
                if (run >= smallest || col >= smallest) fits.Add(c);
            }
            var from = fits.Count > 0 ? fits : open;
            return from[random.Next(from.Count)];
        }

        // ---- save ----

        public void WriteTo(SeaBattleRefSave save)
        {
            save.version = 1; save.tier = _tier; save.vsBot = _vsBot; save.phase = _phase;
            save.ships = new int[2 * Ships * 4];
            for (int p = 0; p < 2; p++)
                for (int s = 0; s < Ships; s++)
                {
                    int i = (p * Ships + s) * 4;
                    save.ships[i] = _x[p, s]; save.ships[i + 1] = _y[p, s]; save.ships[i + 2] = _vertical[p, s] ? 1 : 0; save.ships[i + 3] = _placed[p, s] ? 1 : 0;
                }
            save.shots = new int[2 * Cells];
            for (int b = 0; b < 2; b++) Array.Copy(_shots[b], 0, save.shots, b * Cells, Cells);
            save.ready = (bool[])_ready.Clone();
            save.current = _current; save.starter = _starter; save.winner = _winner; save.skill = _skill;
            save.shotsFired = _shotsFired; save.hitsMade = _hitsMade;
        }

        public static SeaBattleRefGame FromSave(SeaBattleRefSave save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Unsupported Sea Battle save.");
            if (save.tier < 0 || save.tier >= Tiers || save.phase < 0 || save.phase > 2) throw new ArgumentException("Invalid Sea Battle state.");
            if (save.ships == null || save.ships.Length != 2 * Ships * 4 || save.shots == null || save.shots.Length != 2 * Cells || save.ready == null || save.ready.Length != 2)
                throw new ArgumentException("Invalid Sea Battle arrays.");
            if (save.current < 0 || save.current > 1 || save.starter < 0 || save.starter > 1 || save.winner < -1 || save.winner > 1 || save.skill < 0 || save.skill > 1)
                throw new ArgumentException("Invalid Sea Battle turn.");
            var g = new SeaBattleRefGame();
            g._tier = save.tier; g._vsBot = save.vsBot; g._current = save.current; g._starter = save.starter; g._skill = save.skill;
            g._shotsFired = Math.Max(0, save.shotsFired); g._hitsMade = Math.Max(0, save.hitsMade);
            for (int p = 0; p < 2; p++)
                for (int s = 0; s < Ships; s++)
                {
                    int i = (p * Ships + s) * 4;
                    g._x[p, s] = -1; g._y[p, s] = -1;
                    if (save.ships[i + 3] == 1)
                    {
                        if (!g.CanPlace(p, s, save.ships[i], save.ships[i + 1], save.ships[i + 2] == 1)) throw new ArgumentException("Invalid ship position.");
                        g._x[p, s] = save.ships[i]; g._y[p, s] = save.ships[i + 1]; g._vertical[p, s] = save.ships[i + 2] == 1; g._placed[p, s] = true;
                    }
                }
            for (int p = 0; p < 2; p++)
            {
                g._ready[p] = save.ready[p];
                if (g._ready[p] && !g.AllPlaced(p)) throw new ArgumentException("Ready without a full fleet.");
            }
            if (save.phase != Placement && !(g._ready[0] && g._ready[1])) throw new ArgumentException("Battle without both fleets.");
            for (int b = 0; b < 2; b++)
                for (int c = 0; c < Cells; c++)
                {
                    int v = save.shots[b * Cells + c];
                    if (v < 0 || v > 2) throw new ArgumentException("Invalid shot value.");
                    if (v != None && save.phase == Placement) throw new ArgumentException("Shots before the battle.");
                    if (v == Hit && g.ShipAt(b, c) < 0) throw new ArgumentException("Hit on open water.");
                    if (v == Miss && g.ShipAt(b, c) >= 0) throw new ArgumentException("Miss on a ship.");
                    g._shots[b][c] = v;
                }
            g._phase = save.phase;
            if (g._phase == Battle && (g.ShipsLeft(0) == 0 || g.ShipsLeft(1) == 0)) throw new ArgumentException("Finished battle not marked over.");
            if (g._phase == Over)
            {
                int loser = g.ShipsLeft(0) == 0 ? 0 : g.ShipsLeft(1) == 0 ? 1 : -1;
                if (loser < 0 || save.winner != 1 - loser) throw new ArgumentException("Invalid winner.");
                g._winner = save.winner;
            }
            return g;
        }
    }
}
