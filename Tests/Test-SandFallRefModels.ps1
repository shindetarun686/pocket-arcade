$ErrorActionPreference = 'Stop'
# Compiles the SAND FALL (121_SANDFALL) reference model with Windows
# PowerShell's C# 5 compiler and checks the APK-derived tier settings, the
# five piece shapes and rotation, falling / landing / merging into sand,
# grain settling, left-to-right same-colour clears (and rainbow wild
# grains), colour and speed growth per line, the limit-bar game over, the
# Rainbow / Clear / Erase / Undo powers, determinism and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SandFallRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class SandFallRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        const int W = SandFallRefGame.W, H = SandFallRefGame.H;

        static void Band(SandFallRefGame g, int y0, int rows, int color)
        {
            for (int y = y0; y < y0 + rows; y++) for (int x = 0; x < W; x++) g.Grid[y * W + x] = (byte)color;
        }

        static bool Floating(SandFallRefGame g)
        {
            for (int y = 0; y < H - 1; y++) for (int x = 0; x < W; x++)
                if (g.Grid[y * W + x] != 0 && g.Grid[(y + 1) * W + x] == 0) return true;
            return false;
        }

        public static int Run()
        {
            // ---- APK tier settings ----
            Check(SandFallRefGame.StartColors[0] == 3 && SandFallRefGame.MaxColors[2] == 6 && SandFallRefGame.LinesPerColor == 5, "Colour settings changed.");
            Check(SandFallRefGame.SpeedStart[0] == .2 && SandFallRefGame.SpeedMax[2] == .78, "Speed settings changed.");
            Check(SandFallRefGame.W == 80 && SandFallRefGame.H == 192 && SandFallRefGame.Tile == 8, "Grid size changed.");
            Check(Rejects(() => new SandFallRefGame(3, 1)), "Tier 3 accepted.");

            // ---- piece shapes ----
            int[] tileCounts = { 5, 4, 4, 4, 4 };
            for (int t = 0; t < 5; t++)
            {
                for (int r = 0; r < 4; r++)
                {
                    var tiles = SandFallRefGame.Tiles(t, r);
                    Check(tiles.Length / 2 == tileCounts[t], "Tile count wrong for " + SandFallRefGame.TypeNames[t]);
                    int tw, th; SandFallRefGame.TileSize(t, r, out tw, out th);
                    Check(tw <= 4 && th <= 4, "Piece larger than MAX_PIECE_TILES.");
                    for (int i = 0; i < tiles.Length; i += 2) Check(tiles[i] >= 0 && tiles[i + 1] >= 0, "Negative tile.");
                }
                var a = SandFallRefGame.Tiles(t, 0); var b = SandFallRefGame.Tiles(t, 4);
                Check(string.Join(",", a) == string.Join(",", b), "Four rotations do not return the piece.");
            }
            int lw, lh; SandFallRefGame.TileSize(2, 0, out lw, out lh); Check(lw == 4 && lh == 1, "Line not horizontal.");
            SandFallRefGame.TileSize(2, 1, out lw, out lh); Check(lw == 1 && lh == 4, "Line did not rotate upright.");

            // ---- new game ----
            for (int t = 0; t < 3; t++)
            {
                var n = new SandFallRefGame(t, 5);
                Check(n.NumColors == SandFallRefGame.StartColors[t] && n.Color >= 1 && n.Color <= n.NumColors, "Start colours wrong.");
                Check(n.Y == 0 && n.X >= 0 && n.X + n.PieceW <= W && Math.Abs(n.X + n.PieceW / 2 - W / 2) <= 4, "Piece not centred at the top.");
                Check(n.GrainCount() == 0 && n.Score == 0 && !n.Over, "New board not empty.");
            }

            // ---- falling speed ----
            var g = new SandFallRefGame(0, 9);
            for (int i = 0; i < 10; i++) g.Step();
            Check(Math.Abs(g.Y - 2.0) < 1e-6, "Piece did not fall 0.2 grains per step: " + g.Y);
            g.Lines = 10; Check(Math.Abs(g.FallSpeed - (.2 + .09)) < 1e-9, "Fall speed does not grow per line.");
            g.Lines = 1000; Check(g.FallSpeed == .67, "Fall speed not capped.");
            g.Lines = 5; Check(g.NumColors == 4, "Colours did not grow after 5 lines.");
            g.Lines = 50; Check(g.NumColors == 4, "Colours not capped.");
            g.Lines = 0;

            // ---- moving and rotating ----
            g.MoveTo(-50); Check(g.X == 0, "Piece passed the left wall.");
            g.MoveTo(500); Check(g.X == W - g.PieceW, "Piece passed the right wall.");
            int w0 = g.PieceW, h0 = g.PieceH;
            bool rotated = g.Rotate();
            Check(rotated && g.PieceW == h0 && g.PieceH == w0 && g.X + g.PieceW <= W, "Rotation failed near the wall.");

            // ---- landing and merging into sand ----
            var l = new SandFallRefGame(1, 3);
            int type = l.Type, color = l.Color;
            int grains = SandFallRefGame.Tiles(type, 0).Length / 2 * 64;
            l.DropAndSettle(3000);
            Check(l.Pieces == 1 && l.GrainCount() == grains, "Landed piece did not become " + grains + " grains: " + l.GrainCount());
            Check(!Floating(l), "Grains left floating after settling.");
            Check(l.Y < 2 && l.Landings == 1, "Next piece not spawned at the top.");
            bool colourOk = true;
            for (int i = 0; i < l.Grid.Length; i++) if (l.Grid[i] != 0 && SandFallRefGame.BaseColor(l.Grid[i]) != color) colourOk = false;
            Check(colourOk, "Landed grains changed colour.");
            int tones = 0; for (int i = 0; i < l.Grid.Length; i++) if (l.Grid[i] != 0 && SandFallRefGame.Tone(l.Grid[i]) != 0) tones++;
            Check(tones > grains / 4, "Piece grains have no border / alternate tones.");

            // ---- sand flows: a tall column spreads into a pile ----
            var p = new SandFallRefGame(0, 4);
            for (int y = 100; y < H; y++) for (int x = 38; x < 42; x++) p.Grid[y * W + x] = 1 | (0 << 4);
            int before = p.GrainCount();
            for (int i = 0; i < 400; i++) p.Step();
            Check(p.GrainCount() == before || p.Lines > 0, "Grains were lost while flowing.");
            Check(!Floating(p), "Pile has floating grains.");
            Check(p.HighestRow() > 150, "Column did not spread out: top row " + p.HighestRow());

            // ---- left-to-right clear ----
            var c = new SandFallRefGame(0, 6);
            Band(c, H - 6, 6, 2);
            int removed = c.CheckCompletions();
            Check(removed == 1 && c.GrainCount() == 0 && c.Lines == 1 && c.Clears.Count == 1, "Full band was not cleared.");
            Check(c.Clears[0].Grains == 6 * W && c.Clears[0].BoardCleared && c.Score == SandFallRefGame.PointsFor(6 * W, 1, true), "Clear event / score wrong.");
            var gap = new SandFallRefGame(0, 6);
            Band(gap, H - 6, 6, 2);
            for (int y = H - 6; y < H; y++) gap.Grid[y * W + 40] = 3;
            Check(gap.CheckCompletions() == 0 && gap.GrainCount() == 6 * W, "Band split by another colour was cleared.");
            for (int y = H - 6; y < H; y++) gap.Grid[y * W + 40] = SandFallRefGame.Rainbow;
            Check(gap.CheckCompletions() == 1 && gap.GrainCount() == 0, "Rainbow grains did not join the band.");
            var diag = new SandFallRefGame(0, 6);
            for (int x = 0; x < W; x++) { diag.Grid[(H - 1) * W + x] = (byte)(x < 40 ? 1 : 3); diag.Grid[(H - 2) * W + x] = (byte)(x >= 40 ? 1 : 3); }
            Check(diag.CheckCompletions() == 0, "Diagonal-only contact counted as connected.");
            var two = new SandFallRefGame(0, 6);
            Band(two, H - 4, 2, 1); Band(two, H - 2, 2, 4);
            Check(two.CheckCompletions() == 2 && two.Combo == 2 && two.Lines == 2, "Two bands were not both cleared with a combo.");

            // ---- game over at the limit bar ----
            var o = new SandFallRefGame(2, 8);
            for (int y = SandFallRefGame.LimitRow + 2; y < H; y++) for (int x = 0; x < W; x++) o.Grid[y * W + x] = (byte)(1 + ((x / 4) % 2) * 2);
            o.DropAndSettle(3000);
            Check(o.Over, "Piece landing over the limit bar did not end the game.");
            o.Step(); Check(o.Over, "Game resumed after game over.");
            var low = new SandFallRefGame(0, 8);
            for (int y = H - 30; y < H; y++) for (int x = 0; x < W; x++) low.Grid[y * W + x] = (byte)(1 + ((x / 4) % 2) * 2);
            low.DropAndSettle(3000); Check(!low.Over, "Low pile ended the game.");

            // ---- power-ups ----
            var pw = new SandFallRefGame(0, 12);
            Check(pw.UseRainbow() && pw.IsRainbow && pw.RainbowsLeft == 2 && !pw.CanRainbow, "Rainbow power failed.");
            Check(SandFallRefGame.BaseColor(pw.PieceGrain(pw.PieceW / 2 - 4 + 4, 4 + 0)) == SandFallRefGame.Rainbow || pw.PieceGrain(4, 4) == 0 || SandFallRefGame.BaseColor(pw.PieceGrain(4, 4)) == SandFallRefGame.Rainbow, "Rainbow piece not wild.");
            Band(pw, H - 60, 60, 2);
            for (int y = H - 60; y < H; y++) pw.Grid[y * W] = 3;   // keep it from clearing
            int sw = pw.UseSweep();
            Check(sw > 0 && pw.SweepsLeft == 2, "Clear power removed nothing.");
            bool bottomEmpty = true; for (int y = H - 38; y < H; y++) for (int x = 0; x < W; x++) if (pw.Grid[y * W + x] != 0) bottomEmpty = false;
            Check(bottomEmpty, "Clear power left grains in the bottom 20 %.");
            int er = pw.UseErase(2);
            Check(er > 0 && pw.ErasesLeft == 2 && pw.ColorsOnBoard().IndexOf(2) < 0, "Erase power left the colour.");
            Check(pw.UseErase(6) == 0 && pw.ErasesLeft == 2, "Erasing an absent colour spent a power.");

            // ---- undo ----
            var u = new SandFallRefGame(0, 15);
            Check(!u.CanUndo, "Undo before any landing.");
            int firstType = u.Type;
            u.DropAndSettle(3000);
            Check(u.CanUndo && u.Undo(), "Undo after a landing failed.");
            Check(u.GrainCount() == 0 && u.Pieces == 0 && u.Type == firstType && u.UndosLeft == 2, "Undo did not restore the board.");

            // ---- determinism ----
            var d1 = new SandFallRefGame(1, 77); var d2 = new SandFallRefGame(1, 77);
            for (int k = 0; k < 6; k++)
            {
                d1.MoveTo(k * 13); d2.MoveTo(k * 13); if (k % 2 == 0) { d1.Rotate(); d2.Rotate(); }
                d1.DropAndSettle(3000); d2.DropAndSettle(3000);
            }
            bool same = d1.Score == d2.Score && d1.Pieces == d2.Pieces;
            for (int i = 0; i < d1.Grid.Length && same; i++) if (d1.Grid[i] != d2.Grid[i]) same = false;
            Check(same, "Simulation not deterministic.");
            Check(!Floating(d1), "Floating grains after six pieces.");

            // ---- saves ----
            var sv = SandFallRefGame.FromSave(d1.ToSave());
            bool eq = sv.Score == d1.Score && sv.Type == d1.Type && sv.X == d1.X && sv.NextType == d1.NextType;
            for (int i = 0; i < sv.Grid.Length && eq; i++) if (sv.Grid[i] != d1.Grid[i]) eq = false;
            Check(eq, "Save round trip lost state.");
            sv.DropAndSettle(3000); d1.DropAndSettle(3000);
            Check(sv.NextType == d1.NextType && sv.NextColor == d1.NextColor, "Random stream not restored.");
            Check(Rejects(() => SandFallRefGame.FromSave(null)), "Null save accepted.");
            var bad = d1.ToSave(); bad.version = 9; Check(Rejects(() => SandFallRefGame.FromSave(bad)), "Wrong version accepted.");
            var badGrid = d1.ToSave(); badGrid.grid = Convert.ToBase64String(new byte[10]); Check(Rejects(() => SandFallRefGame.FromSave(badGrid)), "Short grid accepted.");
            var badText = d1.ToSave(); badText.grid = "%%%"; Check(Rejects(() => SandFallRefGame.FromSave(badText)), "Bad grid text accepted.");
            var badGrain = d1.ToSave(); var bytes = new byte[W * H]; bytes[5] = 15; badGrain.grid = Convert.ToBase64String(bytes); Check(Rejects(() => SandFallRefGame.FromSave(badGrain)), "Bad grain accepted.");
            var badType = d1.ToSave(); badType.type = 5; Check(Rejects(() => SandFallRefGame.FromSave(badType)), "Bad piece accepted.");
            var badX = d1.ToSave(); badX.x = 79; Check(Rejects(() => SandFallRefGame.FromSave(badX)), "Piece outside the stage accepted.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.SandFallRefChecks]::Run()
Write-Output ("PASS: {0} SAND FALL reference model assertions in {1:N2} seconds. Independent rules and sand simulation only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
