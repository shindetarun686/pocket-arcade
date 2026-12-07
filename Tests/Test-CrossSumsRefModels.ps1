$ErrorActionPreference = 'Stop'
# Compiles the existing Cross Sums model (GameModels.cs, "sums.v1" marks) and
# the audit hint advisor (CrossSumsRefModels.cs) with Windows PowerShell's
# C# 5 compiler and checks that every hint tip is a sound deduction that
# agrees with the stored answer, and that hints alone finish puzzles.
$projectRoot = Split-Path $PSScriptRoot -Parent
$models = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\GameModels.cs')
$advisor = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\CrossSumsRefModels.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class CrossSumsRefChecks
    {
        public static int Assertions, Solved, Steps, Fallbacks;
        public static int[] RuleUse = new int[7];
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }

        public static int Run()
        {
            for (int tier = 0; tier < 5; tier++)
            for (int seed = 1; seed <= 60; seed++)
            {
                var p = new NumberSumsPuzzle(seed * 7919 + tier * 101, tier);
                int guard = 0;
                while (!p.IsSolved() && guard++ < 60)
                {
                    int r, c, rule; bool keep, alongRow;
                    if (CrossSumsHintAdvisor.Find(p, out r, out c, out keep, out rule, out alongRow))
                    {
                        Check(p.Marks[r, c] == 0, "Hint chose a decided number.");
                        Check(p.Solution[r, c] == keep, "Hint contradicts the answer.");
                        Check(rule >= CrossSumsHintAdvisor.RuleBiggerThanTotal && rule <= CrossSumsHintAdvisor.RuleNeeded, "Unknown rule.");
                        string text = CrossSumsHintAdvisor.Message(rule, alongRow);
                        Check(text != null && text.StartsWith("<color=#DF1B00>Hint!</color>\n") && text.Contains(alongRow ? "row" : "column"), "Tip text wrong.");
                        RuleUse[rule]++;
                        Check(p.Choose(r, c, keep) == NumberSumsPuzzle.ChoiceResult.Correct, "Hint move rejected.");
                        Steps++;
                    }
                    else
                    {
                        Fallbacks++;
                        Check(p.RevealHint(), "Fallback reveal failed.");
                    }
                }
                Check(p.IsSolved(), "Hints did not finish the puzzle.");
                Solved++;
                int a, b, k; bool x, y;
                Check(!CrossSumsHintAdvisor.Find(p, out a, out b, out x, out k, out y), "Solved puzzle still offers a hint.");
            }
            // The "erase the remaining numbers" tip: every answer circled, others open.
            var q = new NumberSumsPuzzle(4242, 3);
            Check(!CrossSumsHintAdvisor.OnlyErasingLeft(q), "Fresh puzzle reported as only-erasing.");
            var marks = new int[25];
            bool anyLeftover = false;
            for (int i = 0; i < 25; i++) { marks[i] = q.Solution[i / 5, i % 5] ? 1 : 0; if (!q.Solution[i / 5, i % 5]) anyLeftover = true; }
            q.RestoreMarks(marks);
            Check(CrossSumsHintAdvisor.OnlyErasingLeft(q) == anyLeftover, "Only-erasing state not detected.");
            Check(CrossSumsHintAdvisor.Message(CrossSumsHintAdvisor.RuleNeeded, false).Contains("column can't reach the total"), "Column tip text.");
            Check(CrossSumsHintAdvisor.Message(CrossSumsHintAdvisor.RuleNone, true) == null, "No text for no rule.");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($models + "`n" + $advisor + "`n" + $checks) -ReferencedAssemblies 'System.Core'
$watch = [Diagnostics.Stopwatch]::StartNew()
$count = [PocketArcade.Tests.CrossSumsRefChecks]::Run()
$use = [PocketArcade.Tests.CrossSumsRefChecks]::RuleUse
Write-Output ("Hint steps: {0}, fallback reveals: {1}; tips used (bigger/reached/match/odd-remove/odd-circle/needed): {2}/{3}/{4}/{5}/{6}/{7}." -f [PocketArcade.Tests.CrossSumsRefChecks]::Steps, [PocketArcade.Tests.CrossSumsRefChecks]::Fallbacks, $use[1], $use[2], $use[3], $use[4], $use[5], $use[6])
Write-Output ("PASS: {0} Cross Sums hint-advisor assertions on {1} puzzles in {2:N2} seconds. Independent rules only, not original-app parity." -f $count, [PocketArcade.Tests.CrossSumsRefChecks]::Solved, $watch.Elapsed.TotalSeconds)
