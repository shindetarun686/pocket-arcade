using System;
using System.Collections.Generic;

namespace PocketArcade
{
    // Mancala (67_MANCALA) rules for the original-matching reference screen.
    // Evidence: UIReview/apk-ui-analysis-20261126/67_MANCALA.md.
    // [D] APK MancalaController / Hole / MancalaTestData declarations:
    //   14 holes, index 0-5 = RED pits, 6 = RED Mancala, 7-12 = BLUE pits,
    //   13 = BLUE Mancala (Hole.index / isMancala / player); testBoard
    //   4,4,4,4,4,4,0,4,4,4,4,4,4,0 (four stones per pit, 48 balls); opposite
    //   pit = 12 - i (Hole.oppositeHole links); maxDepth 7; difficulty
    //   intervals Easy 0.1-0.4, Medium 0.5-0.75, Hard 0.75-1.0 with
    //   easy/medium/hard AnimationCurves (keys below) and a 20 % random
    //   variation; tests "PlayerSteal15" / "BotSteal15" (own empty pit takes
    //   the opposite 15) and "PlayerWinFinalMove" (emptying a side ends the
    //   game and the other side's stones go to their owner).
    // [D] tutorial texts: sow counterclockwise one per pit including your own
    //   Mancala; last stone in your Mancala = another turn; last stone in an
    //   empty pit wins it and the opposite pit; the game ends when one side's
    //   six pits are empty; remaining stones go to that side's player; most
    //   stones wins.
    // [I] the opponent's Mancala is skipped (standard; the tutorial only names
    //   the current player's Mancala); captures only on the mover's own side;
    //   a capture also happens when the opposite pit is empty (literal
    //   tutorial wording; CaptureNeedsOpposite switches to classic Kalah).
    // [I] how the curves drive the bot: a value is drawn in the tier interval
    //   at game start, varied +-20 % per move, mapped through the tier curve to
    //   the chance of playing the best minimax move (else a random legal pit).
    //   Independent code, not recovered original implementation. C# 5 only.
    [Serializable]
    public sealed class MancalaRefSave
    {
        public int version = 2;
        public int tier;
        public bool vsBot = true;
        public int[] holes;
        public int current;
        public int starter;
        public int moves;
        public int result;
        public float strength;
        // Totals and next opener (kept across games).
        public int nextStarter;
        public bool counted;
        public int youWins, botWins, draws, redWins, blueWins;
    }

    // One move, recorded for the sowing animation.
    public sealed class MancalaRefMove
    {
        public int Pit, Player, Stones;
        public int[] Drops = new int[0];
        public bool ExtraTurn, Captured, GameOver;
        public int CapturePit = -1, OppositePit = -1, CapturedStones;
        // Stones each pit sent to its owner's Mancala in the end sweep.
        public int[] Sweep = new int[14];
        public int Result;
    }

    public sealed class MancalaRefGame
    {
        public const int HoleCount = 14, PitsPerSide = 6, RedStore = 6, BlueStore = 13, StonesPerPit = 4, TotalStones = 48;
        public const int Tiers = 3, MaxDepth = 7;
        public static readonly bool CaptureNeedsOpposite = false;
        public const float StrengthVariation = .2f;
        // APK difficultyInverval{Easy,Medium,Hard}.
        public static readonly float[] IntervalLow = { .1f, .5f, .75f };
        public static readonly float[] IntervalHigh = { .4f, .75f, 1f };
        // APK easyCurve / mediumCurve / hardCurve keys: time, value, inSlope, outSlope.
        public static readonly float[][] CurveKeys =
        {
            new float[] { 0f, .03f, 3.742f, 3.742f, .151f, .215f, -.27f, -.27f, .611f, .346f, .045f, .045f, .997f, .606f, 4.525f, 4.525f },
            new float[] { 0f, .009f, 8.821f, 8.821f, .179f, .634f, -.599f, -.599f, .658f, .876f, 1.362f, 1.362f, 1f, .997f, 2.72f, 2.72f },
            new float[] { 0f, 1f, 0f, 0f, 1f, 1f, 0f, 0f }
        };

        private int[] _holes = new int[HoleCount];
        public int Tier, Current, Starter, Moves, Result;
        public bool VsBot;
        public float Strength;

        public MancalaRefGame(int tier, bool vsBot, int starter, Random random)
        {
            Tier = ClampTier(tier); VsBot = vsBot;
            Starter = starter == 1 ? 1 : 0; Current = Starter;
            for (int i = 0; i < PitsPerSide; i++) { _holes[i] = StonesPerPit; _holes[7 + i] = StonesPerPit; }
            double r = random != null ? random.NextDouble() : .5;
            Strength = (float)(IntervalLow[Tier] + (IntervalHigh[Tier] - IntervalLow[Tier]) * r);
        }

        public static int ClampTier(int tier) { return Math.Max(0, Math.Min(Tiers - 1, tier)); }
        public static int StoreOf(int player) { return player == 0 ? RedStore : BlueStore; }
        public static int OwnerOf(int hole) { return hole <= RedStore ? 0 : 1; }
        public static int Opposite(int pit) { return 12 - pit; }
        public static bool IsStore(int hole) { return hole == RedStore || hole == BlueStore; }
        public static int FirstPit(int player) { return player == 0 ? 0 : 7; }

        public int Count(int hole) { return _holes[hole]; }
        public int Store(int player) { return _holes[StoreOf(player)]; }
        public int[] Snapshot() { return (int[])_holes.Clone(); }
        public bool IsOver { get { return Result != 0; } }

        public int SideStones(int player)
        {
            int sum = 0, first = FirstPit(player);
            for (int i = 0; i < PitsPerSide; i++) sum += _holes[first + i];
            return sum;
        }

        public bool IsLegal(int pit)
        {
            if (Result != 0 || pit < 0 || pit >= HoleCount || IsStore(pit)) return false;
            return OwnerOf(pit) == Current && _holes[pit] > 0;
        }

        public List<int> LegalPits()
        {
            var list = new List<int>();
            int first = FirstPit(Current);
            if (Result == 0) for (int i = 0; i < PitsPerSide; i++) if (_holes[first + i] > 0) list.Add(first + i);
            return list;
        }

        // Test hook: the first legal pit of the side to move (-1 when over).
        public int FirstLegalPit()
        {
            var legal = LegalPits();
            return legal.Count > 0 ? legal[0] : -1;
        }

        public MancalaRefMove Play(int pit)
        {
            if (!IsLegal(pit)) return null;
            var move = new MancalaRefMove();
            move.Pit = pit; move.Player = Current; move.Stones = _holes[pit];
            var drops = new List<int>();
            int next = Apply(_holes, Current, pit, drops, move);
            move.Drops = drops.ToArray();
            Moves++;
            Result = Outcome(_holes);
            move.GameOver = Result != 0; move.Result = Result;
            if (Result == 0) Current = next;
            return move;
        }

        // Sows `pit` for `player` on `holes`; returns the player to move next.
        // drops / record are optional (null in the bot search).
        private static int Apply(int[] holes, int player, int pit, List<int> drops, MancalaRefMove record)
        {
            int stones = holes[pit], at = pit, skip = StoreOf(1 - player), own = StoreOf(player);
            holes[pit] = 0;
            while (stones > 0)
            {
                at = (at + 1) % HoleCount;
                if (at == skip) continue;
                holes[at]++; stones--;
                if (drops != null) drops.Add(at);
            }
            bool extra = at == own;
            if (!extra && !IsStore(at) && OwnerOf(at) == player && holes[at] == 1)
            {
                int opposite = Opposite(at);
                if (!CaptureNeedsOpposite || holes[opposite] > 0)
                {
                    int taken = holes[opposite] + 1;
                    holes[own] += taken; holes[at] = 0; holes[opposite] = 0;
                    if (record != null) { record.Captured = true; record.CapturePit = at; record.OppositePit = opposite; record.CapturedStones = taken; }
                }
            }
            // A side with no stones ends the game; the other side's stones go to their owner.
            int red = 0, blue = 0;
            for (int i = 0; i < PitsPerSide; i++) { red += holes[i]; blue += holes[7 + i]; }
            if (red == 0 || blue == 0)
            {
                for (int i = 0; i < HoleCount; i++)
                {
                    if (IsStore(i) || holes[i] == 0) continue;
                    if (record != null) record.Sweep[i] = holes[i];
                    holes[StoreOf(OwnerOf(i))] += holes[i]; holes[i] = 0;
                }
            }
            if (record != null) record.ExtraTurn = extra && (red > 0 && blue > 0);
            return extra ? player : 1 - player;
        }

        // 0 = playing, 1 = RED has more, 2 = BLUE has more, 3 = draw.
        private static int Outcome(int[] holes)
        {
            int red = 0, blue = 0;
            for (int i = 0; i < PitsPerSide; i++) { red += holes[i]; blue += holes[7 + i]; }
            if (red > 0 && blue > 0) return 0;
            return holes[RedStore] > holes[BlueStore] ? 1 : holes[BlueStore] > holes[RedStore] ? 2 : 3;
        }

        // Unity AnimationCurve (non-weighted Hermite keys) evaluated at t.
        public static float EvaluateCurve(int tier, float t)
        {
            float[] k = CurveKeys[ClampTier(tier)];
            int n = k.Length / 4;
            if (t <= k[0]) return k[1];
            if (t >= k[(n - 1) * 4]) return k[(n - 1) * 4 + 1];
            for (int i = 0; i < n - 1; i++)
            {
                float t0 = k[i * 4], v0 = k[i * 4 + 1], out0 = k[i * 4 + 3];
                float t1 = k[(i + 1) * 4], v1 = k[(i + 1) * 4 + 1], in1 = k[(i + 1) * 4 + 2];
                if (t > t1) continue;
                float dt = t1 - t0, s = (t - t0) / dt, s2 = s * s, s3 = s2 * s;
                return (2 * s3 - 3 * s2 + 1) * v0 + (s3 - 2 * s2 + s) * dt * out0 + (-2 * s3 + 3 * s2) * v1 + (s3 - s2) * dt * in1;
            }
            return k[(n - 1) * 4 + 1];
        }

        // Chance that the bot plays its best move this turn.
        public float BestMoveChance(Random random)
        {
            float variation = random != null ? (float)(random.NextDouble() * 2 - 1) * StrengthVariation : 0;
            float value = Math.Max(0, Math.Min(1, Strength * (1 + variation)));
            return Math.Max(0, Math.Min(1, EvaluateCurve(Tier, value)));
        }

        // Bot pick for the side to move (either seat).
        public int ChooseBotPit(Random random)
        {
            var legal = LegalPits();
            if (legal.Count == 0) return -1;
            if (legal.Count == 1) return legal[0];
            float chance = BestMoveChance(random);
            double roll = random != null ? random.NextDouble() : 0;
            if (roll < chance) return BestPit(MaxDepth);
            return legal[random != null ? random.Next(legal.Count) : 0];
        }

        // Alpha-beta minimax; extra turns keep the same side maximising.
        // Ties prefer the pit nearest the mover's Mancala.
        public int BestPit(int depth)
        {
            var legal = LegalPits();
            if (legal.Count == 0) return -1;
            int me = Current, best = legal[legal.Count - 1], bestValue = int.MinValue;
            int alpha = int.MinValue + 1, beta = int.MaxValue;
            for (int i = legal.Count - 1; i >= 0; i--)
            {
                int pit = legal[i];
                var board = (int[])_holes.Clone();
                int next = Apply(board, me, pit, null, null);
                int value = Search(board, next, me, depth - 1, alpha, beta);
                if (value > bestValue) { bestValue = value; best = pit; }
                if (value > alpha) alpha = value;
            }
            return best;
        }

        private static int Search(int[] holes, int toMove, int me, int depth, int alpha, int beta)
        {
            int outcome = Outcome(holes);
            if (outcome != 0 || depth <= 0) return Evaluate(holes, me, outcome);
            int first = FirstPit(toMove);
            bool maximise = toMove == me, any = false;
            int bestValue = maximise ? int.MinValue + 1 : int.MaxValue;
            for (int i = PitsPerSide - 1; i >= 0; i--)
            {
                int pit = first + i;
                if (holes[pit] == 0) continue;
                any = true;
                var board = (int[])holes.Clone();
                int next = Apply(board, toMove, pit, null, null);
                int value = Search(board, next, me, depth - 1, alpha, beta);
                if (maximise) { if (value > bestValue) bestValue = value; if (value > alpha) alpha = value; }
                else { if (value < bestValue) bestValue = value; if (value < beta) beta = value; }
                if (alpha >= beta) break;
            }
            return any ? bestValue : Evaluate(holes, me, outcome);
        }

        // Independent evaluation (APK coeffs 1/2/5 are declared; their use is unknown).
        private static int Evaluate(int[] holes, int me, int outcome)
        {
            int myStore = holes[StoreOf(me)], theirStore = holes[StoreOf(1 - me)];
            if (outcome != 0)
            {
                int diff = myStore - theirStore;
                return diff > 0 ? 10000 + diff : diff < 0 ? -10000 + diff : 0;
            }
            int mySide = 0, theirSide = 0, myFirst = FirstPit(me), theirFirst = FirstPit(1 - me);
            for (int i = 0; i < PitsPerSide; i++) { mySide += holes[myFirst + i]; theirSide += holes[theirFirst + i]; }
            return 2 * (myStore - theirStore) + (mySide - theirSide);
        }

        public void WriteTo(MancalaRefSave save)
        {
            save.version = 2; save.tier = Tier; save.vsBot = VsBot; save.holes = Snapshot();
            save.current = Current; save.starter = Starter; save.moves = Moves; save.result = Result; save.strength = Strength;
        }

        public static MancalaRefGame FromSave(MancalaRefSave save)
        {
            if (save == null || save.version != 2 || save.holes == null || save.holes.Length != HoleCount) throw new ArgumentException("Invalid Mancala save.");
            if (save.tier < 0 || save.tier >= Tiers || (save.current != 0 && save.current != 1) || (save.starter != 0 && save.starter != 1)) throw new ArgumentException("Invalid Mancala save state.");
            if (save.moves < 0 || save.result < 0 || save.result > 3 || save.strength < 0 || save.strength > 1) throw new ArgumentException("Invalid Mancala save numbers.");
            int sum = 0, red = 0, blue = 0;
            for (int i = 0; i < HoleCount; i++)
            {
                if (save.holes[i] < 0) throw new ArgumentException("Negative Mancala hole.");
                sum += save.holes[i];
                if (!IsStore(i)) { if (OwnerOf(i) == 0) red += save.holes[i]; else blue += save.holes[i]; }
            }
            if (sum != TotalStones) throw new ArgumentException("Mancala save must hold 48 stones.");
            int outcome = (red > 0 && blue > 0) ? 0 : Outcome(save.holes);
            if (outcome != 0 && (red != 0 || blue != 0)) throw new ArgumentException("Unswept finished Mancala save.");
            if (outcome != save.result) throw new ArgumentException("Mancala save result mismatch.");
            var game = new MancalaRefGame(save.tier, save.vsBot, save.starter, null);
            game._holes = (int[])save.holes.Clone();
            game.Current = save.current; game.Moves = save.moves; game.Result = save.result; game.Strength = save.strength;
            return game;
        }
    }
}
