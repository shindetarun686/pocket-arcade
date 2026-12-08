using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Dominoes (107_DOMINO): "all fives" against a bot over several rounds to
    // a target score. Gameplay follows the original APK as a guide only (rules,
    // three bot tiers, layout, timings; see DominoRefModels.cs,
    // UIReview/apk-ui-analysis-20261127/107_DOMINO.md and the 2026-11-30 match
    // sheet UIReview/apk-ui-analysis-20261130/107_DOMINO-match.md). The tiles,
    // table, popups and effects are our own procedural art and wording; no
    // original sprites, fonts or strings.
    // Layout [D] (prefab 107_DOMINO, ortho camera 11.5 / target width 11.5,
    // decoded world units -> px with K = min(720 / 10.63, H / 23)):
    //   dark plum background #3B343D with a soft warm glow in the centre;
    //   the bot's hand on a blue band at the top (#00C2F0, dark lip #244257),
    //   yours on a red band at the bottom (#FF5F57, lip #59201E), hands centred
    //   7.85 units from the middle, pieces 1.24 x 2.48 units, 1.5 apart;
    //   own score bar with the GOAL box in the middle (hideScoreFromTop);
    //   the board fits a box of (width - 350) x 1080 reference px;
    //   gold square placeholders (#FFBF2F, 60 %) showing the board total;
    //   the draw pile is a brown board that slides in only while someone draws.
    // Flow [D]: deal intro, drag a domino onto a placeholder (drop within 1.5
    //   units) or tap it then a spot; blocked players draw (you 0.5 s apart,
    //   bot without delay); the bot holds its piece 0.5 s before it flies on
    //   the decoded ease curve, +0.25 s extra move; points text rises 1.9 units
    //   in 0.55 s (red / blue, no plate), 6 gold twinkles, uniform shake
    //   0.5 x 0.3 units for 0.15 s; at round end the bot's hand is shown and
    //   the pieces left are counted 0.15 s apart, then 0.5 s, then the round
    //   card (slate card, peach rows with medals, Restart + Next).
    // [I]: flight 0.4 s, bot think 0.35 s, slide / pop timings, wording.
    // UI/UX Pro Max checks applied: touch targets >= 64 px with 8+ px gaps,
    //   drag has a tap alternative (dragging-alternative), placeholders show
    //   the resulting total before committing, scores carry names as well as
    //   colours (color-not-only), signs for passes instead of silent skips,
    //   one moving element at a time, MotionInstant = reduced motion.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color DominoBg = Grape.C(0x241838);          // [D] camera background #3B343D
        private static readonly Color DominoGlow = Grape.C(0x9A63F0, 56);     // [D] background glow tint #FFEC8821
        private static readonly Color DominoTileFace = Grape.C(0xFFF6E2); // [D] tile #FEEECF
        private static readonly Color DominoTileHi = Grape.C(0xFFF9EC);   // [D] inner #FFEFCF
        private static readonly Color DominoTileLow = Grape.C(0xE2CFA6);  // [D] inner shadow #F1DEBB
        private static readonly Color DominoPip = Grape.C(0x2F1D52);         // [D] divider #23232C
        private static readonly Color DominoRed = new Color32(255, 94, 87, 255);        // [D] FlyingPoints red
        private static readonly Color DominoBlue = new Color32(0, 194, 240, 255);       // [D] FlyingPoints blue
        private static readonly Color DominoGold = new Color32(255, 191, 47, 255);      // [D] GoalEffect / placeholder #FFBF2F
        private static readonly Color DominoBandRed = Grape.C(0xA3315F);    // [D] CaseBar_Red
        private static readonly Color DominoLipRed = Grape.C(0xE0608E);      // [D] #59201E
        private static readonly Color DominoBandBlue = Grape.C(0x2478B8);   // [D] CaseBar_Blue
        private static readonly Color DominoLipBlue = Grape.C(0x12426E);     // [D] #244257
        private static readonly Color DominoSlate = new Color32(65, 88, 113, 255);      // [D] round card #415871
        private static readonly Color DominoSlateLine = new Color32(82, 105, 132, 255); // [D] #526984
        private static readonly Color DominoPeach = new Color32(253, 230, 214, 255);    // [D] row #FDE6D6
        private static readonly Color DominoInk = new Color32(66, 73, 82, 255);
        private static readonly Color DominoBack = DominoTileFace;

        private DominoRefMatch _dominoRef;
        private DominoView _dominoView;

        private sealed class DominoView
        {
            public int Session;
            public RectTransform Page, World, Board, Hand, BotHand, Yard, Fx, Slots;
            public Text[] Scores;
            public Text YardCount, Goal;
            public int Selected = -1;          // tile id lifted in the hand
            public bool Busy, Reveal, Dragging, DragJust, YardOpen;
            public float K;                    // page px per original world unit
            public float BotY, HandY;          // hand centre lines
            public float AreaTop, AreaBottom;
            public float Unit;                 // px per board unit (a tile is 2 x 1)
            public Vector2 Origin;             // page position of board (0, 0)
            public RectTransform TurnPill, YardPanel;
            public readonly Dictionary<int, Vector2> SlotCenters = new Dictionary<int, Vector2>();
        }

        private static string DominoKey(int tier) { return "domino.v1." + tier; }
        private static int DominoSeed() { return SaveStore.UsesIsolatedTestStorage ? 2468 : Environment.TickCount; }

        private DominoRefMatch DominoLoad(int tier)
        {
            DominoRefMatch m = null;
            if (_dominoRef != null && _dominoRef.Tier == tier) m = _dominoRef;
            else
            {
                try { var save = SaveStore.Load<DominoRefSave>(DominoKey(tier)); if (save != null) m = DominoRefMatch.FromSave(save); }
                catch (ArgumentException) { m = null; }
            }
            if (m == null) m = DominoRefMatch.New(tier, DominoSeed());
            if (m.Over) m = m.Rematch();
            _dominoRef = m;
            DominoStore();
            return m;
        }

        private void DominoStore()
        {
            if (_dominoRef == null) return;
            SaveStore.Write(DominoKey(_dominoRef.Tier), _dominoRef.ToSave());
        }

        // ---- tile drawing ----

        // Standard pip positions on a 3 x 3 grid (index 0..8, row-major).
        private static readonly int[][] DominoPipCells =
        {
            new int[0], new[] { 4 }, new[] { 2, 6 }, new[] { 2, 4, 6 }, new[] { 0, 2, 6, 8 }, new[] { 0, 2, 4, 6, 8 }, new[] { 0, 2, 3, 5, 6, 8 }
        };

        // A domino centred at (cx, cy) on the page; unit = short side in px.
        // first = pip value on the top (vertical) or left (horizontal) half.
        // [D] proportions: thin dark outline (~5 % of the width), cream face with
        // a lighter inner bevel up-left, divider 80 % x 5.5 %, pips 21 % of the
        // width. Face-down pieces are plain cream (the original hides the pips).
        private RectTransform DominoTile(Transform parent, string name, int first, int second, bool vertical, float unit, float cx, float cy, bool faceUp, Color back)
        {
            float w = vertical ? unit : unit * 2, h = vertical ? unit * 2 : unit;
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0, 1); root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = new Vector2(cx, -cy); root.sizeDelta = new Vector2(w, h);
            float r = unit * .14f, edge = Mathf.Max(1.5f, unit * .05f);
            Func<float, float, float, float, Color, float, RectTransform> box = (x, y, bw, bh, tint, radius) =>
            {
                var b = Panel(root, tint); b.GetComponent<Image>().raycastTarget = false;
                b.anchorMin = b.anchorMax = new Vector2(.5f, .5f); b.pivot = new Vector2(.5f, .5f);
                b.anchoredPosition = new Vector2(x, y); b.sizeDelta = new Vector2(bw, bh);
                if (radius > 0) ReviewPlate(b, tint, radius);
                return b;
            };
            box(unit * .07f, -unit * .08f, w, h, new Color(0, 0, 0, .16f), r);            // [D] shadow #0000001B offset (0.09, -0.1)
            box(0, 0, w, h, new Color32(20, 18, 22, 255), r);                              // outline
            box(0, 0, w - edge * 2, h - edge * 2, DominoTileLow, r * .85f);
            var ivory = box(-unit * .025f, unit * .025f, w - edge * 2 - unit * .05f, h - edge * 2 - unit * .05f, DominoTileHi, r * .8f);
            if (faceUp) GrapeGloss(ivory, r * .8f);
            GrapeDrop(root.GetChild(1).GetComponent<Image>(), Mathf.Max(2, unit * .08f));
            if (!faceUp)
            {
                // Violet back with a gold diamond (decoration only).
                GrapeGloss(box(0, 0, w - edge * 2, h - edge * 2, Grape.C(0x7C4AC8), r * .85f), r * .85f);
                box(0, 0, unit * .34f, unit * .34f, Grape.Reward, 0).localRotation = Quaternion.Euler(0, 0, 45);
                return root;
            }
            if (vertical) box(0, 0, unit * .8f, Mathf.Max(2, unit * .055f), DominoPip, unit * .03f);
            else box(0, 0, Mathf.Max(2, unit * .055f), unit * .8f, DominoPip, unit * .03f);
            for (int half = 0; half < 2; half++)
            {
                int value = half == 0 ? first : second;
                float hx = vertical ? 0 : (half == 0 ? -unit / 2 : unit / 2);
                float hy = vertical ? (half == 0 ? unit / 2 : -unit / 2) : 0;
                float step = unit * .26f, dot = unit * .21f;
                foreach (int cell in DominoPipCells[Mathf.Clamp(value, 0, 6)])
                {
                    int col = cell % 3 - 1, row = cell / 3 - 1;
                    // Rotate the grid for horizontal halves so 2/3/6 run along the tile.
                    float px = vertical ? col * step : row * step, py = vertical ? -row * step : -col * step;
                    var pip = box(hx + px, hy + py, dot, dot, DominoPip, 0);
                    pip.GetComponent<Image>().sprite = ReviewDisc();
                }
            }
            return root;
        }

        // ---- layout ----

        private void DominoLayout(DominoView v)
        {
            float H = ReviewHeight;
            v.K = Mathf.Min(720f / 10.63f, H / 23f);
            float tileH = 2.48f * v.K;
            // [D] hands 7.85 units from the middle; ours keeps the bot's hand
            // clear of our taller header (Back / Restart circles end at y 208).
            v.BotY = Mathf.Max(H / 2 - 7.85f * v.K, 212 + tileH / 2);
            v.HandY = Mathf.Min(H / 2 + 7.85f * v.K, H - tileH / 2 - 10);
            v.AreaTop = v.BotY + tileH / 2 + 14;
            v.AreaBottom = v.HandY - tileH / 2 - 34;      // room for the lifted piece
        }

        // ---- screen ----

        private void ShowReferenceDomino()
        {
            int session = ++_screenSession;
            const string id = "107_DOMINO";
            const string prefix = "Domino";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, DominoRefMatch.Tiers - 1);
            var m = DominoLoad(tier);
            float H = ReviewHeight;

            var page = ReviewPage(DominoBg, "Reference.Domino");
            _versusBlendTokens.Clear();
            var v = new DominoView { Session = session, Page = page };
            _dominoView = v;
            DominoLayout(v);

            // World layer (shaken as one, like the original camera shaker).
            v.World = VersusLayer(page, "Domino.World");
            var glow = PoolNode(v.World, "Domino.Glow", PoolSoftSprite(), DominoGlow, 360, H / 2, 13.1f * v.K * 1.15f, 13.1f * v.K * 1.15f);
            glow.GetComponent<Image>().raycastTarget = false;
            // Player bands [D]: band edge 0.15 units inside the hand line, a
            // 0.18-unit dark lip on the board side and a faint shadow below it.
            float edgeTop = v.BotY + .15f * v.K, edgeBottom = v.HandY - .15f * v.K, lip = .18f * v.K;
            PoolBox(v.World, "Domino.BandShadow.Top", new Color(0, 0, 0, .09f), 360, edgeTop + lip + .11f * v.K, 760, .22f * v.K, 0);
            PoolBox(v.World, "Domino.BandLip.Top", DominoLipBlue, 360, (edgeTop + lip) / 2, 760, edgeTop + lip, 0);
            PoolBox(v.World, "Domino.Band.Top", DominoBandBlue, 360, edgeTop / 2, 760, edgeTop, 0);
            PoolBox(v.World, "Domino.BandShadow.Bottom", new Color(0, 0, 0, .09f), 360, edgeBottom - lip - .11f * v.K, 760, .22f * v.K, 0);
            PoolBox(v.World, "Domino.BandLip.Bottom", DominoLipRed, 360, (edgeBottom - lip + H) / 2, 760, H - edgeBottom + lip, 0);
            PoolBox(v.World, "Domino.Band.Bottom", DominoBandRed, 360, (edgeBottom + H) / 2, 760, H - edgeBottom, 0);
            v.Board = VersusLayer(v.World, "Domino.Board");
            v.Slots = VersusLayer(v.World, "Domino.Slots");
            v.BotHand = VersusLayer(v.World, "Domino.BotHand");
            v.Yard = VersusLayer(v.World, "Domino.Yard");
            v.Hand = VersusLayer(v.World, "Domino.Hand");
            v.Fx = VersusLayer(v.World, "Domino.Fx");

            // Header: Back, Restart, score bar with the goal in the middle.
            _back = () => BackToLobby(id);
            ReviewCircle(page, prefix + ".Back", "chevron0", null, 19, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
            ReviewCircle(page, prefix + ".Restart", "restart", null, 605, 112, 96, Color.white, ReviewPink, () => DominoAskRestart(v));
            v.Scores = DominoScoreBar(v, SortDifficultyNames[m.Tier], m.Scores[0], m.Scores[1], m.Target);

            DominoDraw(v);
            DominoLog(v, "open");
            if (m.RoundOver) { DominoRoundCard(v); return; }
            bool fresh = m.Board.Count == 1 && m.Hands[0].Count + m.Hands[1].Count == DominoRefMatch.HandSize * 2 - 1;
            if (MotionInstant) DominoStartTurn(v);
            else if (fresh) DominoDealIntro(v, () => DominoStartTurn(v));
            else VersusAfter(session, .35f, () => DominoStartTurn(v));
        }

        private void DominoAskRestart(DominoView v)
        {
            if (v.Busy && !_dominoRef.RoundOver || _dominoRef.Over) return;
            VersusConfirm("Domino", "Restart game?", "All rounds and points will be lost.", () =>
            {
                var old = _dominoRef;
                var fresh = DominoRefMatch.New(old.Tier, DominoSeed());
                fresh.Wins = new[] { old.Wins[0], old.Wins[1] };
                _dominoRef = fresh; DominoStore(); ShowReferenceDomino();
                AnalyticsRestart("107_DOMINO");
            });
        }

        // [D] GameScoresWithGoal: two score plates with the goal box between
        // them and the difficulty tab on top (our own drawing and wording).
        private Text[] DominoScoreBar(DominoView v, string tier, int you, int bot, int target)
        {
            var page = v.Page;
            Color fill = Grape.C(0x43306A, 235);
            var tab = PoolBox(page, "Domino.ModeTab", fill, 360, 106, 190, 30, 12);
            var tabText = ReviewText(tab, Loc.T((tier ?? "").ToUpperInvariant()), 0, 0, 190, 30, 17, new Color32(206, 191, 196, 255));
            tabText.alignment = TextAnchor.MiddleCenter; tabText.raycastTarget = false;
            var scores = new Text[2];
            for (int p = 0; p < 2; p++)
            {
                float cx = p == 0 ? 254 : 466;
                Color ink = Color.white;
                var plate = PoolBox(page, "Domino.ScorePlate." + p, p == 0 ? Grape.DangerMid : Grape.C(0x1F6FA8), cx, 150, 160, 60, 18);
                var name = ReviewText(plate, Loc.T(p == 0 ? "YOU" : "BOT"), p == 0 ? 10 : 84, 0, 66, 60, 20, ink);
                name.alignment = TextAnchor.MiddleCenter; name.raycastTarget = false;
                scores[p] = ReviewText(plate, (p == 0 ? you : bot).ToString(), p == 0 ? 66 : 4, 0, 90, 60, 38, Color.white);
                scores[p].alignment = TextAnchor.MiddleCenter; scores[p].raycastTarget = false; scores[p].name = "Domino.Score." + p;
                ShellHeavy(name); ShellHeavy(scores[p]);
            }
            var goalBox = PoolBox(page, "Domino.GoalBox", Grape.Reward, 360, 156, 96, 72, 18);
            var goalTitle = ReviewText(goalBox, Loc.T("GOAL"), 0, 6, 96, 22, 17, Grape.C(0x4A2C00));
            goalTitle.alignment = TextAnchor.MiddleCenter; goalTitle.raycastTarget = false;
            v.Goal = ReviewText(goalBox, target.ToString(), 0, 26, 96, 40, 32, Grape.C(0x2F1D52));
            v.Goal.alignment = TextAnchor.MiddleCenter; v.Goal.raycastTarget = false; v.Goal.name = "Domino.Goal";
            ShellHeavy(tabText); ShellHeavy(goalTitle); ShellHeavy(v.Goal);
            return scores;
        }

        private void DominoLog(DominoView v, string what)
        {
            var m = _dominoRef;
            string last = m.LastMove.Tile >= 0 ? DominoRefTiles.A(m.LastMove.Tile) + "-" + DominoRefTiles.B(m.LastMove.Tile) + "@" + m.LastMove.Branch : "-";
            Debug.Log("ReferenceDomino " + what + " tier=" + SortDifficultyNames[m.Tier] + " round=" + m.Round + " you=" + m.Scores[0] + " bot=" + m.Scores[1]
                + " target=" + m.Target + " turn=" + (m.Over ? "over" : m.RoundOver ? "roundover" : m.Current == 0 ? "you" : "bot")
                + " hand=" + m.Hands[0].Count + " botHand=" + m.Hands[1].Count + " boneyard=" + m.Boneyard.Count + " board=" + m.Board.Count
                + " ends=" + m.Board.Points() + " last=" + last + " lastPoints=" + m.LastPoints + " winner=" + m.Winner + " wins=" + m.Wins[0] + "-" + m.Wins[1]);
        }

        // ---- drawing ----

        private void DominoDraw(DominoView v)
        {
            var m = _dominoRef;
            if (v.Scores != null)
            {
                if (v.Scores.Length > 0 && v.Scores[0] != null) v.Scores[0].text = m.Scores[0].ToString();
                if (v.Scores.Length > 1 && v.Scores[1] != null) v.Scores[1].text = m.Scores[1].ToString();
            }
            if (v.Goal != null) v.Goal.text = m.Target.ToString();
            DominoDrawBoard(v);
            DominoDrawHands(v);
            DominoDrawSlots(v);
        }

        private void DominoFit(DominoView v, List<DominoRefPlaced> layout)
        {
            float minX = -1, maxX = 1, minY = -1, maxY = 1;
            foreach (var p in layout)
            {
                float hw = p.Vertical ? .5f : 1f, hh = p.Vertical ? 1f : .5f;
                minX = Mathf.Min(minX, p.X - hw - 1); maxX = Mathf.Max(maxX, p.X + hw + 1);
                minY = Mathf.Min(minY, p.Y - hh - 1); maxY = Mathf.Max(maxY, p.Y + hh + 1);
            }
            // [D] BoardSizeReference: (width - 350) x 1080 of the 1170-wide
            // reference canvas; pieces never larger than the hand pieces.
            float areaW = 720 - 350 * 720f / 1170f, areaH = Mathf.Min(1080 * 720f / 1170f, v.AreaBottom - v.AreaTop);
            float unit = Mathf.Min(1.24f * v.K, Mathf.Min(areaW / (maxX - minX), areaH / (maxY - minY)));
            v.Unit = unit;
            float midX = (minX + maxX) / 2, midY = (minY + maxY) / 2;
            v.Origin = new Vector2(360 - midX * unit, (v.AreaTop + v.AreaBottom) / 2 + midY * unit);
        }

        private Vector2 DominoToPage(DominoView v, float x, float y) { return new Vector2(v.Origin.x + x * v.Unit, v.Origin.y - y * v.Unit); }

        private void DominoDrawBoard(DominoView v)
        {
            for (int i = v.Board.childCount - 1; i >= 0; i--) Destroy(v.Board.GetChild(i).gameObject);
            var m = _dominoRef;
            var layout = m.Board.Layout();
            // Fit including the possible spots so they stay on screen.
            var fit = new List<DominoRefPlaced>(layout);
            if (v.Selected >= 0)
                for (int b = 0; b < 4; b++) if (m.Board.CanPlay(v.Selected, b)) fit.Add(m.Board.Preview(v.Selected, b));
            DominoFit(v, fit);
            for (int i = 0; i < layout.Count; i++)
            {
                var p = layout[i];
                var at = DominoToPage(v, p.X, p.Y);
                int first, second;
                DominoOrient(p, out first, out second);
                var tile = DominoTile(v.Board, "Domino.Board." + i, first, second, p.Vertical, v.Unit, at.x, at.y, true, DominoBack);
                if (m.LastMove.Tile == p.Tile && m.LastPlayer >= 0)
                {
                    var mark = PoolBox(tile, "Domino.Last", new Color(1, 1, 1, 0), 0, 0, 0, 0, 0);
                    mark.anchorMin = Vector2.zero; mark.anchorMax = Vector2.one; mark.offsetMin = new Vector2(-4, -4); mark.offsetMax = new Vector2(4, 4);
                    mark.SetAsFirstSibling();
                    ReviewPlate(mark, m.LastPlayer == 0 ? DominoRed : DominoBlue, v.Unit * .2f);
                }
            }
        }

        // Pip values for the top/left and bottom/right halves of a laid tile.
        private static void DominoOrient(DominoRefPlaced p, out int first, out int second)
        {
            first = p.NearFirst ? p.Near : p.Far;
            second = p.NearFirst ? p.Far : p.Near;
        }

        // Hand geometry [D]: piece 1.24 x 2.48 units, 1.5 units apart; squeezed
        // to fit when a hand grows past seven.
        private void DominoHandMetrics(DominoView v, int n, out float unit, out float pitch)
        {
            unit = Mathf.Min(1.24f * v.K, 700f / Mathf.Max(1, n) * .82f);
            pitch = n > 1 ? Mathf.Min(1.5f * v.K, (700f - unit) / (n - 1)) : 0;
        }

        private Vector2 DominoHandPos(DominoView v, int player, int index, int count)
        {
            float unit, pitch; DominoHandMetrics(v, count, out unit, out pitch);
            return new Vector2(360 + (index - (count - 1) / 2f) * pitch, player == 0 ? v.HandY : v.BotY);
        }

        private void DominoDrawHands(DominoView v)
        {
            var m = _dominoRef;
            for (int i = v.Hand.childCount - 1; i >= 0; i--) Destroy(v.Hand.GetChild(i).gameObject);
            for (int i = v.BotHand.childCount - 1; i >= 0; i--) Destroy(v.BotHand.GetChild(i).gameObject);

            // Bot hand: face down on the blue band (shown at the end of a round).
            int botCount = m.Hands[1].Count;
            float bu, bp; DominoHandMetrics(v, botCount, out bu, out bp);
            for (int i = 0; i < botCount; i++)
            {
                var at = DominoHandPos(v, 1, i, botCount);
                int t = m.Hands[1][i];
                DominoTile(v.BotHand, "Domino.BotTile." + i, DominoRefTiles.A(t), DominoRefTiles.B(t), true, bu, at.x, at.y, v.Reveal, DominoBack);
            }

            DominoDrawYardChip(v);

            // Player hand: face up, tap or drag.
            var hand = m.Hands[0];
            int n = hand.Count;
            float unit, pitch; DominoHandMetrics(v, n, out unit, out pitch);
            bool myTurn = !m.Over && !m.RoundOver && m.Current == 0 && !v.Busy;
            var playable = new HashSet<int>();
            if (myTurn) foreach (var mv in m.Moves(0)) playable.Add(mv.Tile);
            for (int i = 0; i < n; i++)
            {
                int tile = hand[i];
                var at = DominoHandPos(v, 0, i, n);
                bool lifted = tile == v.Selected;
                float y = at.y - (lifted ? 26 : 0);
                if (lifted)
                {
                    // [D] Highlight element behind the lifted piece.
                    var glow = PoolBox(v.Hand, "Domino.Lift", DominoGold, at.x, y, unit + 12, unit * 2 + 12, unit * .2f);
                    glow.GetComponent<Image>().raycastTarget = false;
                }
                var t = DominoTile(v.Hand, "Domino.HandTile." + i, DominoRefTiles.A(tile), DominoRefTiles.B(tile), true, unit, at.x, y, true, DominoBack);
                bool can = playable.Contains(tile);
                if (myTurn && !can)
                {
                    // [D] DarkenRenderer #0000007D over pieces that cannot go anywhere.
                    var dim = PoolBox(t, "Domino.Dim", new Color(0, 0, 0, .49f), 0, 0, 0, 0, 0);
                    dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero; ReviewPlate(dim, new Color(0, 0, 0, .49f), unit * .14f);
                }
                int captured = tile;
                var button = ReviewButton(v.Hand, "Domino.Hand." + i, "", new Color(1, 1, 1, 0), () => DominoTapHand(v, captured), at.x - pitch / 2, y - unit - 6, Mathf.Max(pitch, 64), unit * 2 + 12);
                button.transition = Selectable.Transition.None;
                var drag = button.gameObject.AddComponent<DominoDrag>();
                var visual = t;
                drag.Begin = p => DominoDragBegin(v, captured, visual);
                drag.Move = p => DominoDragMove(v, visual, p);
                drag.End = p => DominoDragEnd(v, captured, p);
            }
        }

        // Small draw-pile count [I] (the original pile is off-screen at rest).
        private void DominoDrawYardChip(DominoView v)
        {
            var old = v.Hand.parent.Find("Domino.YardChip"); if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            var m = _dominoRef;
            float tileH = 2.48f * v.K;
            float freeTop = v.HandY + tileH / 2 + 4, y = ReviewHeight - freeTop >= 48 ? (freeTop + ReviewHeight) / 2 : v.AreaTop + 22;
            var chip = PoolBox(v.World, "Domino.YardChip", new Color(0, 0, 0, .28f), 96, y, 160, 40, 20);
            chip.SetSiblingIndex(v.Board.GetSiblingIndex());
            var label = ReviewText(chip, Loc.T("Draw pile") + " " + m.Boneyard.Count, 0, 0, 160, 40, 22, new Color(1, 1, 1, .85f));
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Domino.Boneyard";
            v.YardCount = label;
        }

        // [D] placeholder: gold rounded square (#FFBF2F, 60 %) about one tile
        // wide at the spot, the board total in white (56 %). Gold = scores.
        private void DominoDrawSlots(DominoView v)
        {
            for (int i = v.Slots.childCount - 1; i >= 0; i--) Destroy(v.Slots.GetChild(i).gameObject);
            v.SlotCenters.Clear();
            var m = _dominoRef;
            if (v.Selected < 0 || m.Current != 0 || v.Busy) return;
            for (int b = 0; b < 4; b++)
            {
                if (!m.Board.CanPlay(v.Selected, b)) continue;
                var p = m.Board.Preview(v.Selected, b);
                var at = DominoToPage(v, p.X, p.Y);
                v.SlotCenters[b] = at;
                float side = v.Unit * .97f;
                int total = m.Board.PointsIf(v.Selected, b);
                bool scores = DominoRefBoard.Scoring(total) > 0;
                var outline = PoolBox(v.Slots, "Domino.SlotOutline." + b, scores ? new Color(1, 1, 1, .85f) : new Color(1, 1, 1, .32f), at.x, at.y, side + 6, side + 6, side * .26f);
                outline.GetComponent<Image>().raycastTarget = false;
                var slot = PoolBox(v.Slots, "Domino.SlotPlate." + b, new Color(DominoGold.r, DominoGold.g, DominoGold.b, .6f), at.x, at.y, side, side, side * .24f);
                var label = ReviewText(slot, scores ? "+" + total : total.ToString(), 0, 0, 0, 0, Mathf.RoundToInt(Mathf.Clamp(v.Unit * .5f, 20, 40)), new Color(1, 1, 1, scores ? 1 : .7f));
                label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one; label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                ShellHeavy(label);
                int branch = b;
                float tw = Mathf.Max(side, 64), th = Mathf.Max(side, 64);
                var button = ReviewButton(v.Slots, "Domino.Slot." + b, "", new Color(1, 1, 1, 0), () => DominoPlayHuman(v, branch), at.x - tw / 2, at.y - th / 2, tw, th);
                button.transition = Selectable.Transition.None;
                if (!MotionInstant) UiMotion.Pop(slot, 0f, .18f);
            }
        }

        // ---- drag (original control) ----

        private void DominoDragBegin(DominoView v, int tile, RectTransform visual)
        {
            var m = _dominoRef;
            if (v.Session != _screenSession || v.Busy || m.Over || m.RoundOver || m.Current != 0) return;
            bool any = false;
            for (int b = 0; b < 4; b++) if (m.Board.CanPlay(tile, b)) any = true;
            if (!any) return;
            v.Dragging = true; v.DragJust = true;
            if (v.Selected != tile)
            {
                v.Selected = tile;
                Play(Sfx.Tap);
                DominoDrawBoard(v); DominoDrawSlots(v);
            }
            if (visual != null) visual.SetAsLastSibling();
        }

        private void DominoDragMove(DominoView v, RectTransform visual, Vector2 page)
        {
            if (!v.Dragging || visual == null) return;
            visual.anchoredPosition = new Vector2(page.x, -page.y);
        }

        private void DominoDragEnd(DominoView v, int tile, Vector2 page)
        {
            v.DragJust = false;   // the button click (sent before the drag end) was already swallowed
            if (!v.Dragging) return;
            v.Dragging = false;
            // [D] touchPlaceholderMaxDistance 1.5 units (board space).
            float limit = Mathf.Max(1.5f / 1.24f * v.Unit, 56);
            int best = -1; float bestD = float.MaxValue;
            foreach (var kv in v.SlotCenters)
            {
                float d = (kv.Value - page).magnitude;
                if (d < bestD) { bestD = d; best = kv.Key; }
            }
            if (best >= 0 && bestD <= limit && v.Selected == tile) { DominoPlayHuman(v, best, page); return; }
            DominoDrawHands(v);   // snap back; the piece stays lifted with its spots
        }

        private sealed class DominoDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public Action<Vector2> Begin, Move, End;
            private RectTransform Page()
            {
                var t = transform;
                while (t != null && !t.name.StartsWith("Reference.")) t = t.parent;
                return t as RectTransform;
            }
            private bool Local(PointerEventData data, out Vector2 page)
            {
                page = Vector2.zero;
                var root = Page(); if (root == null) return false;
                Vector2 p;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, data.position, data.pressEventCamera, out p)) return false;
                page = new Vector2(p.x, -p.y);
                return true;
            }
            public void OnBeginDrag(PointerEventData data) { Vector2 p; if (Begin != null && Local(data, out p)) Begin(p); }
            public void OnDrag(PointerEventData data) { Vector2 p; if (Move != null && Local(data, out p)) Move(p); }
            public void OnEndDrag(PointerEventData data) { Vector2 p; if (End != null && Local(data, out p)) End(p); }
        }

        // ---- turns ----

        private void DominoStartTurn(DominoView v)
        {
            if (v.Session != _screenSession) return;
            var m = _dominoRef;
            if (m.Over || m.RoundOver) { DominoRoundEnd(v); return; }
            if (v.TurnPill != null) { Destroy(v.TurnPill.gameObject); v.TurnPill = null; }
            if (m.Current == 0)
            {
                if (!m.CanPlay(0))
                {
                    if (m.Boneyard.Count > 0) { DominoAutoDraw(v); return; }
                    v.Busy = true; DominoDraw(v);
                    DominoSign(v, Loc.T("No move for you - your turn passes"), 1.1f);
                    VersusAfter(v.Session, MotionInstant ? 0 : 1.5f, () =>
                    {
                        v.Busy = false;
                        bool ended = m.Pass(0);
                        DominoStore(); DominoLog(v, ended ? "pass roundend" : "pass");
                        DominoDraw(v);
                        DominoStartTurn(v);
                    });
                    return;
                }
                v.Busy = false;
                DominoTurnPill(v, true);
                DominoDraw(v);
                DominoLog(v, "turn");
                return;
            }
            // Bot.
            v.Busy = true; v.Selected = -1;
            DominoDraw(v);
            DominoTurnPill(v, false);
            VersusAfter(v.Session, MotionInstant ? 0 : .35f, () => DominoBotStep(v));
        }

        // Small turn pill ([F] usesSmallerYourTurnIndicators): in the free part
        // of your band, or at the top of the board for the bot.
        private void DominoTurnPill(DominoView v, bool you)
        {
            if (v.TurnPill != null) Destroy(v.TurnPill.gameObject);
            float tileH = 2.48f * v.K, freeTop = v.HandY + tileH / 2 + 4;
            float y = you ? (ReviewHeight - freeTop >= 48 ? (freeTop + ReviewHeight) / 2 : v.AreaBottom + 6) : v.AreaTop + 26;
            var pill = PoolBox(v.Page, "Domino.TurnPill", you ? DominoLipRed : DominoLipBlue, 360, y, 200, 44, 22);
            var text = ReviewText(pill, Loc.T(you ? "Your turn" : "Bot's turn"), 0, 0, 200, 44, 26, Color.white);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            ShellHeavy(text);
            v.TurnPill = pill;
            if (!MotionInstant) UiMotion.Pop(pill, 0f, .25f);
        }

        // Centred dark sign [D] (SkipTurnSign / NoPlacableDominosLeftSign: black
        // 70 % rounded panel 800 x 400 reference px); our wording.
        private void DominoSign(DominoView v, string text, float hold)
        {
            var old = v.Page.Find("Domino.Sign"); if (old != null) Destroy(old.gameObject);
            var holder = new GameObject("Domino.Sign", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Page, false); PlaceCentered(holder, 360 - 246, ReviewHeight / 2 - 123, 492, 246);
            holder.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var plate = Panel(holder, new Color(0, 0, 0, .7f)); Stretch(plate); ReviewPlate(plate, new Color(0, 0, 0, .7f), 60);
            plate.GetComponent<Image>().raycastTarget = false;
            var label = ReviewText(holder, text, 28, 20, 436, 206, 40, Color.white);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Domino.Sign.Text";
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 24; label.resizeTextMaxSize = 40;
            ShellHeavy(label);
            Debug.Log("ReferenceDomino sign=" + text);
            if (MotionInstant) { Destroy(holder.gameObject, hold); return; }
            holder.localScale = new Vector3(.7f, .7f, 1);
            var group = holder.GetComponent<CanvasGroup>(); group.alpha = 0;
            VersusAnimate(v.Session, 0, .3f, t =>
            {
                if (holder == null) return;
                float s = Mathf.Lerp(.7f, 1, 1 - (1 - t) * (1 - t)); holder.localScale = new Vector3(s, s, 1);
                group.alpha = Mathf.Clamp01(t / .66f);
            }, null);
            VersusFade(v.Session, group, 0, .3f, .3f + hold, true);
        }

        // [D] round start: pieces fly from the middle to both hands (deal sound).
        private void DominoDealIntro(DominoView v, Action done)
        {
            var m = _dominoRef;
            v.Busy = true;
            DominoDraw(v);
            var mid = new Vector2(360, ReviewHeight / 2);
            int k = 0;
            for (int p = 0; p < 2; p++)
            {
                var layer = p == 0 ? v.Hand : v.BotHand;
                int count = m.Hands[p].Count;
                for (int i = 0; i < count; i++)
                {
                    var tile = layer.Find(p == 0 ? "Domino.HandTile." + i : "Domino.BotTile." + i) as RectTransform;
                    if (tile == null) continue;
                    var end = tile.anchoredPosition; var start = new Vector2(mid.x, -mid.y);
                    tile.anchoredPosition = start; tile.localScale = new Vector3(.6f, .6f, 1);
                    int index = k++;
                    VersusAnimate(v.Session, .05f * index, .3f, t =>
                    {
                        if (tile == null) return;
                        float e = DominoEase(t);
                        tile.anchoredPosition = Vector2.Lerp(start, end, e);
                        float s = Mathf.Lerp(.6f, 1, e); tile.localScale = new Vector3(s, s, 1);
                    }, index % 3 == 0 ? (Action)(() => Play(Sfx.Flip)) : null);
                }
            }
            VersusAfter(v.Session, .05f * k + .35f, () => { v.Busy = false; if (done != null) done(); });
        }

        // ---- draw pile ----

        // [D] DrawingBoardGood: brown rounded board (outline #3F1B10, face
        // #925441, title plate #B16A4E) about 10 x 7.6 units, off-screen at rest,
        // slid in 2.3 units toward the drawing player.
        private RectTransform DominoYardPanel(DominoView v, int player)
        {
            if (v.YardPanel != null) Destroy(v.YardPanel.gameObject);
            var m = _dominoRef;
            float w = Mathf.Min(640, 9.4f * v.K), h = w * .76f;
            float cy = Mathf.Clamp(ReviewHeight / 2 + (player == 0 ? 1 : -1) * 1.6f * v.K, v.AreaTop + h / 2, v.AreaBottom - h / 2 + 30);
            var panel = new GameObject("Domino.YardPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(v.Yard, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0, 1); panel.pivot = new Vector2(.5f, .5f);
            panel.anchoredPosition = new Vector2(360, -cy); panel.sizeDelta = new Vector2(w, h);
            Func<float, float, float, float, Color, float, RectTransform> box = (x, y, bw, bh, tint, radius) =>
            {
                var b = Panel(panel, tint); b.GetComponent<Image>().raycastTarget = false;
                b.anchorMin = b.anchorMax = new Vector2(.5f, .5f); b.pivot = new Vector2(.5f, .5f);
                b.anchoredPosition = new Vector2(x, y); b.sizeDelta = new Vector2(bw, bh);
                if (radius > 0) ReviewPlate(b, tint, radius);
                return b;
            };
            box(6, -8, w, h, new Color(0, 0, 0, .13f), 40);
            box(0, 0, w, h, new Color32(63, 27, 16, 255), 40);
            box(0, 0, w - 26, h - 26, new Color32(146, 84, 65, 255), 30);
            var title = box(0, h / 2 - 13 - .5f * v.K * .9f, w * .84f, .95f * v.K * .9f, new Color32(177, 106, 78, 255), .45f * v.K);
            var label = ReviewText(title, Loc.T("DRAW PILE"), 0, 0, w * .84f, .95f * v.K * .9f, 30, new Color(1, 1, 1, .92f));
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; ShellHeavy(label);
            int n = m.Boneyard.Count;
            float unit = Mathf.Min(w / 11f, (h - 1.2f * v.K) / 4.6f);
            for (int i = 0; i < n; i++)
            {
                int row = i / 7, col = i % 7, inRow = Mathf.Min(7, n - row * 7);
                float x = (col - (inRow - 1) / 2f) * unit * 1.45f, y = -.25f * v.K - (row - .5f) * unit * 2.35f + (n <= 7 ? -unit * 1.17f : 0);
                var tile = DominoTile(panel, "Domino.YardTile." + i, 0, 0, true, unit, w / 2 + x, h / 2 - y, false, DominoBack);
                tile.anchorMin = tile.anchorMax = new Vector2(0, 1);
                tile.anchoredPosition = new Vector2(w / 2 + x, -(h / 2 - y));
            }
            v.YardPanel = panel;
            return panel;
        }

        private Vector2 DominoYardTop(DominoView v)
        {
            if (v.YardPanel == null) return new Vector2(360, ReviewHeight / 2);
            var last = v.YardPanel.Find("Domino.YardTile." + (_dominoRef.Boneyard.Count - 1)) as RectTransform;
            var p = v.YardPanel.anchoredPosition;
            if (last == null) return new Vector2(p.x, -p.y);
            return new Vector2(p.x - v.YardPanel.sizeDelta.x / 2 + last.anchoredPosition.x, -p.y - v.YardPanel.sizeDelta.y / 2 - last.anchoredPosition.y);
        }

        private void DominoYardShow(DominoView v, int player, Action done)
        {
            if (v.YardOpen) { if (done != null) done(); return; }
            v.YardOpen = true;
            var panel = DominoYardPanel(v, player);
            Debug.Log("ReferenceDomino pile=open player=" + (player == 0 ? "you" : "bot"));
            if (MotionInstant) { if (done != null) done(); return; }
            var end = panel.anchoredPosition; var start = new Vector2(-panel.sizeDelta.x / 2 - 20, end.y);
            panel.anchoredPosition = start;
            VersusAnimate(v.Session, 0, .3f, t => { if (panel != null) panel.anchoredPosition = Vector2.Lerp(start, end, 1 - (1 - t) * (1 - t) * (1 - t)); }, done);
        }

        private void DominoYardHide(DominoView v, Action done)
        {
            if (!v.YardOpen) { if (done != null) done(); return; }
            v.YardOpen = false;
            var panel = v.YardPanel; v.YardPanel = null;
            if (panel == null || MotionInstant) { if (panel != null) Destroy(panel.gameObject); if (done != null) done(); return; }
            var start = panel.anchoredPosition; var end = new Vector2(-panel.sizeDelta.x / 2 - 20, start.y);
            VersusAnimate(v.Session, .15f, .25f, t => { if (panel != null) panel.anchoredPosition = Vector2.Lerp(start, end, t * t); },
                () => { if (panel != null) Destroy(panel.gameObject); if (done != null) done(); });
        }

        // One draw for `player`: the top piece flies from the pile to the hand.
        private void DominoDrawOne(DominoView v, int player, Action done)
        {
            var m = _dominoRef;
            var from = DominoYardTop(v);
            int tile = m.Draw(player);
            DominoStore();
            DominoLog(v, player == 0 ? "draw" : "botdraw");
            Play(Sfx.Flip);
            if (v.YardPanel != null)
            {
                var top = v.YardPanel.Find("Domino.YardTile." + m.Boneyard.Count);
                if (top != null) Destroy(top.gameObject);
            }
            DominoDraw(v);
            if (tile >= 0 && !MotionInstant)
            {
                int index = m.Hands[player].IndexOf(tile);
                var target = (player == 0 ? v.Hand.Find("Domino.HandTile." + index) : v.BotHand.Find("Domino.BotTile." + index)) as RectTransform;
                if (target != null)
                {
                    Vector2 end = target.anchoredPosition, start = new Vector2(from.x, -from.y);
                    target.anchoredPosition = start;
                    VersusAnimate(v.Session, 0, .3f, t => { if (target != null) target.anchoredPosition = Vector2.Lerp(start, end, DominoEase(t)); }, null);
                }
            }
            // [D] playerBoneyardDelay 0.5 / botBoneyardDelay 0 (plus our 0.3 s flight).
            VersusAfter(v.Session, MotionInstant ? 0 : player == 0 ? .5f : .3f, done);
        }

        // Blocked human: draw one domino every 0.5 s until a move exists.
        private void DominoAutoDraw(DominoView v)
        {
            var m = _dominoRef;
            v.Busy = true; v.Selected = -1;
            DominoDraw(v);
            Action step = null;
            step = () =>
            {
                if (v.Session != _screenSession) return;
                if (m.MustDraw(0)) { DominoDrawOne(v, 0, step); return; }
                DominoYardHide(v, () => { v.Busy = false; DominoStartTurn(v); });
            };
            DominoYardShow(v, 0, step);
        }

        private void DominoTapHand(DominoView v, int tile)
        {
            var m = _dominoRef;
            if (v.DragJust) { v.DragJust = false; return; }
            if (v.Session != _screenSession || v.Busy || m.Over || m.RoundOver || m.Current != 0) return;
            bool any = false;
            for (int b = 0; b < 4; b++) if (m.Board.CanPlay(tile, b)) any = true;
            if (!any) { Play(Sfx.Bad); ShellToast(v.Page, Loc.T("That domino has no matching end"), Loc.T("no matching end"), .9f); return; }
            if (v.Selected == tile)
            {
                // Second tap on a lifted tile: place it on its first spot.
                for (int b = 0; b < 4; b++) if (m.Board.CanPlay(tile, b)) { DominoPlayHuman(v, b); return; }
            }
            v.Selected = tile;
            Play(Sfx.Tap);
            DominoDraw(v);
            Debug.Log("ReferenceDomino select=" + DominoRefTiles.A(tile) + "-" + DominoRefTiles.B(tile));
        }

        private void DominoPlayHuman(DominoView v, int branch) { DominoPlayHuman(v, branch, null); }

        private void DominoPlayHuman(DominoView v, int branch, Vector2? dropAt)
        {
            var m = _dominoRef;
            v.DragJust = false;
            if (v.Session != _screenSession || v.Busy || v.Selected < 0 || m.Current != 0 || !m.Board.CanPlay(v.Selected, branch)) return;
            int tile = v.Selected;
            int index = m.Hands[0].IndexOf(tile);
            var from = v.Hand.Find("Domino.HandTile." + index) as RectTransform;
            Vector2 start = dropAt.HasValue ? dropAt.Value : from != null ? new Vector2(from.anchoredPosition.x, -from.anchoredPosition.y) : new Vector2(360, v.HandY);
            v.Selected = -1;
            DominoPlace(v, 0, tile, branch, start);
        }

        // Test hook: the human plays its first legal move (drawing first if needed).
        private void DominoRefTestPlay()
        {
            var v = _dominoView; var m = _dominoRef;
            if (v == null || m == null || v.Busy || m.Over || m.RoundOver || m.Current != 0) return;
            while (m.MustDraw(0)) m.Draw(0);
            var moves = m.Moves(0);
            if (moves.Count == 0) { m.Pass(0); DominoStore(); DominoDraw(v); DominoStartTurn(v); return; }
            v.Selected = moves[0].Tile;
            DominoPlayHuman(v, moves[0].Branch);
        }

        private void DominoBotStep(DominoView v)
        {
            if (v.Session != _screenSession) return;
            var m = _dominoRef;
            if (m.Over || m.RoundOver || m.Current != 1) { v.Busy = false; DominoStartTurn(v); return; }
            if (m.MustDraw(1))
            {
                DominoYardShow(v, 1, () => DominoDrawOne(v, 1, () => DominoBotStep(v)));
                return;
            }
            if (v.YardOpen) { DominoYardHide(v, () => DominoBotStep(v)); return; }
            if (!m.CanPlay(1))
            {
                bool ended = m.Pass(1);
                DominoStore(); DominoLog(v, ended ? "botpass roundend" : "botpass");
                DominoSign(v, Loc.T("The bot has no move and passes"), .9f);
                DominoDraw(v);
                VersusAfter(v.Session, MotionInstant ? 0 : 1.3f, () => { v.Busy = false; DominoStartTurn(v); });
                return;
            }
            var move = m.ChooseBot();
            int index = m.Hands[1].IndexOf(move.Tile);
            var start = DominoHandPos(v, 1, index, m.Hands[1].Count);
            if (MotionInstant) { DominoPlace(v, 1, move.Tile, move.Branch, start); return; }
            // [D] pieceFlyToBoardHold 0.5: the chosen piece is shown lifted, then flies.
            var hidden = v.BotHand.Find("Domino.BotTile." + index);
            if (hidden != null) hidden.gameObject.SetActive(false);
            float bu, bp; DominoHandMetrics(v, m.Hands[1].Count, out bu, out bp);
            var lifted = DominoTile(v.Fx, "Domino.BotLift", DominoRefTiles.A(move.Tile), DominoRefTiles.B(move.Tile), true, bu, start.x, start.y + 30, true, DominoBack);
            Play(Sfx.Tap);
            UiMotion.Pop(lifted, 0f, .2f);
            VersusAfter(v.Session, .5f, () =>
            {
                if (lifted != null) Destroy(lifted.gameObject);
                DominoPlace(v, 1, move.Tile, move.Branch, new Vector2(start.x, start.y + 30));
            });
        }

        // [D] pieceMoveCurve Hermite keys (0, 0.002, slope 6.565) (0.224, 0.714,
        // slope 1.103) (1, 1, slope 0): fast start, soft landing.
        private static float DominoEase(float t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            if (t < .224f) return DominoHermite(0, .002f, 6.565f, .224f, .714f, 1.103f, t);
            return DominoHermite(.224f, .714f, 1.103f, 1, 1, 0, t);
        }

        private static float DominoHermite(float t0, float v0, float m0, float t1, float v1, float m1, float t)
        {
            float dt = t1 - t0, s = (t - t0) / dt, s2 = s * s, s3 = s2 * s;
            return (2 * s3 - 3 * s2 + 1) * v0 + (s3 - 2 * s2 + s) * dt * m0 + (-2 * s3 + 3 * s2) * v1 + (s3 - s2) * dt * m1;
        }

        // Places a tile (model first), animates it from `start` to its spot, then effects.
        private void DominoPlace(DominoView v, int player, int tile, int branch, Vector2 start)
        {
            var m = _dominoRef;
            v.Busy = true;
            var preview = m.Board.Preview(tile, branch);
            int points = m.Play(player, tile, branch);
            DominoStore();
            Play(points > 0 ? Sfx.Good : Sfx.Place);
            DominoLog(v, (player == 0 ? "play" : "botplay") + " points=" + points);
            if (v.TurnPill != null) { Destroy(v.TurnPill.gameObject); v.TurnPill = null; }
            Action after = () =>
            {
                DominoDraw(v);
                if (points > 0) DominoScoreFx(v, player, points, preview);
                float wait = MotionInstant ? 0 : (points > 0 ? .8f : .25f);   // [D] extraMoveDuration 0.25
                VersusAfter(v.Session, wait, () => { v.Busy = false; DominoStartTurn(v); });
            };
            if (MotionInstant) { after(); return; }
            // Flying copy over the current board layout.
            v.Selected = -1;
            DominoDraw(v);
            var at = DominoToPage(v, preview.X, preview.Y);
            int first, second; DominoOrient(preview, out first, out second);
            var fly = DominoTile(v.Fx, "Domino.Flying", first, second, preview.Vertical, v.Unit, start.x, start.y, true, DominoBack);
            VersusAnimate(v.Session, 0, .4f, t =>
            {
                if (fly == null) return;
                float e = DominoEase(t);
                var p = Vector2.Lerp(start, at, e);
                fly.anchoredPosition = new Vector2(p.x, -p.y);
                float s = 1 + .12f * Mathf.Sin(t * Mathf.PI);
                fly.localScale = new Vector3(s, s, 1);
            }, () => { if (fly != null) Destroy(fly.gameObject); after(); });
        }

        // [D] FlyingPoints: plain coloured text rising 1.9 units over 0.55 s.
        private void DominoFlyText(DominoView v, string text, Color tint, Vector2 pos, int size)
        {
            if (MotionInstant) return;
            var holder = new GameObject("Domino.Points", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Fx, false); Place(holder, 0, 0, 720, ReviewHeight);
            var shadow = ReviewText(holder, text, pos.x - 98, pos.y - 37, 200, 80, size, new Color(0, 0, 0, .35f));
            shadow.alignment = TextAnchor.MiddleCenter; shadow.raycastTarget = false; ShellHeavy(shadow);
            var label = ReviewText(holder, text, pos.x - 100, pos.y - 40, 200, 80, size, tint);
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "Domino.Points.Text"; ShellHeavy(label);
            var group = holder.GetComponent<CanvasGroup>(); group.blocksRaycasts = false;
            float rise = 1.9f * v.K;
            VersusAnimate(v.Session, 0, .55f, t =>
            {
                if (holder == null) return;
                holder.anchoredPosition = new Vector2(0, rise * (1 - (1 - t) * (1 - t)));
                group.alpha = t < .7f ? 1 : 1 - (t - .7f) / .3f;
            }, () => { if (holder != null) Destroy(holder.gameObject); });
        }

        // [D] GoalEffect: 6 gold twinkles that barely drift (speed clamped to
        // 1 unit/s, life 0.5-1 s, size 2-3 x 0.13), plus the uniform shake
        // (0.5 x 0.3 units over 0.15 s) of everything on the table.
        private void DominoScoreFx(DominoView v, int player, int points, DominoRefPlaced at)
        {
            if (MotionInstant) return;
            var pos = DominoToPage(v, at.X, at.Y);
            DominoFlyText(v, "+" + points, player == 0 ? DominoRed : DominoBlue, new Vector2(pos.x, pos.y - v.Unit * .6f), 54);
            var rng = new System.Random(points * 31 + at.Tile);
            for (int i = 0; i < 6; i++)
            {
                double a = rng.NextDouble() * Math.PI * 2;
                float speed = .9f * v.K + (float)rng.NextDouble() * .5f * v.K;
                var star = NutsFxStar(v.Fx, DominoGold, pos.x, pos.y, (.26f + (float)rng.NextDouble() * .13f) * v.K);
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2((float)Math.Cos(a) * speed, (float)Math.Sin(a) * speed);
                fx.Gravity = .1f * v.K; fx.Spin = 180; fx.Life = .5f + (float)rng.NextDouble() * .5f;
            }
            var world = v.World;
            float amp = .15f * v.K;
            VersusAnimate(v.Session, 0, .15f, t =>
            {
                if (world == null) return;
                float s = (1 - t) * amp;
                world.anchoredPosition = new Vector2(Mathf.Sin(t * 60) * s, Mathf.Cos(t * 47) * s);
            }, () => { if (world != null) world.anchoredPosition = Vector2.zero; });
        }

        // ---- round / match end ----

        // [D] round end: the bot's pieces are shown, the pieces left are
        // counted 0.15 s apart (points fly to their scorer), 0.5 s, the card.
        private void DominoRoundEnd(DominoView v)
        {
            if (v.Session != _screenSession) return;
            var m = _dominoRef;
            if (m.Over) { if (m.Winner == 0) AnalyticsWin("107_DOMINO", m.Scores[0]); else AnalyticsLoss("107_DOMINO", m.Scores[0]); }
            if (MotionInstant || v.Reveal) { DominoRoundCard(v); return; }
            v.Busy = true; v.Selected = -1; v.Reveal = true;
            if (v.TurnPill != null) { Destroy(v.TurnPill.gameObject); v.TurnPill = null; }
            DominoYardHide(v, null);
            DominoDraw(v);
            bool stuck = m.Hands[0].Count > 0 && m.Hands[1].Count > 0;
            float delay = 0;
            if (stuck) { DominoSign(v, Loc.T("No one can move - the round ends"), .9f); delay = 1.4f; }
            int k = 0;
            for (int p = 0; p < 2; p++)
            {
                int scorer = 1 - p, side = p;
                var layer = p == 0 ? v.Hand : v.BotHand;
                int count = m.Hands[p].Count;
                for (int i = 0; i < count; i++)
                {
                    var tile = layer.Find(p == 0 ? "Domino.HandTile." + i : "Domino.BotTile." + i) as RectTransform;
                    int pips = DominoRefTiles.Pips(m.Hands[p][i]);
                    var at = DominoHandPos(v, p, i, count);
                    Color tint = scorer == 0 ? DominoRed : DominoBlue;
                    VersusAfter(v.Session, delay + .15f * k++, () =>
                    {
                        Play(Sfx.Flip);
                        if (tile != null) UiMotion.Pop(tile, 0f, .2f);
                        DominoFlyText(v, "+" + pips, tint, new Vector2(at.x, at.y + (side == 0 ? -1.4f : 1.4f) * v.K), 40);
                    });
                }
            }
            VersusAfter(v.Session, delay + .15f * k + .5f, () => DominoRoundCard(v));
        }

        private void DominoRoundCard(DominoView v)
        {
            if (v.Session != _screenSession) return;
            var m = _dominoRef;
            v.Busy = true; v.Selected = -1;
            if (v.TurnPill != null) { Destroy(v.TurnPill.gameObject); v.TurnPill = null; }
            DominoDraw(v);
            DominoLog(v, m.Over ? "matchend" : "roundend");
            var old = v.Page.Find("Domino.RoundCard"); if (old != null) Destroy(old.gameObject);
            // [D] cover #000000DB, slate card #415871, peach rows #FDE6D6 with a
            // gold (1st) / silver (2nd) coin, columns Player / Round / Total,
            // restart button beside a wide green next button.
            var overlay = Panel(v.Page, new Color(0, 0, 0, .86f)); overlay.name = "Domino.RoundCard";
            Place(overlay, 0, 0, 720, ReviewHeight); overlay.GetComponent<Image>().raycastTarget = true;
            float cy = ReviewHeight / 2 + 10;
            var card = new GameObject("Domino.RoundCard.Body", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            card.SetParent(overlay, false); Place(card, 0, 0, 720, ReviewHeight);
            PoolBox(card, "Domino.RoundCard.Plate", DominoSlate, 360, cy, 600, 700, 46);
            // Tier badge on top of the card (our own disc + tier name).
            Color[] tierTint = { new Color32(49, 183, 67, 255), new Color32(255, 169, 7, 255), new Color32(200, 62, 231, 255) };
            PoolNode(card, "Domino.RoundCard.BadgeRing", ReviewDisc(), DominoSlate, 360, cy - 350, 132, 132);
            PoolNode(card, "Domino.RoundCard.Badge", ReviewDisc(), tierTint[Mathf.Clamp(m.Tier, 0, 2)], 360, cy - 350, 100, 100);
            var tierText = ReviewText(card, Loc.T(SortDifficultyNames[m.Tier]), 260, cy - 368, 200, 36, 20, Color.white);
            tierText.alignment = TextAnchor.MiddleCenter; tierText.raycastTarget = false; ShellHeavy(tierText);
            var title = ReviewText(card, m.Over ? (m.Winner == 0 ? Loc.T("You win the match!") : Loc.T("The bot wins the match")) : Loc.T("Round") + " " + m.Round + " " + Loc.T("complete"), 80, cy - 282, 560, 70, 46, Color.white);
            title.alignment = TextAnchor.MiddleCenter; title.raycastTarget = false; title.name = "Domino.RoundCard.Title"; ShellHeavy(title);
            PoolBox(card, "Domino.RoundCard.Line0", DominoSlateLine, 277, cy - 206, 103, 14, 7);
            PoolBox(card, "Domino.RoundCard.Line1", DominoSlateLine, 443, cy - 206, 103, 14, 7);
            var note = ReviewText(card, Loc.T("First to") + " " + m.Target + " " + Loc.T("points wins the match"), 80, cy - 186, 560, 44, 24, new Color32(206, 217, 230, 255));
            note.alignment = TextAnchor.MiddleCenter; note.raycastTarget = false;
            string[] heads = { Loc.T("Player"), Loc.T("Round"), Loc.T("Total") };
            float[] cols = { 260, 420, 540 };
            for (int c = 0; c < 3; c++)
            {
                var h = ReviewText(card, heads[c], cols[c] - 80, cy - 128, 160, 36, 22, new Color32(170, 186, 204, 255));
                h.alignment = TextAnchor.MiddleCenter; h.raycastTarget = false;
            }
            var totals = new Text[2];
            for (int p = 0; p < 2; p++)
            {
                float ry = cy - 40 + p * 100;
                Color tint = p == 0 ? DominoRed : DominoBlue;
                PoolBox(card, "Domino.RoundCard.Row" + p, DominoPeach, 360, ry, 530, 84, 42);
                bool first = m.Scores[p] >= m.Scores[1 - p];
                PoolNode(card, "Domino.RoundCard.Medal" + p, ReviewDisc(), new Color(0, 0, 0, .1f), 134, ry + 3, 60, 60);
                PoolNode(card, "Domino.RoundCard.MedalRim" + p, ReviewDisc(), first ? new Color32(255, 194, 9, 255) : new Color32(156, 169, 183, 255), 131, ry, 60, 60);
                PoolNode(card, "Domino.RoundCard.MedalFace" + p, ReviewDisc(), first ? new Color32(255, 211, 23, 255) : new Color32(183, 202, 212, 255), 131, ry, 51, 51);
                var rank = ReviewText(card, first ? "1" : "2", 101, ry - 24, 60, 48, 30, Color.white);
                rank.alignment = TextAnchor.MiddleCenter; rank.raycastTarget = false; ShellHeavy(rank);
                var name = ReviewText(card, Loc.T(p == 0 ? "YOU" : "BOT"), cols[0] - 80, ry - 30, 160, 60, 32, tint);
                name.alignment = TextAnchor.MiddleCenter; name.raycastTarget = false; name.name = "Domino.RoundCard.Cell." + p + ".0"; ShellHeavy(name);
                var round = ReviewText(card, m.RoundScores[p].ToString(), cols[1] - 80, ry - 38, 160, 48, 34, DominoInk);
                round.alignment = TextAnchor.MiddleCenter; round.raycastTarget = false; round.name = "Domino.RoundCard.Cell." + p + ".1"; ShellHeavy(round);
                var hand = ReviewText(card, m.HandBonus[p] > 0 ? "+" + m.HandBonus[p] + " " + Loc.T("from hand") : "", cols[1] - 80, ry + 8, 160, 26, 17, new Color32(120, 128, 138, 255));
                hand.alignment = TextAnchor.MiddleCenter; hand.raycastTarget = false; hand.name = "Domino.RoundCard.Cell." + p + ".2";
                totals[p] = ReviewText(card, m.Scores[p].ToString(), cols[2] - 80, ry - 30, 160, 60, 38, DominoInk);
                totals[p].alignment = TextAnchor.MiddleCenter; totals[p].raycastTarget = false; totals[p].name = "Domino.RoundCard.Cell." + p + ".3"; ShellHeavy(totals[p]);
            }
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } };
            float by = cy + 190;
            var restart = ReviewCircle(card, "Domino.RoundCard.Restart", "restart", null, 130, by, 110, Color.white, ReviewPink, () => DominoAskRestart(v));
            if (m.Over)
            {
                ShellLipButton(card, "Domino.Continue", Loc.T("CONTINUE"), ShellGreen, new Color32(34, 157, 58, 255), 262, by, 328, 110, () =>
                {
                    close();
                    int outcome = m.Winner == 0 ? 1 : 2;
                    VersusRoundEnd("Domino", outcome, true, () => { _dominoRef = m.Rematch(); DominoStore(); ShowReferenceDomino(); AnalyticsNextLevel("107_DOMINO"); }, () => BackToLobby("107_DOMINO"));
                });
            }
            else
            {
                ShellLipButton(card, "Domino.NextRound", Loc.T("NEXT ROUND"), ShellGreen, new Color32(34, 157, 58, 255), 262, by, 328, 110, () =>
                {
                    close();
                    m.NextRound(); DominoStore();
                    v.Busy = false; v.Reveal = false;
                    DominoLog(v, "nextround");
                    DominoDraw(v);
                    if (MotionInstant) DominoStartTurn(v);
                    else DominoDealIntro(v, () => DominoStartTurn(v));
                });
            }
            if (restart != null) restart.gameObject.SetActive(!m.Over);
            Play(m.Over ? (m.Winner == 0 ? Sfx.Win : Sfx.Lose) : Sfx.Good);
            if (MotionInstant) return;
            UiMotion.Fade(overlay, .26f);
            UiMotion.Pop(card, 0f, .3f);
            // [D] numberIncreaseCurve (ease-out): totals count up from the
            // previous total; duration ours (0.6 s).
            for (int p = 0; p < 2; p++)
            {
                var label = totals[p]; int to = m.Scores[p], from = Mathf.Max(0, to - m.RoundScores[p]);
                if (to == from) continue;
                label.text = from.ToString();
                VersusAnimate(v.Session, .35f, .6f, t =>
                {
                    if (label == null) return;
                    float e = 1 - (1 - t) * (1 - t);
                    label.text = Mathf.RoundToInt(Mathf.Lerp(from, to, e)).ToString();
                }, () => Play(Sfx.Pop));
            }
        }
    }
}
