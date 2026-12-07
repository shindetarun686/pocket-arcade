namespace PocketArcade
{
    // Cross Sums hint advisor (audit 2026-11-25). The original's hint button
    // explains a logical step with one of ten fixed tips (APK localisation:
    // "Hint! Start by removing numbers that are bigger than their row
    // totals!", "...the circled numbers have reached the total already!",
    // "...the remaining numbers add to match the remaining total!", the two
    // odd-number tips and "...cells that are needed..."), each for rows or
    // columns. This class finds the first open number that one of those
    // tips decides, in that order, so the screen can show the matching tip
    // and apply the move. The deductions are reimplemented here; the order
    // and the move being applied are inferred. Works on the existing
    // NumberSumsPuzzle (marks: 0 open, 1 confirmed/circled, 2 erased), so
    // the "sums.v1" save is unchanged. C# 5 only.
    public static class CrossSumsHintAdvisor
    {
        public const int RuleNone = 0, RuleBiggerThanTotal = 1, RuleReachedTotal = 2, RuleRemainingMatch = 3,
            RuleOnlyOddRemove = 4, RuleOnlyOddCircle = 5, RuleNeeded = 6;

        public static bool Find(NumberSumsPuzzle puzzle, out int row, out int column, out bool keep, out int rule, out bool alongRow)
        {
            row = column = -1; keep = false; rule = RuleNone; alongRow = true;
            if (puzzle == null || puzzle.IsSolved()) return false;
            for (int r = RuleBiggerThanTotal; r <= RuleNeeded; r++)
                for (int axis = 0; axis < 2; axis++)
                    for (int line = 0; line < NumberSumsPuzzle.Size; line++)
                    {
                        int cell; bool k;
                        if (!Apply(puzzle, r, axis == 0, line, out cell, out k)) continue;
                        int rr = axis == 0 ? line : cell, cc = axis == 0 ? cell : line;
                        if (puzzle.Solution[rr, cc] != k) continue; // never contradict the stored answer
                        row = rr; column = cc; keep = k; rule = r; alongRow = axis == 0;
                        return true;
                    }
            return false;
        }

        // One tip on one line: the position along the line of the open number
        // it decides, and whether that number is kept (circled).
        private static bool Apply(NumberSumsPuzzle p, int rule, bool isRow, int line, out int position, out bool keep)
        {
            position = -1; keep = false;
            int n = NumberSumsPuzzle.Size, target = isRow ? p.RowTargets[line] : p.ColumnTargets[line];
            int kept = 0, openSum = 0, openCount = 0, odd = 0, oddAt = -1, firstOpen = -1;
            for (int i = 0; i < n; i++)
            {
                int r = isRow ? line : i, c = isRow ? i : line;
                int mark = p.Marks[r, c], value = p.Values[r, c];
                if (mark == 1) kept += value;
                if (mark != 0) continue;
                openSum += value; openCount++;
                if (firstOpen < 0) firstOpen = i;
                if (value % 2 != 0) { odd++; oddAt = i; }
            }
            if (openCount == 0) return false;
            int remaining = target - kept;
            switch (rule)
            {
                case RuleBiggerThanTotal:
                    for (int i = 0; i < n; i++)
                    {
                        int r = isRow ? line : i, c = isRow ? i : line;
                        if (p.Marks[r, c] == 0 && p.Values[r, c] > remaining) { position = i; keep = false; return true; }
                    }
                    return false;
                case RuleReachedTotal:
                    if (remaining != 0) return false;
                    position = firstOpen; keep = false; return true;
                case RuleRemainingMatch:
                    if (openSum != remaining) return false;
                    position = firstOpen; keep = true; return true;
                case RuleOnlyOddRemove:
                    if (odd != 1 || remaining % 2 != 0) return false;
                    position = oddAt; keep = false; return true;
                case RuleOnlyOddCircle:
                    if (odd != 1 || remaining % 2 == 0) return false;
                    position = oddAt; keep = true; return true;
                case RuleNeeded:
                    for (int i = 0; i < n; i++)
                    {
                        int r = isRow ? line : i, c = isRow ? i : line;
                        if (p.Marks[r, c] == 0 && openSum - p.Values[r, c] < remaining) { position = i; keep = true; return true; }
                    }
                    return false;
            }
            return false;
        }

        // The original tip text (APK localisation, English) for a rule.
        public static string Message(int rule, bool alongRow)
        {
            string line = alongRow ? "row" : "column", lines = alongRow ? "rows" : "columns";
            const string hint = "<color=#DF1B00>Hint!</color>\n";
            switch (rule)
            {
                case RuleBiggerThanTotal: return hint + "Start by <color=#DF1B00>removing</color> numbers that are bigger than their " + line + " totals!";
                case RuleReachedTotal: return hint + "Try <color=#DF1B00>removing</color> the remaining numbers in " + lines + " in which the circled numbers have reached the total already!";
                case RuleRemainingMatch: return hint + "You can <color=#DF1B00>circle</color> the cells in " + lines + " in which the remaining numbers add to match the remaining total!";
                case RuleOnlyOddRemove: return hint + "You can <color=#DF1B00>remove</color> cells that are the only odd number in a " + line + " which needs to sum to an even number total!";
                case RuleOnlyOddCircle: return hint + "You can <color=#DF1B00>circle</color> cells that are the only odd number in a " + line + " which needs to sum to an odd number total!";
                case RuleNeeded: return hint + "You can <color=#DF1B00>circle</color> cells that are needed as without them the rest of the numbers in the " + line + " can't reach the total!";
            }
            return null;
        }

        // True when every number of the answer is circled but other numbers
        // are still open (APK tip "To finish the level, erase the remaining
        // numbers!").
        public static bool OnlyErasingLeft(NumberSumsPuzzle puzzle)
        {
            bool open = false;
            for (int r = 0; r < NumberSumsPuzzle.Size; r++)
                for (int c = 0; c < NumberSumsPuzzle.Size; c++)
                {
                    if (puzzle.Solution[r, c] && puzzle.Marks[r, c] != 1) return false;
                    if (puzzle.Marks[r, c] == 0) open = true;
                }
            return open;
        }
    }
}
