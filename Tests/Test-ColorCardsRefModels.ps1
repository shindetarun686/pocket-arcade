$ErrorActionPreference = 'Stop'
# Compiles the Color Cards reference model (ColorCardsRefModels.cs) with
# Windows PowerShell's C# 5 compiler and checks the APK-backed rules
# (UIReview/apk-ui-analysis-20261126/102_CARDPARTY.md): four players, eight
# cards each, colour/number/symbol matching, draw-one then keep or play,
# Wild colour choice, "+1" (CpRank.DrawTwo) draws 1 and skips, "+4" draws 4
# and skips, Reverse, Skip, last-card declaration/challenge, reclaimed
# discards, first empty hand wins; plus full CPU games and save validation.
# Deck composition, challenge penalty and CPU heuristics are independent.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\ColorCardsRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class ColorCardsRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static int Find(int suit, int rank, int skip)
        {
            for (int c = 0; c < ColorCardsRefGame.DeckSize; c++)
                if (ColorCardsRefGame.SuitOf(c) == suit && ColorCardsRefGame.RankOf(c) == rank) { if (skip-- == 0) return c; }
            return -1;
        }

        static void Conserved(ColorCardsRefGame g, string where)
        {
            Check(g.TotalCards() == ColorCardsRefGame.DeckSize, "Cards lost or duplicated " + where);
            var seen = new bool[ColorCardsRefGame.DeckSize];
            var piles = new List<List<int>> { g.DrawPile, g.DiscardPile, g.Hands[0], g.Hands[1], g.Hands[2], g.Hands[3] };
            foreach (var pile in piles) foreach (int c in pile) { Check(!seen[c], "Duplicate card " + where); seen[c] = true; }
        }

        // Moves a specific card into a player's hand (test setup only).
        static void Give(ColorCardsRefGame g, int player, int card)
        {
            foreach (var pile in new List<List<int>> { g.DrawPile, g.Hands[0], g.Hands[1], g.Hands[2], g.Hands[3] }) pile.Remove(card);
            if (g.DiscardPile.Contains(card)) { g.DiscardPile.Remove(card); }
            g.Hands[player].Add(card);
        }

        static void SetTop(ColorCardsRefGame g, int card)
        {
            foreach (var pile in new List<List<int>> { g.DrawPile, g.Hands[0], g.Hands[1], g.Hands[2], g.Hands[3] }) pile.Remove(card);
            g.DiscardPile.Remove(card); g.DiscardPile.Add(card);
        }

        static ColorCardsRefGame Fresh(int seed)
        {
            var g = new ColorCardsRefGame(seed, 1);
            // Normalise: user to play, numbered red 5 on top, discard/draw state.
            int top = Find(0, 5, 0); SetTop(g, top);
            while (g.DiscardPile.Count > 1) { int c = g.DiscardPile[0]; g.DiscardPile.RemoveAt(0); g.DrawPile.Insert(0, c); }
            g.Current = 0; g.Direction = 1; g.CurrentWild = -1; g.State = ColorCardsState.DiscardOrDraw; g.Pending = -1; g.Vulnerable = -1;
            return g;
        }

        public static int Run()
        {
            // Deck: 108 cards, 4 x (one 0, two each of 1-9, Skip, +1, Reverse) + 4 Wild + 4 +4.
            int[] perRank = new int[15]; int wilds = 0;
            for (int c = 0; c < ColorCardsRefGame.DeckSize; c++)
            {
                int s = ColorCardsRefGame.SuitOf(c), r = ColorCardsRefGame.RankOf(c);
                perRank[r]++;
                Check((s == 4) == (r == 13 || r == 14), "Only Wild/+4 are wild-suited.");
                if (s == 4) wilds++;
            }
            Check(perRank[0] == 4 && perRank[1] == 8 && perRank[9] == 8 && perRank[10] == 8 && perRank[11] == 8 && perRank[12] == 8, "Coloured rank counts.");
            Check(perRank[13] == 4 && perRank[14] == 4 && wilds == 8, "Wild counts.");
            Check(ColorCardsRefGame.Label(Find(0, 10, 0)) == "RS" && ColorCardsRefGame.Label(Find(3, 11, 0)) == "B+1" && ColorCardsRefGame.Label(Find(4, 14, 0)) == "W+4", "Original rank texts S / +1 / +4.");
            Check(ColorCardsRefGame.CardsForDrawTwo == 1 && ColorCardsRefGame.CardsForDrawFour == 4 && ColorCardsRefGame.InitialCards == 8 && ColorCardsRefGame.Players == 4, "APK tutorial numbers.");

            // Deal: deterministic, 8 cards each, top discard never +4, start state.
            for (int seed = 0; seed < 200; seed++)
            {
                var g = new ColorCardsRefGame(seed, seed % 3);
                var h = new ColorCardsRefGame(seed, seed % 3);
                Check(g.Top == h.Top && g.Dealer == h.Dealer && g.Hands[0][3] == h.Hands[0][3], "Deal is not deterministic.");
                for (int p = 0; p < 4; p++) Check(g.Hands[p].Count == 8, "Eight cards each.");
                Check(g.DiscardPile.Count == 1 && g.DrawPile.Count == 108 - 33, "Draw pile after the deal.");
                Check(ColorCardsRefGame.RankOf(g.Top) != ColorCardsRefGame.DrawFour, "+4 is never the first discard.");
                Check(g.Current == (g.Dealer + 1) % 4, "Player after the dealer starts.");
                Check(g.State == (ColorCardsRefGame.RankOf(g.Top) == ColorCardsRefGame.Wild ? ColorCardsState.SelectWildInitialDiscard : ColorCardsState.DiscardOrDraw), "Initial wild asks for a colour.");
                Conserved(g, "after the deal");
            }

            // Matching by colour, number and symbol; wilds always.
            {
                var g = Fresh(7);
                Check(g.CanDiscard(Find(0, 8, 0)), "Same colour plays.");
                Check(g.CanDiscard(Find(2, 5, 0)), "Same number plays.");
                Check(!g.CanDiscard(Find(2, 6, 0)), "Other colour and number does not play.");
                Check(g.CanDiscard(Find(4, 13, 0)) && g.CanDiscard(Find(4, 14, 0)), "Wilds always play.");
                SetTop(g, Find(1, 10, 0));
                Check(g.CanDiscard(Find(3, 10, 0)), "Same symbol plays.");
                Check(!g.CanDiscard(Find(3, 11, 0)), "Different symbol of another colour does not.");
                int notInHand = Find(1, 3, 0); g.Hands[0].Remove(notInHand); g.DrawPile.Remove(notInHand); g.DrawPile.Add(notInHand);
                Check(!g.Discard(notInHand), "Card must be in the hand.");
            }

            // Number card passes the turn clockwise; Skip; Reverse; +1; Wild; +4.
            {
                var g = Fresh(11); int card = Find(0, 7, 0); Give(g, 0, card);
                Check(g.Discard(card) && g.Current == 1 && g.State == ColorCardsState.DiscardOrDraw, "Number card: next player clockwise.");
                Conserved(g, "after a number");

                g = Fresh(12); card = Find(0, 10, 0); Give(g, 0, card);
                Check(g.Discard(card) && g.Current == 2, "Skip skips the next player.");
                Check(g.Events.Exists(e => e.Kind == ColorCardsEventKind.Skipped && e.Player == 1), "Skipped event.");

                g = Fresh(13); card = Find(0, 12, 0); Give(g, 0, card);
                Check(g.Discard(card) && g.Direction == -1 && g.Current == 3, "Reverse flips the direction.");

                g = Fresh(14); card = Find(0, 11, 0); Give(g, 0, card); int before = g.Hands[1].Count;
                Check(g.Discard(card) && g.Hands[1].Count == before + 1 && g.Current == 2, "+1: next draws one and is skipped.");

                g = Fresh(15); card = Find(4, 13, 0); Give(g, 0, card);
                Check(g.Discard(card) && g.State == ColorCardsState.SelectWild && g.Current == 0, "Wild asks for a colour.");
                Check(!g.Draw() && !g.SelectSuit(4), "No draw / no wild colour while choosing.");
                Check(g.SelectSuit(ColorCardsRefGame.Blue) && g.CurrentSuit == ColorCardsRefGame.Blue && g.Current == 1, "Chosen colour becomes current.");
                Check(g.CanDiscard(Find(3, 2, 0)) && !g.CanDiscard(Find(0, 2, 0)), "Only the chosen colour (or a wild) follows a wild.");

                g = Fresh(16); card = Find(4, 14, 0); Give(g, 0, card); before = g.Hands[1].Count;
                Check(g.Discard(card) && g.SelectSuit(ColorCardsRefGame.Green), "+4 colour.");
                Check(g.Hands[1].Count == before + 4 && g.Current == 2 && g.CurrentSuit == ColorCardsRefGame.Green, "+4: next draws four and is skipped.");
                Conserved(g, "after +4");
            }

            // Draw one: unplayable passes, playable offers Keep / Play.
            {
                var g = Fresh(21); int playable = Find(0, 9, 1);
                g.DrawPile.Remove(playable); g.Hands[1].Remove(playable); g.Hands[2].Remove(playable); g.Hands[3].Remove(playable); g.Hands[0].Remove(playable);
                g.DrawPile.Add(playable);
                Check(g.Draw() && g.State == ColorCardsState.DiscardOrKeep && g.Pending == playable && g.Current == 0, "Playable draw: keep or play.");
                Check(g.IsPlayable(0, playable) && !g.IsPlayable(0, g.Hands[0][0] == playable ? g.Hands[0][1] : g.Hands[0][0]), "Only the drawn card is playable now.");
                Check(g.Keep() && g.Current == 1 && g.Hands[0].Contains(playable), "Keep ends the turn.");

                g = Fresh(22); playable = Find(0, 9, 1);
                foreach (var pile in new List<List<int>> { g.Hands[0], g.Hands[1], g.Hands[2], g.Hands[3] }) pile.Remove(playable);
                g.DrawPile.Remove(playable); g.DrawPile.Add(playable);
                Check(g.Draw() && g.Discard(playable) && g.Top == playable && g.Current == 1, "Play the drawn card.");

                g = Fresh(23); int dead = Find(2, 6, 1);
                foreach (var pile in new List<List<int>> { g.Hands[0], g.Hands[1], g.Hands[2], g.Hands[3] }) pile.Remove(dead);
                g.DrawPile.Remove(dead); g.DrawPile.Add(dead);
                Check(g.Draw() && g.Current == 1 && g.Hands[0].Contains(dead), "Unplayable draw passes the turn.");
                Check(g.Events.Exists(e => e.Kind == ColorCardsEventKind.Drew && !e.CanDiscard), "Drew(canDiscard=false) event.");
            }

            // Reclaim discards when the draw pile is empty.
            {
                var g = Fresh(31);
                while (g.DrawPile.Count > 0) { int c = g.DrawPile[g.DrawPile.Count - 1]; g.DrawPile.RemoveAt(g.DrawPile.Count - 1); g.DiscardPile.Insert(0, c); }
                int top = g.Top;
                Check(g.Draw() && g.Top == top && g.DiscardPile.Count == 1, "Discards reclaimed, top stays.");
                Check(g.Events.Exists(e => e.Kind == ColorCardsEventKind.DiscardsReclaimed), "Reclaim event.");
                Conserved(g, "after reclaim");
            }

            // Last card: declare, challenge, window closes after the next player.
            {
                var g = Fresh(41); g.Hands[0].Clear(); int a = Find(0, 1, 0), b = Find(1, 1, 0); g.DrawPile.Remove(a); g.DrawPile.Remove(b);
                foreach (var pile in new List<List<int>> { g.Hands[1], g.Hands[2], g.Hands[3] }) { pile.Remove(a); pile.Remove(b); }
                g.Hands[0].Add(a); g.Hands[0].Add(b);
                // Put the removed hand cards back in the draw pile to keep the deck whole.
                RefillMissing(g);
                Check(g.Discard(a) && g.Vulnerable == 0, "One card left: vulnerable.");
                Check(!g.ChallengeLastCard(0) && !g.DeclareLastCard(1), "Only others challenge, only the holder declares.");
                Check(g.DeclareLastCard(0) && g.Vulnerable == -1, "Declared.");

                g = Fresh(42); g.Hands[0].Clear(); a = Find(0, 2, 0); b = Find(1, 2, 0);
                foreach (var pile in new List<List<int>> { g.DrawPile, g.Hands[1], g.Hands[2], g.Hands[3] }) { pile.Remove(a); pile.Remove(b); }
                g.Hands[0].Add(a); g.Hands[0].Add(b); RefillMissing(g);
                Check(g.Discard(a) && g.ChallengeLastCard(1) && g.Hands[0].Count == 1 + ColorCardsRefGame.ChallengePenalty && g.Vulnerable == -1, "Challenge: penalty cards.");

                g = Fresh(43); g.Hands[0].Clear(); a = Find(0, 3, 0); b = Find(1, 3, 0);
                foreach (var pile in new List<List<int>> { g.DrawPile, g.Hands[1], g.Hands[2], g.Hands[3] }) { pile.Remove(a); pile.Remove(b); }
                g.Hands[0].Add(a); g.Hands[0].Add(b); RefillMissing(g);
                Check(g.Discard(a) && g.Current == 1, "Played down to one.");
                g.CpuStep();
                Check(g.Vulnerable == -1, "Window closes after the next player acts.");
                Conserved(g, "after last card");
            }

            // Win: last card ends the game.
            {
                var g = Fresh(51); g.Hands[0].Clear(); int a = Find(0, 4, 0);
                foreach (var pile in new List<List<int>> { g.DrawPile, g.Hands[1], g.Hands[2], g.Hands[3] }) pile.Remove(a);
                g.Hands[0].Add(a); RefillMissing(g);
                Check(g.Discard(a) && g.IsOver && g.Winner == 0 && g.State == ColorCardsState.GameOver, "Empty hand wins.");
                Check(!g.Draw() && !g.Discard(g.Hands[1][0]) && !g.CpuStep(), "Nothing after game over.");
                var restored = ColorCardsRefGame.FromSave(g.Save());
                Check(restored.IsOver && restored.Winner == 0, "Finished game restores.");
            }

            // Full games: user auto-move vs CPUs at every tier always finish and conserve cards.
            int userWins = 0;
            for (int tier = 0; tier < 3; tier++)
                for (int seed = 0; seed < 120; seed++)
                {
                    var g = new ColorCardsRefGame(seed * 31 + tier, tier);
                    int steps = 0;
                    while (!g.IsOver && steps < 5000)
                    {
                        bool ok = g.Current == 0 ? g.UserAutoMove() : g.CpuStep();
                        Check(ok, "A legal move must always exist.");
                        if (g.Current != 0 && g.Vulnerable == 0 && g.CpuShouldChallenge(g.Current)) g.ChallengeLastCard(g.Current);
                        steps++;
                        if (steps % 37 == 0)
                        {
                            Conserved(g, "mid-game");
                            var copy = ColorCardsRefGame.FromSave(g.Save());
                            Check(copy.Top == g.Top && copy.Current == g.Current && copy.State == g.State && copy.Hands[2].Count == g.Hands[2].Count, "Save round trip.");
                        }
                    }
                    Check(g.IsOver, "Game must finish (tier " + tier + ", seed " + seed + ").");
                    if (tier == 0 && g.Winner == 0) userWins++;
                }
            Check(userWins >= 30, "EASY CPUs favour the user (wins " + userWins + "/120).");

            // Save validation.
            string[] names = { "version", "tier", "state", "direction", "duplicate card", "missing card", "null pile", "pending", "winner", "null" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new ColorCardsRefGame(77, 1).Save();
                if (k == 0) bad.version = 1;
                if (k == 1) bad.tier = 3;
                if (k == 2) bad.state = 9;
                if (k == 3) bad.direction = 0;
                if (k == 4) bad.hand0[0] = bad.hand1[0];
                if (k == 5) bad.draw = new int[0];
                if (k == 6) bad.hand2 = null;
                if (k == 7) { bad.state = 4; bad.pending = -1; }
                if (k == 8) bad.winner = 2;
                if (k == 9) bad = null;
                bool rejected = false;
                try { ColorCardsRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }

        static void RefillMissing(ColorCardsRefGame g)
        {
            var seen = new bool[ColorCardsRefGame.DeckSize];
            foreach (var pile in new List<List<int>> { g.DrawPile, g.DiscardPile, g.Hands[0], g.Hands[1], g.Hands[2], g.Hands[3] }) foreach (int c in pile) seen[c] = true;
            for (int c = 0; c < ColorCardsRefGame.DeckSize; c++) if (!seen[c]) g.DrawPile.Insert(0, c);
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$count = [PocketArcade.Tests.ColorCardsRefChecks]::Run()
Write-Output ("PASS: {0} color cards model assertions. APK tutorial/metadata rules; deck counts, penalty and CPU heuristics independent." -f $count)
