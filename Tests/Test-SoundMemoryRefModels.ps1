$ErrorActionPreference = 'Stop'
# Compiles the recorded-rules Sound Memory model with Windows PowerShell's C# 5
# compiler and checks the cumulative sequence, scoring, pads per tier, the
# APK Hard double steps (probOfSecondTile 0.4), the playback speed rule, a
# wrong press, the offline Save Me and saves.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\SoundMemoryRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class SoundMemoryRefChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        // Presses one whole step; returns the result of its last press.
        static SoundMemoryRefInput PressStep(SoundMemoryRefGame game, int index, bool secondFirst)
        {
            int a = game.PadAt(index), b = game.SecondPadAt(index);
            if (b < 0) return game.Press(a);
            var first = game.Press(secondFirst ? b : a);
            Check(first == SoundMemoryRefInput.Accepted, "Half a double step must be accepted.");
            Check(game.Press(secondFirst ? b : a) == SoundMemoryRefInput.Rejected, "Pressing the same pad twice in a double step is ignored.");
            return game.Press(secondFirst ? a : b);
        }

        public static int Run()
        {
            Check(SoundMemoryRefGame.TierPads[0] == 3 && SoundMemoryRefGame.TierPads[1] == 4 && SoundMemoryRefGame.TierPads[2] == 4, "Easy has 3 pads, Medium/Hard 4 (APK prefab).");
            int doubles = 0, steps = 0;
            for (int tier = 0; tier < SoundMemoryRefGame.Tiers; tier++)
            for (int seed = 0; seed < 30; seed++)
            {
                var game = new SoundMemoryRefGame(seed * 31 + tier, tier);
                Check(game.Length == 1 && game.Score == 0 && !game.IsOver && game.SecondPadAt(0) < 0, "Round 1 plays one pad with score 0 (recording).");
                int[] before = game.Pattern;
                for (int round = 0; round < 12; round++)
                {
                    for (int i = 0; i < game.Length; i++)
                    {
                        Check(game.PadAt(i) >= 0 && game.PadAt(i) < game.Pads, "Pad out of range for the tier.");
                        int second = game.SecondPadAt(i);
                        Check(second < 0 || (second < game.Pads && second != game.PadAt(i)), "Second pad must be another pad.");
                        Check(second < 0 || SoundMemoryRefGame.TierSecondPadChance[tier] > 0, "Only Hard (and up) has double steps.");
                        if (i < before.Length) Check(game.PadAt(i) == before[i], "The sequence must be cumulative.");
                        if (tier == 2 && i > 0) { steps++; if (second >= 0) doubles++; }
                    }
                    before = game.Pattern;
                    for (int i = 0; i < before.Length; i++)
                    {
                        var result = PressStep(game, i, (seed + i) % 2 == 0);
                        Check(result == (i == before.Length - 1 ? SoundMemoryRefInput.RoundComplete : SoundMemoryRefInput.Accepted), "Press result wrong.");
                    }
                    Check(game.Score == round + 1 && game.Length == round + 2 && game.InputIndex == 0, "Each completed round scores one and adds one step.");
                }
                var copy = new SoundMemoryRefGame(seed * 31 + tier, tier);
                Check(copy.PadAt(0) == game.PadAt(0), "Generation is deterministic.");
            }
            double share = (double)doubles / steps;
            Check(share > .3 && share < .5, "Hard double-step share should be near 0.4, got " + share);
            // Medium keeps the single-pad sequence of earlier saves.
            var reference = new Random(99);
            var m2 = SoundMemoryRefGame.FromSave(new SoundMemoryRefSave { tier = 2, seed = 99, score = 15 });
            for (int i = 0; i < m2.Length; i++) Check(m2.PadAt(i) == reference.Next(4), "First pads must follow the pre-existing seed stream.");

            // Playback speed (APK): 0.85 for the first four rounds, +0.025 per round after, limit 1.15.
            var speed = new SoundMemoryRefGame(5, 1);
            Check(Math.Abs(speed.PlaybackSpeed - .85f) < 1e-4, "Start speed 0.85.");
            for (int round = 0; round < 30; round++)
            {
                int score = speed.Score;
                float expected = Math.Min(1.15f, .85f + .025f * Math.Max(0, score - 3));
                Check(Math.Abs(speed.PlaybackSpeed - expected) < 1e-4, "Speed wrong at score " + score);
                if (score < 4) Check(Math.Abs(speed.PlaybackSpeed - .85f) < 1e-4, "No speed-up in the first four rounds (recording).");
                int steps30 = speed.Length; for (int i = 0; i < steps30; i++) PressStep(speed, i, false);
            }
            Check(Math.Abs(speed.PlaybackSpeed - 1.15f) < 1e-4, "Speed limit 1.15.");

            // Wrong press ends the game; further presses rejected; Save Me replays the round.
            var g = new SoundMemoryRefGame(7, 1);
            g.Press(g.PadAt(0));
            int wrong = (g.PadAt(0) + 1) % g.Pads;
            Check(g.Press(wrong) == SoundMemoryRefInput.Wrong && g.IsOver && g.Score == 1, "Wrong pad must end the game with the score kept.");
            Check(g.Press(g.PadAt(0)) == SoundMemoryRefInput.Rejected, "No input after game over.");
            Check(SoundMemoryRefGame.FromSave(g.Save()).IsOver, "Game over persists.");
            Check(g.Revive() && !g.IsOver && g.InputIndex == 0 && g.Score == 1 && g.ExtraLivesUsed == 1, "Save Me must replay the round with the score kept.");
            Check(!g.Revive(), "Save Me only after a mistake.");
            Check(g.Press(g.PadAt(0)) == SoundMemoryRefInput.Accepted && g.Press(g.PadAt(1)) == SoundMemoryRefInput.RoundComplete && g.Score == 2, "Play continues after Save Me.");
            Check(new SoundMemoryRefGame(1, 0).Press(3) == SoundMemoryRefInput.Rejected, "Easy has no fourth pad.");

            // A wrong pad inside a double step also ends the game.
            for (int seed = 0; seed < 200; seed++)
            {
                var h = new SoundMemoryRefGame(seed, 2);
                for (int round = 0; round < 6 && !h.IsOver; round++)
                {
                    int len = h.Length;
                    for (int i = 0; i < len; i++)
                    {
                        if (h.SecondPadAt(i) >= 0 && round == 5)
                        {
                            int other = 0; while (other == h.PadAt(i) || other == h.SecondPadAt(i)) other++;
                            Check(h.Press(h.PadAt(i)) == SoundMemoryRefInput.Accepted && h.Press(other) == SoundMemoryRefInput.Wrong && h.IsOver, "Wrong half of a double step loses.");
                            break;
                        }
                        PressStep(h, i, false);
                    }
                }
            }

            // Restart round, saves.
            var r = new SoundMemoryRefGame(11, 2);
            PressStep(r, 0, false); r.Press(r.PadAt(0)); r.RestartRound();
            Check(r.InputIndex == 0, "Restart round returns to the first step.");
            var copyR = SoundMemoryRefGame.FromSave(r.Save());
            Check(copyR.Score == r.Score && copyR.Length == r.Length && copyR.Tier == 2, "Save round trip score.");
            for (int i = 0; i < r.Length; i++) Check(copyR.PadAt(i) == r.PadAt(i) && copyR.SecondPadAt(i) == r.SecondPadAt(i), "Save round trip sequence.");
            string[] names = { "version", "tier", "score", "null" };
            for (int k = 0; k < names.Length; k++)
            {
                var bad = new SoundMemoryRefGame(3, 1).Save();
                if (k == 0) bad.version = 1;
                if (k == 1) bad.tier = -1;
                if (k == 2) bad.score = -2;
                if (k == 3) bad = null;
                bool rejected = false;
                try { SoundMemoryRefGame.FromSave(bad); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Invalid save accepted: " + names[k]);
            }
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
$count = [PocketArcade.Tests.SoundMemoryRefChecks]::Run()
Write-Output ("PASS: {0} sound-memory model assertions. APK pads/double steps/speed + recording; Save Me independent." -f $count)
