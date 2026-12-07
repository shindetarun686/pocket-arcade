$ErrorActionPreference = 'Stop'
# Compiles the reference patience models (Solitaire, Freecell, Spider,
# Spiderette) with Windows PowerShell's C# 5 compiler and checks: deals,
# legal / refused moves and their toast reasons, tap targets, scoring,
# draw 1/2/3 and recycling, undo counts and grants, Freecell cells per tier,
# locked bonus cell, pile-size rule (extra hard only), auto-moves and
# auto-finish, solver-vetted deals played to a win, Spider suits per tier,
# runs, deals, add column, undo/redo, saves and corrupt-save rejection.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\PatienceRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class PatienceRefChecks
    {
        public static int Assertions;
        public static string Report = "";
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static bool RejectsSol(SolitaireRefSave s) { try { SolitaireRefBoard.FromSave(s); return false; } catch (ArgumentException) { return true; } }
        static bool RejectsFc(FreecellRefSave s) { try { FreecellRefBoard.FromSave(s); return false; } catch (ArgumentException) { return true; } }
        static bool RejectsSp(SpiderRefSave s) { try { SpiderRefBoard.FromSave(s); return false; } catch (ArgumentException) { return true; } }
        static int C(int suit, int rank) { return suit * 13 + rank; }

        static void Step(string name, Action a) { try { a(); } catch (Exception e) { throw new Exception(name + " (after " + Assertions + " assertions): " + e.Message); } }
        public static int Run()
        {
            Step("Solitaire", Solitaire); Step("Freecell", Freecell); Step("Spider", Spider);
            return Assertions;
        }

        static void Solitaire()
        {
            // Deal shape.
            var b = SolitaireRefBoard.Deal(0, 42);
            for (int c = 0; c < 7; c++) { Check(b.Tableau[c].Count == c + 1, "Klondike column size"); Check(b.Hidden[c] == c, "Hidden count"); }
            Check(b.StockCards.Count == 24 && b.WasteCards.Count == 0, "Stock 24");
            Check(SolitaireRefBoard.TierCount == 3 && b.Draw == 1 && SolitaireRefBoard.Deal(1, 1).Draw == 2 && SolitaireRefBoard.Deal(2, 1).Draw == 3, "Draw 1/2/3 by tier");
            Check(SolitaireRefBoard.FoundationSuits[0] == 2 && SolitaireRefBoard.FoundationSuits[1] == 1 && SolitaireRefBoard.FoundationSuits[2] == 3 && SolitaireRefBoard.FoundationSuits[3] == 0, "Target pile suits H D S C");

            // Draw and recycle with the tier penalty.
            for (int tier = 0; tier < 3; tier++)
            {
                var d = SolitaireRefBoard.Deal(tier, 7); d.Score = 120;
                Check(d.DrawStock() && d.WasteCards.Count == tier + 1 && d.StockCards.Count == 24 - tier - 1, "Draw count tier " + tier);
                while (d.StockCards.Count > 0) d.DrawStock();
                int before = d.Score; Check(d.DrawStock() && d.StockCards.Count == 24 && d.WasteCards.Count == 0 && d.Recycles == 1, "Recycle");
                Check(d.Score == Math.Max(0, before + SolitaireRefBoard.RecyclePenalty[tier]), "Recycle penalty tier " + tier);
            }

            // Hand-built position for rule checks.
            var s = b.Save();
            s.tableau = new[] { C(3, 12), C(2, 11), C(0, 0), C(1, 4), C(3, 3) };
            s.counts = new[] { 2, 0, 1, 2, 0, 0, 0 }; s.hidden = new[] { 0, 0, 0, 1, 0, 0, 0 };
            var rest = new List<int>(); var used = new HashSet<int>(s.tableau);
            for (int x = 0; x < 52; x++) if (!used.Contains(x)) rest.Add(x);
            s.stock = rest.GetRange(1, rest.Count - 1).ToArray(); s.waste = new[] { rest[0] }; s.foundation = new int[4];
            var p = SolitaireRefBoard.FromSave(s);
            Check(p.Check(2, 0, 4) == PatienceRefusal.OnlyKings, "Only kings on empty column");
            Check(p.Check(3, 1, SolitaireRefBoard.FoundationBase + 0) == PatienceRefusal.OnlyAces, "Only aces on empty target");
            Check(p.Check(2, 0, SolitaireRefBoard.FoundationBase + 0) == PatienceRefusal.Basic, "Ace of clubs on hearts pile refused");
            Check(p.Check(2, 0, 3) == PatienceRefusal.AcesToTop, "Ace onto a column -> aces toast");
            Check(p.Check(3, 1, 0) == PatienceRefusal.Basic, "4S on QH refused");
            Check(p.AutoTarget(2, 0) == SolitaireRefBoard.FoundationBase + 3, "Ace of clubs taps to the clubs pile");
            Check(p.Move(2, 0, SolitaireRefBoard.FoundationBase + 3) && p.Foundation[3] == 1 && p.Score == 10, "Ace home +10");
            Check(p.Check(0, 0, 4) == PatienceRefusal.None, "King run to empty column");
            Check(p.AutoTarget(0, 0) < 0, "King run from column bottom is not tapped onto an empty column");
            Check(p.Move(0, 1, SolitaireRefBoard.FoundationBase + 0) == false, "Queen refused on empty hearts");
            int pScore = p.Score;
            Check(p.Move(3, 1, 0) == false, "5D cannot go on QH");
            Check(p.UndosLeft == SolitaireRefBoard.StartUndos && p.CanUndo, "Undo available");
            Check(p.Undo() && p.Foundation[3] == 0 && p.Tableau[2].Count == 1 && p.UndosLeft == SolitaireRefBoard.StartUndos - 1, "Undo restores");
            p.UndosLeft = 0; p.Move(2, 0, SolitaireRefBoard.FoundationBase + 3);
            Check(!p.Undo(), "No undo at 0"); p.GrantUndo(); Check(p.Undo() && p.UndosLeft == 0, "Granted undo works");
            // Waste to tableau scores 5; reveal after move.
            var w = SolitaireRefBoard.Deal(0, 3); int moved = 0;
            for (int k = 0; k < 200 && moved == 0; k++)
            {
                foreach (var m in w.AllMoves(false)) if (m[0] == SolitaireRefBoard.Waste && m[2] < 7) { int sc = w.Score; w.Move(m[0], m[1], m[2]); Check(w.Score == sc + 5, "Waste to tableau +5"); moved++; break; }
                if (moved == 0) w.DrawStock();
            }
            Check(moved == 1, "Found a waste play");

            // Proven seed lists: 60 per tier, sample re-proved.
            for (int tier = 0; tier < 3; tier++)
            {
                Check(PatienceRefSeeds.Solitaire[tier].Length == 60, "Solitaire seed list size");
                for (int k = 0; k < 2; k++) { var fd = SolitaireRefBoard.ForDeal(tier, k * 29); Check(fd.Vetted && fd.Draw == tier + 1 && SolitaireRefSolver.Solve(fd, 30000), "Listed Solitaire seed solves tier " + tier); }
            }
            Check(SolitaireRefBoard.ForDeal(0, 60).Seed != SolitaireRefBoard.ForDeal(0, 0).Seed, "Fresh seeds after the list");
            // Solver-vetted deals can be played out to a win by the solver path.
            int vetted = 0; var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int seed = 1; seed <= 6; seed++)
            {
                var v = SolitaireRefBoard.Create(seed % 3, seed * 101, 6, 12000);
                if (v.Vetted) vetted++;
                Check(SolitaireRefBoard.FromSave(v.Save()).Key() == v.Key(), "Round trip");
            }
            Check(vetted >= 4, "Most deals vetted winnable (" + vetted + "/6)");
            Report += " Solitaire vetted " + vetted + "/6 in " + watch.ElapsedMilliseconds + " ms.";
            // Random play keeps the invariants and eventually hits stuck/won or the cap.
            var r = SolitaireRefBoard.Create(0, 5);
            for (int k = 0; k < 300 && !r.Won && !r.IsStuck(); k++) r.PlayAnyMove();
            Check(SolitaireRefBoard.FromSave(r.Save()) != null, "Valid after play");
            // Stuck detection: empty stock, no plays.
            var st = b.Save(); st.tableau = new[] { C(3, 1), C(0, 1) }; st.counts = new[] { 1, 1, 0, 0, 0, 0, 0 }; st.hidden = new int[7];
            st.stock = new int[0]; var wl = new List<int>(); var keep = new HashSet<int> { C(3, 1), C(0, 1) };
            st.foundation = new[] { 13, 13, 0, 0 };
            for (int x = 0; x < 52; x++) if (!keep.Contains(x) && PatienceCard.Suit(x) != 2 && PatienceCard.Suit(x) != 1) wl.Add(x);
            // spades and clubs (except the two 2s) are in the waste, ordered so no play.
            wl.Sort((a, c) => PatienceCard.Rank(c).CompareTo(PatienceCard.Rank(a)));
            st.waste = wl.ToArray();
            var stuck = SolitaireRefBoard.FromSave(st);
            Check(!stuck.IsStuck(), "Aces in the cycle are playable");
            // Bad saves.
            var bad = b.Save(); bad.version = 1; Check(RejectsSol(bad), "Old version");
            bad = b.Save(); bad.stock = new int[0]; Check(RejectsSol(bad), "Missing cards");
            bad = b.Save(); bad.tableau[0] = bad.tableau[1]; Check(RejectsSol(bad), "Duplicate card");
            bad = b.Save(); bad.hidden[3] = 9; Check(RejectsSol(bad), "Bad hidden");
            Check(RejectsSol(null), "Null");
        }

        static void Freecell()
        {
            Check(FreecellRefBoard.TierCount == 4, "Four tiers");
            for (int tier = 0; tier < 4; tier++)
            {
                var d = FreecellRefBoard.Deal(tier, 11);
                Check(d.Slots == FreecellRefBoard.CellsPerTier[tier] + 1 && d.LockedSlot == d.Slots - 1, "Slots + locked bonus");
                Check(d.PileSizeRule == (tier == 3), "Pile-size rule only in extra hard");
                for (int c = 0; c < 8; c++) Check(d.Tableau[c].Count == (c < 4 ? 7 : 6), "Deal 7/6");
            }
            var b = FreecellRefBoard.Deal(2, 99);
            var s = b.Save();
            // Column 0: 9S 8H 7C ; column 1: 10D ; column 2: 5C 9H ; rest elsewhere.
            var tab = new List<int> { C(3, 8), C(2, 7), C(0, 6), C(1, 9), C(0, 4), C(2, 8) };
            var used = new HashSet<int>(tab); var others = new List<int>();
            for (int x = 0; x < 52; x++) if (!used.Contains(x)) others.Add(x);
            tab.AddRange(others);
            s.tableau = tab.ToArray(); s.counts = new[] { 3, 1, 2, others.Count, 0, 0, 0, 0 }; s.free = new int[b.Slots]; for (int i = 0; i < s.free.Length; i++) s.free[i] = -1;
            var p = FreecellRefBoard.FromSave(s);
            Check(p.Check(0, 0, 1) == PatienceRefusal.None, "9S-8H-7C onto 10D");
            Check(p.Check(2, 0, 1) == PatienceRefusal.NotInOrder, "5C 9H not in order");
            Check(p.Check(2, 1, 1) == PatienceRefusal.Basic, "9H on 10D same colour refused");
            Check(p.Check(0, 2, FreecellRefBoard.FreeBase + p.LockedSlot) == PatienceRefusal.FreeCellLocked, "Locked bonus cell");
            Check(p.Check(0, 1, FreecellRefBoard.FreeBase) == PatienceRefusal.OnlyOneCard, "One card per free cell");
            Check(p.Check(0, 2, FreecellRefBoard.FoundationBase) == PatienceRefusal.OnlyAces, "Only aces on targets");
            Check(p.Move(0, 2, FreecellRefBoard.FreeBase + 0) && p.Free[0] == C(0, 6), "To free cell");
            Check(p.Check(0, 1, FreecellRefBoard.FreeBase + 0) == PatienceRefusal.OnlyOneCard, "Occupied cell");
            Check(p.Undo() && p.Free[0] < 0 && p.Tableau[0].Count == 3 && p.Undos == 1, "Unlimited undo counts");
            Check(p.UnlockBonus() && p.LockedSlot == -1 && !p.UnlockBonus(), "Bonus unlock once");
            Check(p.Undo() == false && p.BonusUnlocked, "Unlock survives");
            // Pile-size rule in extra hard: fill cells, then a 3-card run needs capacity.
            var xs = p.Save(); xs.tier = 3; xs.free = new int[FreecellRefBoard.CellsPerTier[3] + 1]; for (int i = 0; i < xs.free.Length; i++) xs.free[i] = -1; xs.bonusUnlocked = false;
            var x3 = FreecellRefBoard.FromSave(xs);
            Check(x3.Capacity(1) == (3 + 1) * 16, "Capacity (cells+1)*2^empty");
            var ys = x3.Save(); var col3 = new List<int>(); int at = 0; for (int i = 0; i < 3; i++) at += ys.counts[i];
            // move three of column 3 into the cells and keep the rest
            ys.free[0] = ys.tableau[at]; ys.free[1] = ys.tableau[at + 1]; ys.free[2] = ys.tableau[at + 2];
            var nt = new List<int>(ys.tableau); nt.RemoveRange(at, 3); ys.tableau = nt.ToArray(); ys.counts[3] -= 3;
            // spread to fill empty columns 4..7 with one card each
            int[] cnt = ys.counts; int moveFrom = 3;
            for (int c = 4; c < 8; c++) { cnt[c] = 1; cnt[moveFrom]--; }
            // reorder: columns 4..7 cards are the last four cards of column 3 (already at the end of the array)
            var y3 = FreecellRefBoard.FromSave(ys);
            Check(y3.EmptyFreeCells == 0 && y3.EmptyColumns(-1) == 0 && y3.Capacity(1) == 1, "No capacity");
            Check(y3.Check(0, 0, 1) == PatienceRefusal.PileTooBig, "Pile too big in extra hard");
            var easy = ys; easy.tier = 2; easy.free = new[] { ys.free[0], ys.free[1], ys.free[2], -1 };
            Check(FreecellRefBoard.FromSave(easy).Check(0, 0, 1) == PatienceRefusal.None, "No pile rule below extra hard");
            // Auto moves and auto finish.
            var fin = b.Save(); var all = new List<int>();
            for (int r = 12; r >= 0; r--) for (int su = 0; su < 4; su++) all.Add(C(su, r));
            fin.tableau = all.ToArray(); fin.counts = new[] { 13, 13, 13, 13, 0, 0, 0, 0 };
            // columns: each holds descending ranks
            var cols = new List<int>[4]; for (int i = 0; i < 4; i++) cols[i] = new List<int>();
            for (int r = 12; r >= 0; r--) for (int su = 0; su < 4; su++) cols[su].Add(C(su, r));
            var flat = new List<int>(); foreach (var cl in cols) flat.AddRange(cl); fin.tableau = flat.ToArray(); fin.free = new int[b.Slots]; for (int i = 0; i < fin.free.Length; i++) fin.free[i] = -1;
            var f = FreecellRefBoard.FromSave(fin);
            Check(f.CanAutoFinish(), "Auto finish detected");
            int[] m; int steps = 0; while ((m = f.NextFinishMove()) != null && steps < 60) { f.ApplyAuto(m); steps++; }
            Check(f.Won && steps == 52, "Auto finish wins");
            Check(f.NextSafeAutoMove() == null, "No auto move when won");
            for (int tier = 0; tier < 4; tier++)
            {
                Check(PatienceRefSeeds.Freecell[tier].Length == 60, "Freecell seed list size");
                var fd = FreecellRefBoard.ForDeal(tier, 7 + tier); Check(fd.Vetted && FreecellRefSolver.Solve(fd, 40000), "Listed Freecell seed solves tier " + tier);
            }
            // Solver-vetted deals.
            int vetted = 0; var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int seed = 1; seed <= 8; seed++) { var v = FreecellRefBoard.Create(seed % 4, seed * 37, 8, 20000); if (v.Vetted) vetted++; Check(FreecellRefBoard.FromSave(v.Save()).Key() == v.Key(), "Round trip"); }
            Check(vetted >= 7, "Freecell deals vetted (" + vetted + "/8)");
            Report += " Freecell vetted " + vetted + "/8 in " + watch.ElapsedMilliseconds + " ms.";
            var r2 = FreecellRefBoard.Create(1, 77);
            for (int k = 0; k < 200 && !r2.Won && !r2.IsStuck(); k++) { r2.PlayAnyMove(); int[] a; int g = 0; while ((a = r2.NextSafeAutoMove()) != null && g++ < 60) r2.ApplyAuto(a); }
            Check(FreecellRefBoard.FromSave(r2.Save()) != null, "Valid after play");
            var bad = b.Save(); bad.version = 1; Check(RejectsFc(bad), "Old version");
            bad = b.Save(); bad.free = new int[2]; Check(RejectsFc(bad), "Bad cells");
            bad = b.Save(); bad.free[bad.free.Length - 1] = bad.tableau[0]; Check(RejectsFc(bad), "Card in locked cell / duplicate");
            Check(RejectsFc(null), "Null");
        }

        static void Spider()
        {
            Check(SpiderRefBoard.TierCount == 4, "Four tiers");
            var sp = SpiderRefBoard.Deal(false, 0, 5);
            Check(sp.BaseColumns == 10 && sp.Runs == 8 && sp.Stock.Count == 50 && sp.DealsLeft == 5, "Spider 10 columns, 5 deals");
            int dealt = 0; for (int c = 0; c < 10; c++) { dealt += sp.Tableau[c].Count; Check(sp.Hidden[c] == sp.Tableau[c].Count - 1, "One face up"); }
            Check(dealt == 54 && sp.Tableau[0].Count == 6 && sp.Tableau[9].Count == 5, "54 dealt");
            var sx = SpiderRefBoard.Deal(true, 0, 5);
            Check(sx.BaseColumns == 7 && sx.Runs == 4 && sx.Stock.Count == 24 && sx.DealsLeft == 4, "Spiderette 7 columns 24 stock");
            for (int c = 0; c < 7; c++) Check(sx.Tableau[c].Count == c + 1, "Spiderette Klondike shape");
            // Suits per tier.
            for (int tier = 0; tier < 4; tier++)
            {
                var d = SpiderRefBoard.Create(false, tier, 9); var suits = new HashSet<int>();
                foreach (var pile in d.Tableau) foreach (int c in pile) suits.Add(PatienceCard.Suit(c));
                foreach (int c in d.Stock) suits.Add(PatienceCard.Suit(c));
                Check(suits.Count == (tier == 3 ? 2 : 1), "Suits for tier " + tier);
                var ids = new HashSet<int>(); foreach (var pile in d.Tableau) foreach (int c in pile) Check(ids.Add(c), "Unique ids"); foreach (int c in d.Stock) Check(ids.Add(c), "Unique ids");
                Check(ids.Count == 104, "104 cards");
            }
            Check(SpiderRefBoard.Create(false, 0, 9).Openness() >= SpiderRefBoard.Create(false, 2, 9).Openness(), "Easy deal at least as open as hard");
            // Hand-built: column 0 = K..2 spades (hidden 0), column 1 = A spades; move completes a run.
            var s = sp.Save(); var tab = new List<int>(); for (int r = 12; r >= 1; r--) tab.Add(C(3, r));
            tab.Add(C(3, 0)); var counts = new int[11]; counts[0] = 12; counts[1] = 1;
            var restIds = new List<int>(); var used = new HashSet<int>(tab);
            foreach (var pile in sp.Tableau) foreach (int c in pile) if (!used.Contains(c)) restIds.Add(c);
            foreach (int c in sp.Stock) if (!used.Contains(c)) restIds.Add(c);
            // the chosen ids (copy 0) may already be in rest under the same id; remove duplicates
            var unique = new List<int>(); foreach (int c in restIds) if (used.Add(c)) unique.Add(c);
            int need = 104 - 13; var stockList = unique.GetRange(0, Math.Min(need, unique.Count));
            // put 8 cards in each of columns 2..9 face down except top, rest to stock
            int at = 0;
            for (int c = 2; c < 10; c++) { counts[c] = 5; for (int k = 0; k < 5; k++) tab.Add(stockList[at++]); }
            s.tableau = tab.ToArray(); s.counts = counts; s.hidden = new int[11]; for (int c = 2; c < 10; c++) s.hidden[c] = 4;
            s.stock = stockList.GetRange(at, stockList.Count - at).ToArray(); s.completed = new int[0];
            var p = SpiderRefBoard.FromSave(s);
            Check(p.IsRun(0, 0) && p.Check(1, 0, 0) == PatienceRefusal.None, "Ace onto 2");
            Check(p.Move(1, 0, 0) && p.Completed.Count == 1 && p.Tableau[0].Count == 0 && p.LastCompletedPile == 0, "Run completed and removed");
            Check(!p.CanDeal, "Cannot deal with an empty column");
            Check(p.Undo() && p.Completed.Count == 0 && p.Tableau[0].Count == 12 && p.CanRedo, "Undo run");
            Check(p.Redo() && p.Completed.Count == 1 && !p.CanRedo, "Redo run");
            Check(p.AddColumn() && p.ActiveColumns == 11 && !p.AddColumn(), "Add column once");
            Check(p.Check(2, 4, 10) == PatienceRefusal.None, "Move into the new column");
            Check(p.Undo() && p.ExtraColumn, "Extra column survives undo");
            // Refusals.
            var q = SpiderRefBoard.Deal(false, 3, 21);
            int notRun = 0; for (int c = 0; c < 10; c++) if (q.Check(c, q.Hidden[c] - 1 >= 0 ? q.Hidden[c] - 1 : 0, (c + 1) % 10) != PatienceRefusal.None) notRun++;
            Check(notRun == 10, "Face-down cards cannot move");
            // Deal row.
            var dr = SpiderRefBoard.Deal(false, 0, 3); int before = dr.Tableau[0].Count;
            Check(dr.DealRow() && dr.Tableau[0].Count == before + 1 && dr.Stock.Count == 40 && dr.DealsLeft == 4, "Deal a row");
            Check(dr.Undo() && dr.Stock.Count == 50, "Undo deal");
            // Spiderette last deal of 3 cards.
            var de = SpiderRefBoard.Deal(true, 0, 3); int deals = 0; while (de.DealRow()) deals++;
            Check(deals == 4 && de.Stock.Count == 0, "Spiderette 3 full + 1 short deal");
            // Random play keeps invariants.
            var rp = SpiderRefBoard.Create(true, 1, 8);
            for (int k = 0; k < 400 && !rp.Won && !rp.IsStuck(); k++) if (!rp.PlayAnyMove()) break;
            Check(SpiderRefBoard.FromSave(rp.Save()) != null, "Valid after play");
            var bad = sp.Save(); bad.version = 1; Check(RejectsSp(bad), "Old version");
            bad = sp.Save(); bad.stock = new int[0]; Check(RejectsSp(bad), "Missing cards");
            bad = sp.Save(); bad.tableau[1] = bad.tableau[0]; Check(RejectsSp(bad), "Duplicate");
            bad = sp.Save(); bad.counts[10] = 1; bad.counts[9]--; Check(RejectsSp(bad), "Card in locked column");
            Check(RejectsSp(null), "Null");
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.PatienceRefChecks]::Run()
Write-Output ("PASS: {0} patience model assertions in {1:N2} seconds.{2} Rules/tiers from the original APK data where marked [D]; solvers and tuning independently designed. Not original-app parity." -f $count, $watch.Elapsed.TotalSeconds, [PocketArcade.Tests.PatienceRefChecks]::Report)
