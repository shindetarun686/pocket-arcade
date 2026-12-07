$ErrorActionPreference = 'Stop'
# Compiles the Dominoes (107_DOMINO) reference model with Windows
# PowerShell's C# 5 compiler and checks the double-six set, the deal, the
# highest-double opening, matching, the spinner sides, multiple-of-5 scoring,
# drawing / passing, round end with the rival-hand bonus, the target score,
# bot tiers, the board layout turns, full simulated games and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\DominoRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class DominoRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool Rejects(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
        static bool Invalid(Action action) { try { action(); return false; } catch (InvalidOperationException) { return true; } }
        static int T(int a, int b) { return DominoRefTiles.Id(a, b); }

        static int TotalTiles(DominoRefMatch m) { return m.Hands[0].Count + m.Hands[1].Count + m.Boneyard.Count + m.Board.Count; }

        // Board with a fixed root and moves.
        static DominoRefBoard Board(int root) { var b = new DominoRefBoard(); b.SetRoot(root); return b; }

        public static int Run()
        {
            // ---- tile set ----
            var seen = new HashSet<string>();
            int pips = 0, doubles = 0;
            for (int i = 0; i < DominoRefTiles.Count; i++)
            {
                Check(DominoRefTiles.A(i) <= DominoRefTiles.B(i) && DominoRefTiles.B(i) <= 6, "Tile values out of order.");
                Check(seen.Add(DominoRefTiles.A(i) + "-" + DominoRefTiles.B(i)), "Duplicate tile.");
                Check(DominoRefTiles.Id(DominoRefTiles.B(i), DominoRefTiles.A(i)) == i, "Id lookup wrong.");
                pips += DominoRefTiles.Pips(i); if (DominoRefTiles.IsDouble(i)) doubles++;
            }
            Check(seen.Count == 28 && pips == 168 && doubles == 7, "Double-six set wrong.");
            Check(DominoRefTiles.Other(T(2, 5), 5) == 2 && DominoRefTiles.Other(T(4, 4), 4) == 4, "Other end wrong.");

            // ---- scoring and the spinner ----
            var b1 = Board(T(5, 5));
            Check(b1.Spinner && b1.Points() == 10 && DominoRefBoard.Scoring(b1.Points()) == 10, "Opening 5-5 should count 10.");
            Check(b1.CanPlay(T(5, 0), DominoRefBoard.Left) && b1.CanPlay(T(5, 0), DominoRefBoard.Right), "Spinner left/right should accept a 5.");
            Check(!b1.CanPlay(T(5, 0), DominoRefBoard.Up) && !b1.Active(DominoRefBoard.Up), "Up side must stay closed before both long sides are used.");
            b1.Play(T(5, 0), DominoRefBoard.Right);
            Check(b1.Points() == 10, "5-5 spinner (10, one side open) + 0 end = 10.");
            b1.Play(T(5, 3), DominoRefBoard.Left);
            Check(b1.SidesOpen && b1.Active(DominoRefBoard.Up) && b1.Points() == 3, "Both sides used: spinner no longer counts (0 + 3).");
            b1.Play(T(5, 2), DominoRefBoard.Up);
            Check(b1.Points() == 5 && DominoRefBoard.Scoring(5) == 5, "Up side end added: 0 + 3 + 2 = 5.");
            b1.Play(T(0, 0), DominoRefBoard.Right);
            Check(b1.Points() == 5, "Double at an end counts both halves (0+0).");
            b1.Play(T(3, 3), DominoRefBoard.Left);
            Check(b1.Points() == 8 && DominoRefBoard.Scoring(8) == 0, "Double 3-3 counts 6: 0 + 6 + 2 = 8 (no score).");
            Check(Rejects(() => b1.Play(T(6, 6), DominoRefBoard.Down)), "Mismatched tile accepted.");
            var b2 = Board(T(2, 3));
            Check(!b2.Spinner && b2.Points() == 5 && b2.EndValue(DominoRefBoard.Left) == 2 && b2.EndValue(DominoRefBoard.Right) == 3, "Non-double opening ends wrong.");
            Check(!b2.CanPlay(T(2, 2), DominoRefBoard.Up), "Non-double root has no up side.");
            b2.Play(T(3, 6), DominoRefBoard.Right);
            Check(b2.Points() == 8, "2 + 6 = 8.");
            Check(b2.PointsIf(T(2, 4), DominoRefBoard.Left) == 10 && b2.Points() == 8, "PointsIf must not change the board.");

            // ---- layout ----
            var lay = Board(T(6, 6));
            int[] chain = { 6, 1, 2, 3, 4, 5, 0, 1, 3 };
            lay.Play(T(6, 1), DominoRefBoard.Right);
            int end = 1;
            for (int i = 2; i < chain.Length; i++) { int next = chain[i]; if (next == end) continue; lay.Play(T(end, next), DominoRefBoard.Right); end = next; }
            lay.Play(T(6, 4), DominoRefBoard.Left);
            var placed = lay.Layout();
            Check(placed.Count == lay.Count && placed[0].Vertical && placed[0].X == 0 && placed[0].Y == 0, "Spinner root should lie across at the origin.");
            // Right leg: 3 tiles along +x, then the 4th turns downward.
            Check(!placed[1].Vertical && placed[1].X > 0 && placed[1].Y == 0, "First right tile should go right.");
            Check(placed[4].Vertical && placed[4].Y < 0, "Right branch should turn down after 3 tiles.");
            for (int i = 0; i < placed.Count; i++)
                for (int k = i + 1; k < placed.Count; k++)
                {
                    float wi = placed[i].Vertical ? 1 : 2, hi = placed[i].Vertical ? 2 : 1, wk = placed[k].Vertical ? 1 : 2, hk = placed[k].Vertical ? 2 : 1;
                    bool overlapX = Math.Abs(placed[i].X - placed[k].X) < (wi + wk) / 2 - .01f, overlapY = Math.Abs(placed[i].Y - placed[k].Y) < (hi + hk) / 2 - .01f;
                    Check(!(overlapX && overlapY), "Layout tiles overlap.");
                }
            var prev = lay.Preview(T(3, 2), DominoRefBoard.Right);
            Check(prev.Tile == T(3, 2) && prev.Near == 3 && prev.Far == 2, "Preview should show the new tile at the right end.");

            // ---- deal ----
            for (int s = 0; s < 40; s++)
            {
                var m = DominoRefMatch.New(s % 3, s);
                Check(TotalTiles(m) == 28 && m.Board.Count == 1 && m.Boneyard.Count == 14, "Deal must use all 28 tiles (7 + 7 + 14, one opened).");
                Check(m.Hands[0].Count + m.Hands[1].Count == 13, "The opener's domino must leave its hand.");
                int opener = m.LastPlayer;
                Check(m.Current == 1 - opener, "The other player moves after the opening.");
                // The opening tile is the highest double dealt.
                int root = m.Board.Root, best = -1;
                foreach (var h in m.Hands) foreach (int t in h) if (DominoRefTiles.IsDouble(t)) best = Math.Max(best, DominoRefTiles.A(t));
                if (DominoRefTiles.IsDouble(root)) Check(DominoRefTiles.A(root) > best, "Opening double is not the highest.");
                Check(m.Scores[opener] == DominoRefBoard.Scoring(m.Board.Points()) && m.Scores[1 - opener] == 0, "Opening score wrong.");
                Check(m.Difficulty >= DominoRefMatch.TierLow[m.Tier] && m.Difficulty <= DominoRefMatch.TierHigh[m.Tier], "Difficulty outside the tier interval.");
            }

            // ---- draw / pass / play rules ----
            var g = DominoRefMatch.New(1, 7);
            int me = g.Current;
            Check(Invalid(() => g.Play(1 - me, g.Hands[1 - me][0], 1)), "Playing out of turn accepted.");
            if (g.CanPlay(me)) Check(g.Draw(me) == -1, "Drawing with a playable tile accepted.");
            Check(Invalid(() => g.Pass(me)), "Passing with a move (or a boneyard) accepted.");
            int guard = 0;
            while (!g.CanPlay(g.Current) && g.Boneyard.Count > 0 && guard++ < 20) { int c = g.Boneyard.Count; Check(g.Draw(g.Current) >= 0 && g.Boneyard.Count == c - 1, "Draw failed."); }
            var mv = g.Moves(g.Current)[0];
            int scoreBefore = g.Scores[g.Current], who = g.Current;
            int got = g.Play(who, mv.Tile, mv.Branch);
            Check(got % 5 == 0 && g.Scores[who] == scoreBefore + got && g.LastPlayer == who && g.Current == 1 - who, "Play scoring / turn passing wrong.");

            // ---- full games: invariants, round end bonus, target ----
            int rounds = 0, finished = 0, stuck = 0;
            for (int s = 0; s < 30; s++)
            {
                var m = DominoRefMatch.New(s % 3, 1000 + s);
                for (int step = 0; step < 4000 && !m.Over; step++)
                {
                    if (m.RoundOver)
                    {
                        rounds++;
                        if (m.Hands[0].Count > 0 && m.Hands[1].Count > 0) stuck++;
                        Check(m.HandBonus[0] == DominoRefMatch.HandPips(m.Hands[1]) && m.HandBonus[1] == DominoRefMatch.HandPips(m.Hands[0]), "Round end must award the rival's pips.");
                        m.NextRound();
                        Check(TotalTiles(m) == 28 && m.RoundScores[0] + m.RoundScores[1] == DominoRefBoard.Scoring(m.Board.Points()), "New round not dealt cleanly.");
                        continue;
                    }
                    int p = m.Current;
                    while (m.MustDraw(p)) m.Draw(p);
                    if (!m.CanPlay(p)) { m.Pass(p); continue; }
                    var moves = m.Moves(p);
                    var choice = p == 1 ? m.ChooseBot() : moves[(step * 7) % moves.Count];
                    int before = m.Scores[p];
                    int pts = m.Play(p, choice.Tile, choice.Branch);
                    Check(pts % 5 == 0 && m.Scores[p] >= before + pts, "Scores must only grow by multiples of 5 during play.");
                    Check(TotalTiles(m) == 28, "Tiles lost during play.");
                }
                Check(m.Over, "Game did not finish.");
                finished++;
                Check(m.Scores[m.Winner] >= m.Target && m.Scores[m.Winner] > m.Scores[1 - m.Winner] && m.Wins[m.Winner] == 1, "Winner must have reached the target with the higher total.");
                Check(Invalid(() => m.NextRound()), "Next round after the end accepted.");
                var re = m.Rematch();
                Check(!re.Over && re.Scores[0] + re.Scores[1] == DominoRefBoard.Scoring(re.Board.Points()) && re.Round == 1 && re.Wins[m.Winner] == 1, "Rematch state wrong.");
            }
            Check(finished == 30 && rounds >= 30, "Simulated games too short.");
            Check(DominoRefMatch.DefaultTarget == 150, "Target score should be 150.");

            // ---- bot tiers ----
            for (int t = 0; t < 3; t++)
                for (int s = 0; s < 10; s++)
                {
                    var m = DominoRefMatch.New(t, 50 + s);
                    float d = m.MoveDifficulty();
                    Check(Math.Abs(d - m.Difficulty) <= m.Difficulty * .2f + 1e-4, "Move difficulty variation beyond 20 %.");
                }
            // Hard beats easy over many games (bot vs bot, seats swapped).
            int hardWins = 0, games = 0;
            for (int s = 0; s < 24; s++)
            {
                var hard = DominoRefMatch.New(2, 300 + s); var easy = DominoRefMatch.New(0, 300 + s);
                var m = DominoRefMatch.New(2, 300 + s);
                int hardSeat = s % 2;
                for (int step = 0; step < 4000 && !m.Over; step++)
                {
                    if (m.RoundOver) { m.NextRound(); continue; }
                    int p = m.Current;
                    while (m.MustDraw(p)) m.Draw(p);
                    if (!m.CanPlay(p)) { m.Pass(p); continue; }
                    // Borrow each bot's difficulty for its seat.
                    m.Difficulty = p == hardSeat ? hard.Difficulty : easy.Difficulty;
                    m.Tier = p == hardSeat ? 2 : 0;
                    var c = m.ChooseBot();
                    m.Play(p, c.Tile, c.Branch);
                }
                games++; if (m.Winner == hardSeat) hardWins++;
            }
            Check(hardWins * 2 > games, "Hard bot should beat the easy bot most of the time (" + hardWins + "/" + games + ").");
            var bt = DominoRefMatch.New(1, 77);
            if (bt.Current == 1) { string log = bt.BotTurn(); Check(log.StartsWith("play") || log.StartsWith("pass"), "Bot turn log wrong."); Check(bt.Current == 0 || bt.RoundOver, "Bot turn did not hand back the turn."); }

            // ---- saves ----
            var sv = DominoRefMatch.New(2, 99);
            for (int i = 0; i < 6 && !sv.RoundOver; i++) { int p = sv.Current; while (sv.MustDraw(p)) sv.Draw(p); if (!sv.CanPlay(p)) sv.Pass(p); else { var c = sv.Moves(p)[0]; sv.Play(p, c.Tile, c.Branch); } }
            var back = DominoRefMatch.FromSave(sv.ToSave());
            Check(back.Board.Count == sv.Board.Count && back.Board.Points() == sv.Board.Points() && back.Hands[0].Count == sv.Hands[0].Count && back.Boneyard.Count == sv.Boneyard.Count, "Save round trip lost the table.");
            Check(back.Scores[0] == sv.Scores[0] && back.Scores[1] == sv.Scores[1] && back.Current == sv.Current && back.Tier == 2 && back.Target == 150, "Save round trip lost state.");
            Check(Rejects(() => DominoRefMatch.FromSave(null)), "Null save accepted.");
            var dup = sv.ToSave(); dup.hand0[0] = dup.hand1[0]; Check(Rejects(() => DominoRefMatch.FromSave(dup)), "Duplicate tile accepted.");
            var miss = sv.ToSave(); miss.boneyard = new int[0]; Check(Rejects(() => DominoRefMatch.FromSave(miss)), "Missing tiles accepted.");
            var badTier = sv.ToSave(); badTier.tier = 3; Check(Rejects(() => DominoRefMatch.FromSave(badTier)), "Tier 3 accepted.");
            var badVer = sv.ToSave(); badVer.version = 2; Check(Rejects(() => DominoRefMatch.FromSave(badVer)), "Version 2 accepted.");
            var badChain = sv.ToSave();
            if (badChain.branchTiles.Length >= 2) { int t0 = badChain.branchTiles[0]; badChain.branchTiles[0] = badChain.hand0[0]; badChain.hand0[0] = t0; Check(Rejects(() => DominoRefMatch.FromSave(badChain)), "Broken chain accepted."); }
            Check(Rejects(() => DominoRefMatch.New(3, 1)), "Tier 3 match created.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.DominoRefChecks]::Run()
Write-Output ("PASS: {0} Dominoes reference model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
