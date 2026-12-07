$ErrorActionPreference = 'Stop'
# Compiles the HEARTS / Spades reference models (TrickRefModels.cs) with
# Windows PowerShell's C# 5 compiler and checks dealing, passing, follow-suit
# and breaking rules, APK scoring numbers (hearts 1, queen 13, moon 26,
# target 100; spades 10 per bid trick, +1 bag, -10 per bid, 6 bags = -50,
# nil +-50, 250 / 500 to win), bot legality over full games on every tier
# and save validation.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\TrickRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    using System.Collections.Generic;
    public static class TrickRefChecks
    {
        public static int Assertions, HeartsGames, HeartsWins, HeartsRounds, Moons, SpadesGames, SpadesWins, SpadesRounds, NilBids;
        public static int[] HeartsWinsByTier = new int[3], SpadesWinsByTier = new int[3];
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        static void CheckDeal(TrickRefTable t)
        {
            var seen = new bool[52];
            for (int s = 0; s < 4; s++)
            {
                Check(t.Hands[s].Count == 13, "Each hand must hold 13 cards.");
                foreach (int c in t.Hands[s]) { Check(c >= 0 && c < 52 && !seen[c], "Duplicate or invalid card."); seen[c] = true; }
            }
        }

        static void CardChecks()
        {
            Check(TrickRefCard.Power(0) == 12 && TrickRefCard.Power(1) == 0 && TrickRefCard.Power(12) == 11, "Ace high, 2 low.");
            for (int suit = 0; suit < 4; suit++) for (int p = 0; p < 13; p++)
            {
                int c = TrickRefCard.FromPower(suit, p);
                Check(TrickRefCard.Suit(c) == suit && TrickRefCard.Power(c) == p, "FromPower round trip.");
            }
            Check(TrickRefCard.Label(TrickRefCard.QueenOfSpades) == "QS" && TrickRefCard.Label(TrickRefCard.TwoOfClubs) == "2C", "Labels.");
            int[] trick = { TrickRefCard.FromPower(1, 5), TrickRefCard.FromPower(1, 9), TrickRefCard.FromPower(3, 0), TrickRefCard.FromPower(0, 12) };
            Check(TrickRefCard.Winner(trick, 0, -1) == 1, "No trump: highest of the led suit wins.");
            Check(TrickRefCard.Winner(trick, 0, 3) == 2, "Any spade beats other suits when spades are trump.");
            Check(TrickRefCard.Winner(trick, 3, -1) == 3, "Off-suit cards cannot win.");
            Check(TrickRefCard.BotNames.Length == 50 && TrickRefCard.BotNames[0] == "Rachel", "APK name pool.");
            Check(TrickRefCard.Tiers == 3 && TrickRefCard.SkillLow[0] == .1f && TrickRefCard.SkillHigh[2] == 1f, "APK difficulty intervals.");
        }

        static void HeartsRules()
        {
            Check(HeartsRefGame.TargetScore == 100, "APK target score 100.");
            Check(HeartsRefGame.PassDirectionFor(1) == 0 && HeartsRefGame.PassDirectionFor(2) == 1 && HeartsRefGame.PassDirectionFor(3) == 2 && HeartsRefGame.PassDirectionFor(4) == 3 && HeartsRefGame.PassDirectionFor(5) == 0, "Pass cycle left/right/across/none.");
            Check(HeartsRefGame.PassTarget(0, 0) == 1 && HeartsRefGame.PassTarget(0, 1) == 3 && HeartsRefGame.PassTarget(0, 2) == 2, "Pass targets.");
            Check(HeartsRefGame.PassDescription(0) == "Select 3 cards to pass left" && HeartsRefGame.PassDescription(3) == "No passing this round!", "APK pass texts.");
            var points = new int[4];
            Check(HeartsRefGame.ScoreRound(new[] { 3, 5, 0, 5 }, new[] { false, false, true, false }, points) == -1, "No moon.");
            Check(points[0] == 3 && points[2] == 13 && points[1] + points[3] == 10, "1 per heart, 13 for the queen.");
            Check(HeartsRefGame.ScoreRound(new[] { 0, 13, 0, 0 }, new[] { false, true, false, false }, points) == 1, "Moon shooter detected.");
            Check(points[1] == 0 && points[0] == 26 && points[2] == 26 && points[3] == 26, "Moon: 0 for the shooter, 26 for everyone else.");

            for (int seed = 0; seed < 40; seed++)
            {
                var g = new HeartsRefGame(seed * 13 + 1, seed % 3);
                CheckDeal(g);
                Check(g.Phase == HeartsRefGame.PhasePass, "Round 1 passes left.");
                Check(!g.SubmitPass(new List<int> { g.Hands[0][0], g.Hands[0][0], g.Hands[0][1] }), "Duplicate pass rejected.");
                Check(!g.SubmitPass(new List<int> { g.Hands[0][0], g.Hands[1][0], g.Hands[0][1] }), "Foreign card pass rejected.");
                var mine = new List<int> { g.Hands[0][0], g.Hands[0][5], g.Hands[0][12] };
                var leftBefore = new List<int>(g.Hands[1]);
                Check(g.SubmitPass(mine), "Valid pass accepted.");
                CheckDeal(g);
                foreach (int c in mine) Check(g.Hands[1].Contains(c) && !g.Hands[0].Contains(c), "Passed cards go to the left player.");
                Check(g.Received.Length == 3, "Three cards received.");
                foreach (int c in g.Received) Check(g.Hands[0].Contains(c), "Received cards are in your hand.");
                Check(g.Phase == HeartsRefGame.PhasePlay && g.Hands[g.Leader].Contains(TrickRefCard.TwoOfClubs), "2 of clubs leads.");
                var legal = g.LegalCards(g.Leader);
                Check(legal.Count == 1 && legal[0] == TrickRefCard.TwoOfClubs, "First lead must be the 2 of clubs.");
                // First trick: no points unless forced; follow suit.
                while (g.TrickNumber == 0)
                {
                    int seat = g.Turn;
                    foreach (int c in g.Hands[seat])
                    {
                        bool ok = g.IsLegal(seat, c);
                        bool hasClubs = TrickRefCard.Count(g.Hands[seat], 0) > 0;
                        if (g.CardsOnTable > 0 && hasClubs) Check(ok == (TrickRefCard.Suit(c) == 0), "Must follow the led suit.");
                        if (g.CardsOnTable > 0 && !hasClubs && (TrickRefCard.Suit(c) == 2 || c == TrickRefCard.QueenOfSpades))
                        {
                            bool clean = false; foreach (int o in g.Hands[seat]) if (TrickRefCard.Suit(o) != 2 && o != TrickRefCard.QueenOfSpades) clean = true;
                            Check(ok == !clean, "No points on the first trick unless forced.");
                        }
                    }
                    int card = g.Turn == 0 ? g.AutoUserCard() : g.ChooseCard(g.Turn);
                    Check(g.Play(g.Turn, card), "Chosen card must be legal.");
                }
                Check(!g.Play((g.Turn + 1) % 4, g.Hands[(g.Turn + 1) % 4][0]), "Out-of-turn play rejected.");
                if (!g.HeartsBroken)
                {
                    int leader = g.Turn; bool other = false;
                    foreach (int c in g.Hands[leader]) if (TrickRefCard.Suit(c) != 2) other = true;
                    foreach (int c in g.Hands[leader]) if (TrickRefCard.Suit(c) == 2) Check(g.IsLegal(leader, c) == !other, "Hearts cannot be led before they are broken.");
                }
            }
        }

        static void SaveRoundTrip(HeartsRefGame g)
        {
            var copy = HeartsRefGame.FromSave(g.Save());
            Check(copy.Phase == g.Phase && copy.Turn == g.Turn && copy.TrickNumber == g.TrickNumber && copy.Round == g.Round, "Hearts save header.");
            for (int s = 0; s < 4; s++)
            {
                Check(copy.Hands[s].Count == g.Hands[s].Count && copy.Scores[s] == g.Scores[s] && copy.Trick[s] == g.Trick[s], "Hearts save state.");
                for (int i = 0; i < g.Hands[s].Count; i++) Check(copy.Hands[s][i] == g.Hands[s][i], "Hearts save hand order.");
            }
        }

        static void HeartsGamesRun()
        {
            for (int tier = 0; tier < 3; tier++)
            for (int seed = 0; seed < 40; seed++)
            {
                var g = new HeartsRefGame(seed * 7919 + tier * 31 + 5, tier);
                Check(g.Difficulty == tier, "Tier kept.");
                for (int s = 1; s < 4; s++) Check(g.Skill[s] >= TrickRefCard.SkillLow[tier] && g.Skill[s] <= TrickRefCard.SkillHigh[tier], "Bot skill inside the APK interval.");
                Check(g.NameOf(1) != g.NameOf(2) && g.NameOf(2) != g.NameOf(3) && g.NameOf(1) != g.NameOf(3), "Distinct bot names.");
                int guard = 0;
                while (g.Phase != HeartsRefGame.PhaseGameOver && guard++ < 5000)
                {
                    if (g.Phase == HeartsRefGame.PhasePass) { Check(g.SubmitPass(g.ChoosePass(0)), "Auto pass accepted."); continue; }
                    if (g.Phase == HeartsRefGame.PhaseRoundEnd)
                    {
                        int sum = 0; for (int s = 0; s < 4; s++) sum += g.RoundPoints[s];
                        Check(sum == 26 || (sum == 78 && g.MoonShooter >= 0), "Round points total 26 (or 78 on a moon shot).");
                        if (g.MoonShooter >= 0) Moons++;
                        for (int s = 0; s < 4; s++) Check(g.Scores[s] == g.PreviousTotals[s] + g.RoundPoints[s], "Totals add up.");
                        HeartsRounds++;
                        SaveRoundTrip(g);
                        Check(g.StartNextRound(), "Next round starts.");
                        CheckDeal(g);
                        continue;
                    }
                    if (guard % 17 == 0) SaveRoundTrip(g);
                    if (g.Turn == 0) Check(g.PlayUserAuto(), "Auto user move legal.");
                    else
                    {
                        int seat = g.Turn, before = g.Hands[seat].Count;
                        int card = g.BotStep();
                        Check(card >= 0 && g.Hands[seat].Count == before - 1, "Bot plays a legal card.");
                    }
                }
                Check(g.Phase == HeartsRefGame.PhaseGameOver, "Hearts game finishes.");
                bool reached = false; for (int s = 0; s < 4; s++) if (g.Scores[s] >= 100) reached = true;
                Check(reached, "Game ends when a player reaches 100.");
                Check(g.GamesPlayed == 1, "Game counted once.");
                SaveRoundTrip(g);
                HeartsGames++; if (g.UserWon) { HeartsWins++; HeartsWinsByTier[tier]++; }
            }
        }

        static void HeartsBadSaves()
        {
            var g = new HeartsRefGame(99, 1);
            g.SubmitPass(g.ChoosePass(0));
            for (int i = 0; i < 6; i++) { if (g.Turn == 0) g.PlayUserAuto(); else g.BotStep(); }
            string[] names = { "null", "version", "tier", "dup card", "hand size", "trick count", "name", "queen twice", "short array" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = g.Save();
                if (k == 0) bad = null;
                if (k == 1) bad.version = 1;
                if (k == 2) bad.difficulty = 3;
                if (k == 3) bad.cards[1] = bad.cards[0];
                if (k == 4) { bad.counts[0]--; bad.counts[1]++; }
                if (k == 5) bad.tricksTaken[0] += 1;
                if (k == 6) bad.names[2] = 99;
                if (k == 7) { bad.queenTaken[0] = true; bad.queenTaken[1] = true; }
                if (k == 8) bad.scores = new int[3];
                bool rejected = false;
                try { HeartsRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid Hearts save accepted: " + names[k]);
            }
        }

        static void SpadesRules()
        {
            Check(SpadesRefGame.TargetOptions[0] == 250 && SpadesRefGame.TargetOptions[1] == 500, "APK points-to-win options.");
            Check(SpadesRefGame.ClampTarget(300) == 250 && SpadesRefGame.ClampTarget(500) == 500, "Target clamps to the two options.");
            int bags;
            int[] r = SpadesRefGame.ScoreTeam(4, 5, 3, 2, 0, out bags);
            Check(r[0] == 7 && r[3] == 70 && r[2] == 0 && r[6] == 70 && bags == 0, "Exact bid: 10 per bid trick.");
            r = SpadesRefGame.ScoreTeam(4, 6, 3, 3, 2, out bags);
            Check(r[3] == 70 && r[2] == 2 && r[6] == 72 && bags == 4, "Overtricks: +1 each and become bags.");
            r = SpadesRefGame.ScoreTeam(4, 2, 3, 2, 0, out bags);
            Check(r[3] == -70 && r[6] == -70, "Set: lose 10 per bid.");
            r = SpadesRefGame.ScoreTeam(4, 5, 3, 4, 4, out bags);
            Check(r[2] == 2 && r[5] == -50 && bags == 0 && r[6] == 70 + 2 - 50, "6 bags cost 50.");
            r = SpadesRefGame.ScoreTeam(0, 0, 5, 6, 0, out bags);
            Check(r[4] == 50 && r[3] == 50 && r[2] == 1 && r[6] == 101, "Successful nil +50.");
            r = SpadesRefGame.ScoreTeam(0, 2, 5, 5, 0, out bags);
            Check(r[4] == -50 && r[3] == 50 && r[2] == 2 && r[6] == 2, "Failed nil -50 (its tricks become bags).");
            r = SpadesRefGame.ScoreTeam(0, 0, 0, 1, 0, out bags);
            Check(r[0] == 0 && r[3] == 0 && r[4] == 0 && r[2] == 1, "Double nil scored per player.");

            for (int seed = 0; seed < 40; seed++)
            {
                var g = new SpadesRefGame(seed * 101 + 3, seed % 3, seed % 2 == 0 ? 250 : 500);
                CheckDeal(g);
                Check(g.Phase == SpadesRefGame.PhaseBid && g.Turn == (g.Dealer + 1) % 4, "Bidding starts left of the dealer.");
                Check(!g.PlaceBid((g.Turn + 1) % 4, 3), "Out-of-turn bid rejected.");
                Check(!g.PlaceBid(g.Turn, 14) && !g.PlaceBid(g.Turn, -1), "Bid range nil..13.");
                Check(g.SuggestBid(0) >= 0 && g.SuggestBid(0) <= 13, "Hint bid in range.");
                int hints = g.HintsLeft; Check(hints == 3 && g.UseHint() && g.HintsLeft == 2, "Hint uses one of three.");
                while (g.Phase == SpadesRefGame.PhaseBid) { if (g.Turn == 0) g.PlaceBid(0, g.SuggestBid(0)); else g.BotBidStep(); }
                for (int s = 0; s < 4; s++) Check(g.Bids[s] >= 0 && g.Bids[s] <= 13, "Every seat bid.");
                Check(g.Turn == (g.Dealer + 1) % 4, "Player left of the dealer leads.");
                int leader = g.Turn; bool side = false;
                foreach (int c in g.Hands[leader]) if (TrickRefCard.Suit(c) != 3) side = true;
                foreach (int c in g.Hands[leader]) if (TrickRefCard.Suit(c) == 3) Check(g.IsLegal(leader, c) == !side, "Spades cannot be led before they are broken.");
            }
        }

        static void SaveRoundTrip(SpadesRefGame g)
        {
            var copy = SpadesRefGame.FromSave(g.Save());
            Check(copy.Phase == g.Phase && copy.Turn == g.Turn && copy.TrickNumber == g.TrickNumber && copy.Target == g.Target && copy.Dealer == g.Dealer, "Spades save header.");
            for (int t = 0; t < 2; t++) Check(copy.TeamScore[t] == g.TeamScore[t] && copy.TeamBags[t] == g.TeamBags[t], "Spades save scores.");
            for (int s = 0; s < 4; s++) { Check(copy.Bids[s] == g.Bids[s] && copy.Hands[s].Count == g.Hands[s].Count, "Spades save hands."); }
        }

        static void SpadesGamesRun()
        {
            for (int tier = 0; tier < 3; tier++)
            for (int seed = 0; seed < 30; seed++)
            {
                var g = new SpadesRefGame(seed * 6007 + tier * 17 + 9, tier, seed % 3 == 0 ? 500 : 250);
                int guard = 0;
                while (g.Phase != SpadesRefGame.PhaseGameOver && guard++ < 20000)
                {
                    if (g.Phase == SpadesRefGame.PhaseBid)
                    {
                        if (g.Turn == 0) Check(g.PlaceBid(0, g.SuggestBid(0)), "User bid accepted.");
                        else { int b = g.BotBidStep(); Check(b >= 0 && b <= 13, "Bot bid in range."); if (b == 0) NilBids++; }
                        continue;
                    }
                    if (g.Phase == SpadesRefGame.PhaseRoundEnd)
                    {
                        Check(g.RoundTricks[0] + g.RoundTricks[1] == 13, "13 tricks per round.");
                        for (int t = 0; t < 2; t++)
                        {
                            Check(g.RoundPoints[t] == g.RoundBidPoints[t] + g.RoundBags[t] + g.RoundNilPoints[t] + g.RoundBagPoints[t], "Round points add up.");
                            Check(g.TeamBags[t] >= 0 && g.TeamBags[t] < 6, "Bags stay below 6.");
                        }
                        SpadesRounds++;
                        SaveRoundTrip(g);
                        int dealer = g.Dealer;
                        Check(g.StartNextRound(), "Next round starts.");
                        Check(g.Dealer == (dealer + 1) % 4, "Deal rotates.");
                        CheckDeal(g);
                        continue;
                    }
                    if (guard % 19 == 0) SaveRoundTrip(g);
                    if (g.Turn == 0) Check(g.PlayUserAuto(), "Auto user move legal.");
                    else Check(g.BotStep() >= 0, "Bot plays a legal card.");
                }
                Check(g.Phase == SpadesRefGame.PhaseGameOver, "Spades game finishes.");
                Check((g.TeamScore[0] >= g.Target || g.TeamScore[1] >= g.Target) && g.TeamScore[0] != g.TeamScore[1], "Game ends at the target with a leader.");
                SaveRoundTrip(g);
                SpadesGames++; if (g.UserWon) { SpadesWins++; SpadesWinsByTier[tier]++; }
            }
        }

        static void SpadesBadSaves()
        {
            var g = new SpadesRefGame(77, 2, 250);
            while (g.Phase == SpadesRefGame.PhaseBid) { if (g.Turn == 0) g.PlaceBid(0, 3); else g.BotBidStep(); }
            for (int i = 0; i < 6; i++) { if (g.Turn == 0) g.PlayUserAuto(); else g.BotStep(); }
            string[] names = { "null", "version", "tier", "dup card", "bags", "bid", "missing bid", "trick count", "hints" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = g.Save();
                if (k == 0) bad = null;
                if (k == 1) bad.version = 1;
                if (k == 2) bad.difficulty = 4;
                if (k == 3) bad.cards[2] = bad.cards[0];
                if (k == 4) bad.teamBags[1] = 6;
                if (k == 5) bad.bids[1] = 14;
                if (k == 6) bad.bids[2] = -1;
                if (k == 7) bad.tricksTaken[3] += 2;
                if (k == 8) bad.hintsLeft = 9;
                bool rejected = false;
                try { SpadesRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid Spades save accepted: " + names[k]);
            }
        }

        public static int Run()
        {
            CardChecks();
            HeartsRules();
            HeartsGamesRun();
            HeartsBadSaves();
            SpadesRules();
            SpadesGamesRun();
            SpadesBadSaves();
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.TrickRefChecks]::Run()
$t = [PocketArcade.Tests.TrickRefChecks]
Write-Output ("HEARTS: {0} games / {1} rounds, auto-player won {2} (by tier {3}), moon shots {4}." -f $t::HeartsGames, $t::HeartsRounds, $t::HeartsWins, ($t::HeartsWinsByTier -join '/'), $t::Moons)
Write-Output ("Spades: {0} games / {1} rounds, auto-player team won {2} (by tier {3}), bot nil bids {4}." -f $t::SpadesGames, $t::SpadesRounds, $t::SpadesWins, ($t::SpadesWinsByTier -join '/'), $t::NilBids)
Write-Output ("PASS: {0} trick-game model assertions in {1:N2} seconds. APK rule numbers; bots and some rule details independently designed." -f $count, $watch.Elapsed.TotalSeconds)
