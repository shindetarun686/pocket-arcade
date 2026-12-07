$ErrorActionPreference = 'Stop'
# Compiles the vs-Bot Memory model with Windows PowerShell's C# 5 compiler
# (same as the other model suites) and checks dealing, turn rules, bot picks,
# full games on every tier, friend (pass-and-play) mode and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\MemoryRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class MemoryRefChecks
    {
        public static int Assertions, Games, YouWins, BotWins, Draws, FriendGames;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static int PartnerOf(MemoryDuelBoard board, int index)
        {
            for (int i = 0; i < board.Count; i++) if (i != index && board.Face(i) == board.Face(index)) return i;
            return -1;
        }

        public static int Run()
        {
            Check(MemoryDuelBoard.TierCards[1] == 22, "Medium must deal 22 cards (recording).");
            int[] medium = MemoryDuelBoard.RowsFor(1);
            Check(medium.Length == 6 && medium[0] == 3 && medium[1] == 4 && medium[4] == 4 && medium[5] == 3, "Medium rows must be 3/4/4/4/4/3.");
            // APK MemoryController numCardsEasy=14 (rows 3/4/4/3), numCardsHard=30.
            Check(MemoryDuelBoard.TierCards[0] == 14 && MemoryDuelBoard.TierCards[2] == 30, "Easy / Hard must deal 14 / 30 cards (APK).");
            int[] easy = MemoryDuelBoard.RowsFor(0);
            Check(easy.Length == 4 && easy[0] == 3 && easy[1] == 4 && easy[2] == 4 && easy[3] == 3, "Easy rows must be 3/4/4/3.");
            // Legacy saves (16-card Easy, 26-card Hard) still load with their old layout.
            for (int tier = 0; tier < MemoryDuelBoard.Tiers; tier++)
            {
                int legacyCount = MemoryDuelBoard.LegacyTierCards[tier];
                var oldSave = new MemoryDuelSave();
                oldSave.tier = tier; oldSave.seed = 42;
                oldSave.faces = new int[legacyCount]; oldSave.removed = new bool[legacyCount]; oldSave.owner = new int[legacyCount]; oldSave.known = new bool[legacyCount];
                for (int i = 0; i < legacyCount; i++) oldSave.faces[i] = i / 2;
                var loaded = MemoryDuelBoard.FromSave(oldSave);
                Check(loaded.Count == legacyCount, "Legacy save lost its card count.");
                int legacyRows = 0; foreach (int r in loaded.Rows) legacyRows += r;
                Check(legacyRows == legacyCount, "Legacy save rows do not hold every card.");
                var fresh = new MemoryDuelBoard(7, tier, MemoryDuelBoard.You);
                int freshRows = 0; foreach (int r in fresh.Rows) freshRows += r;
                Check(freshRows == fresh.Count, "Board rows do not hold every card.");
            }

            // Dealing: counts, rows, pairs, determinism.
            for (int tier = 0; tier < MemoryDuelBoard.Tiers; tier++)
            for (int seed = 0; seed < 30; seed++)
            {
                var board = new MemoryDuelBoard(seed * 7919 + tier, tier, MemoryDuelBoard.You);
                Check(board.Count == MemoryDuelBoard.TierCards[tier], "Wrong card count.");
                int rowsTotal = 0; foreach (int r in MemoryDuelBoard.RowsFor(tier)) rowsTotal += r;
                Check(rowsTotal == board.Count, "Rows do not hold every card.");
                var seen = new int[MemoryDuelBoard.FaceKinds];
                for (int i = 0; i < board.Count; i++) { Check(board.Face(i) >= 0 && board.Face(i) < MemoryDuelBoard.FaceKinds, "Face out of range."); seen[board.Face(i)]++; }
                foreach (int n in seen) Check(n == 0 || n == 2, "Every face must appear exactly twice.");
                var again = new MemoryDuelBoard(seed * 7919 + tier, tier, MemoryDuelBoard.You);
                for (int i = 0; i < board.Count; i++) Check(again.Face(i) == board.Face(i), "Dealing is not deterministic.");
                Check(board.Current == MemoryDuelBoard.You && !board.IsOver && board.Winner == 0, "Fresh board state wrong.");
            }
            Check(new MemoryDuelBoard(5, 1, MemoryDuelBoard.Bot).Current == MemoryDuelBoard.Bot, "Bot can start.");

            // Turn rules on a known board.
            var game = new MemoryDuelBoard(123, 1, MemoryDuelBoard.You);
            int a = 0, b = PartnerOf(game, 0), c = -1;
            for (int i = 1; i < game.Count; i++) if (game.Face(i) != game.Face(0)) { c = i; break; }
            Check(game.Reveal(a) == MemoryDuelBoard.RevealFirst && game.First == a, "First card opens.");
            Check(game.Reveal(a) == MemoryDuelBoard.RevealInvalid, "The same card cannot be turned twice.");
            Check(game.Reveal(c) == MemoryDuelBoard.RevealMismatch && game.PendingMismatch, "Different faces are a mismatch.");
            Check(game.Reveal(b) == MemoryDuelBoard.RevealInvalid, "No third card while a mismatch is showing.");
            Check(game.Current == MemoryDuelBoard.You, "Turn changes only after the cards turn back.");
            Check(game.Save().current == MemoryDuelBoard.Bot, "A pending mismatch saves as the next player's turn.");
            game.CloseMismatch();
            Check(game.Current == MemoryDuelBoard.Bot && !game.PendingMismatch && game.First < 0, "Mismatch ends the turn.");
            Check(game.Reveal(a) == MemoryDuelBoard.RevealFirst, "Bot opens a card.");
            Check(game.Reveal(b) == MemoryDuelBoard.RevealMatch, "Matching faces are a pair.");
            Check(game.BotPairs == 1 && game.YouPairs == 0 && game.IsRemoved(a) && game.IsRemoved(b), "Pair scores and leaves the table.");
            Check(game.Owner(a) == MemoryDuelBoard.Bot && game.LastA == a && game.LastB == b, "Pair owner and last pair recorded.");
            Check(game.Current == MemoryDuelBoard.Bot, "A pair keeps the turn (tutorial page 2).");
            Check(game.Reveal(a) == MemoryDuelBoard.RevealInvalid, "Removed cards cannot be turned.");
            Check(game.Turns == 2, "Turns count completed pairs of flips.");

            // A perfect-memory bot takes a remembered pair and a remembered partner.
            var sharp = new MemoryDuelBoard(77, 4, MemoryDuelBoard.You);
            int p = 0, q = PartnerOf(sharp, 0), other = -1;
            for (int i = 1; i < sharp.Count; i++) if (sharp.Face(i) != sharp.Face(0)) { other = i; break; }
            sharp.Reveal(p); sharp.Reveal(other); sharp.CloseMismatch();
            sharp.Reveal(q);
            Check(sharp.Remembers(p) && sharp.Remembers(q), "Ultra Hard bot remembers every card it saw.");
            int partner = sharp.BotPick();
            Check(partner == p, "Bot turns the remembered partner of its first card.");
            sharp.Reveal(partner);
            Check(sharp.BotPairs == 1, "Bot scored the remembered pair.");

            // Bot picks are always legal; complete games end with every card gone.
            for (int tier = 0; tier < MemoryDuelBoard.Tiers; tier++)
            for (int seed = 0; seed < 40; seed++)
            {
                var duel = new MemoryDuelBoard(seed * 104729 + tier, tier, seed % 2 == 0 ? MemoryDuelBoard.You : MemoryDuelBoard.Bot);
                var you = new Random(seed);
                int guard = 0;
                while (!duel.IsOver && guard++ < 4000)
                {
                    int pick;
                    if (duel.Current == MemoryDuelBoard.Bot) pick = duel.BotPick();
                    else { do pick = you.Next(duel.Count); while (!duel.CanReveal(pick)); }
                    Check(duel.CanReveal(pick), "Pick must be a legal card.");
                    int result = duel.Reveal(pick);
                    Check(result != MemoryDuelBoard.RevealInvalid, "Legal pick rejected.");
                    if (result == MemoryDuelBoard.RevealMismatch) duel.CloseMismatch();
                    if (guard % 7 == 0 && !duel.PendingMismatch)
                    {
                        var restored = MemoryDuelBoard.FromSave(duel.Save());
                        Check(restored.YouPairs == duel.YouPairs && restored.BotPairs == duel.BotPairs && restored.RemovedCount() == duel.RemovedCount(), "Save round-trip lost state.");
                        if (duel.First < 0) Check(restored.Current == duel.Current, "Save round-trip lost the turn.");
                    }
                }
                Check(duel.IsOver, "Game did not finish.");
                Check(duel.YouPairs + duel.BotPairs == duel.PairCount, "Pairs do not add up.");
                Check(duel.Winner == (duel.YouPairs > duel.BotPairs ? 1 : duel.BotPairs > duel.YouPairs ? 2 : 3), "Winner wrong.");
                Check(duel.BotPick() == -1 && duel.Reveal(0) == MemoryDuelBoard.RevealInvalid, "No moves after the end.");
                Games++;
                if (duel.Winner == 1) YouWins++; else if (duel.Winner == 2) BotWins++; else Draws++;
            }

            // Friend mode (pass-and-play): RED = seat 1, BLUE = seat 2, no bot.
            Check(!new MemoryDuelBoard(5, 1, MemoryDuelBoard.You).Friend, "The three-argument board is a vs-bot game.");
            Check(MemoryDuelBoard.Red == MemoryDuelBoard.You && MemoryDuelBoard.Blue == MemoryDuelBoard.Bot, "RED/BLUE reuse the two seats.");
            var pals = new MemoryDuelBoard(123, 1, MemoryDuelBoard.Red, true);
            Check(pals.Friend && pals.Current == MemoryDuelBoard.Red && pals.BotPick() == -1, "Friend game starts with RED and has no bot.");
            int fa = 0, fb = PartnerOf(pals, 0), fc = -1;
            for (int i = 1; i < pals.Count; i++) if (pals.Face(i) != pals.Face(0)) { fc = i; break; }
            Check(pals.Reveal(fa) == MemoryDuelBoard.RevealFirst && pals.BotPick() == -1, "No bot pick mid-turn in friend mode.");
            Check(pals.Reveal(fc) == MemoryDuelBoard.RevealMismatch, "Friend mismatch.");
            var pendingSave = pals.Save();
            Check(pendingSave.friend && pendingSave.current == MemoryDuelBoard.Blue, "A pending friend mismatch saves as BLUE's turn.");
            pals.CloseMismatch();
            Check(pals.Current == MemoryDuelBoard.Blue, "A mismatch passes the phone to BLUE.");
            Check(pals.Reveal(fa) == MemoryDuelBoard.RevealFirst && pals.Reveal(fb) == MemoryDuelBoard.RevealMatch, "BLUE takes the pair.");
            Check(pals.BotPairs == 1 && pals.YouPairs == 0 && pals.Owner(fa) == MemoryDuelBoard.Blue, "BLUE's pair scores on the right side.");
            Check(pals.Current == MemoryDuelBoard.Blue, "A pair keeps BLUE's turn.");
            for (int i = 0; i < pals.Count; i++) Check(!pals.Remembers(i), "Friend mode keeps no bot memory.");
            int fd = -1, fe = -1;
            for (int i = 0; i < pals.Count && fe < 0; i++)
                for (int j = i + 1; j < pals.Count; j++)
                    if (!pals.IsRemoved(i) && !pals.IsRemoved(j) && pals.Face(i) != pals.Face(j)) { fd = i; fe = j; break; }
            pals.Reveal(fd); pals.Reveal(fe); pals.CloseMismatch();
            Check(pals.Current == MemoryDuelBoard.Red, "The next mismatch passes the phone back to RED.");
            var palsSave = pals.Save();
            var palsBack = MemoryDuelBoard.FromSave(palsSave);
            Check(palsBack.Friend && palsBack.Current == MemoryDuelBoard.Red && palsBack.BotPairs == 1 && palsBack.YouPairs == 0 && palsBack.Turns == pals.Turns, "Friend save round-trip.");
            Check(palsBack.BotPick() == -1, "A restored friend game still has no bot.");
            // Older memory.v2 saves have no friend field: they load as vs-bot games.
            var legacy = new MemoryDuelBoard(321, 2, MemoryDuelBoard.You).Save();
            Check(!legacy.friend && !MemoryDuelBoard.FromSave(legacy).Friend, "Saves without the friend flag are vs-bot games.");
            Check(MemoryDuelBoard.FromSave(legacy).BotPick() >= 0, "A restored bot game still has its bot.");

            // Full friend games: both seats played by random taps; turns alternate only on a mismatch.
            for (int tier = 0; tier < MemoryDuelBoard.Tiers; tier++)
            for (int seed = 0; seed < 25; seed++)
            {
                var duo = new MemoryDuelBoard(seed * 15485863 + tier, tier, seed % 2 == 0 ? MemoryDuelBoard.Red : MemoryDuelBoard.Blue, true);
                var hands = new Random(seed + 1000);
                int guard = 0, redPairs = 0, bluePairs = 0;
                while (!duo.IsOver && guard++ < 4000)
                {
                    Check(duo.BotPick() == -1, "Friend mode never asks the bot.");
                    int mover = duo.Current, pick;
                    do pick = hands.Next(duo.Count); while (!duo.CanReveal(pick));
                    int result = duo.Reveal(pick);
                    Check(result != MemoryDuelBoard.RevealInvalid, "Legal friend pick rejected.");
                    if (result == MemoryDuelBoard.RevealMatch)
                    {
                        if (mover == MemoryDuelBoard.Red) redPairs++; else bluePairs++;
                        Check(duo.Current == mover, "A pair keeps the friend's turn.");
                    }
                    if (result == MemoryDuelBoard.RevealMismatch)
                    {
                        duo.CloseMismatch();
                        Check(duo.Current == 3 - mover, "A mismatch alternates RED and BLUE.");
                    }
                    if (guard % 5 == 0 && duo.First < 0)
                    {
                        var back = MemoryDuelBoard.FromSave(duo.Save());
                        Check(back.Friend && back.Current == duo.Current && back.YouPairs == duo.YouPairs && back.BotPairs == duo.BotPairs, "Friend save round-trip lost state.");
                    }
                }
                Check(duo.IsOver && duo.YouPairs == redPairs && duo.BotPairs == bluePairs && redPairs + bluePairs == duo.PairCount, "Friend scores add up.");
                Check(duo.Winner == (redPairs > bluePairs ? MemoryDuelBoard.Red : bluePairs > redPairs ? MemoryDuelBoard.Blue : 3), "Friend winner wrong.");
                FriendGames++;
            }

            // Invalid saves are rejected.
            string[] names = { "null", "version", "tier", "count", "face", "unpaired", "owner", "half-pair", "score", "turn" };
            for (int k = 0; k < names.Length; k++)
            {
                var start = new MemoryDuelBoard(99, 1, MemoryDuelBoard.You);
                int x = 0, y = PartnerOf(start, 0);
                start.Reveal(x); start.Reveal(y);
                var bad = start.Save();
                Check(MemoryDuelBoard.FromSave(start.Save()).YouPairs == 1, "Good save loads.");
                if (k == 0) bad = null;
                if (k == 1) bad.version = 1;
                if (k == 2) bad.tier = 7;
                if (k == 3) bad.faces = new int[4];
                if (k == 4) bad.faces[3] = MemoryDuelBoard.FaceKinds;
                if (k == 5) { int z = x == 1 || y == 1 ? 2 : 1; bad.faces[z] = bad.faces[x]; }
                if (k == 6) bad.owner[x] = 0;
                if (k == 7) { bad.removed[y] = false; bad.owner[y] = 0; }
                if (k == 8) bad.youPairs = 3;
                if (k == 9) bad.current = 0;
                bool rejected = false;
                try { MemoryDuelBoard.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.MemoryRefChecks]::Run()
Write-Output ("Random player vs bot: {0} games, you {1}, bot {2}, draws {3}; friend games {4}." -f [PocketArcade.Tests.MemoryRefChecks]::Games, [PocketArcade.Tests.MemoryRefChecks]::YouWins, [PocketArcade.Tests.MemoryRefChecks]::BotWins, [PocketArcade.Tests.MemoryRefChecks]::Draws, [PocketArcade.Tests.MemoryRefChecks]::FriendGames)
Write-Output ("PASS: {0} memory-duel model assertions in {1:N2} seconds. Independent rules only, not original-app parity." -f $count, $watch.Elapsed.TotalSeconds)
