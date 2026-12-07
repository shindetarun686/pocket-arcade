using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Color Blocks (116_BLOCKBLAST) presentation from the APK prefab
    // 116_BLOCKBLAST (BlockBlastController, GridController, BlocksConfig,
    // BlockCell/GridCell, RowPreview/ColumnPreview, FXRowComplete,
    // TextCelebrationController, NoSpaceLeft, power buttons) and the decoded
    // poster; evidence sheet UIReview/apk-ui-analysis-20261125/116_BLOCKBLAST.md.
    // No recording exists. Purple page #382844, 8 x 8 grid (#1C111F frame,
    // #23172A board, #281A30 wells), bevelled blocks in the 8 APK colours with
    // the APK BlockStyle cover, a tray of three (scale 0.5), drag with a lifted
    // piece and a growing shadow, ghost + glowing row/column preview, line
    // bursts with shake, GOOD / GREAT / EXCELLENT / COMBO / BOARD CLEARED
    // celebrations, Undo / Shuffle / Hint yellow power buttons, the intro grid
    // from InitialLayoutData and "No Space Left". Shared engine:
    // PocketArcadeApp.ReferenceWoodenBlocks.cs; rules: BlockPuzzleRefModels.cs.
    public sealed partial class PocketArcadeApp
    {
        private BlockRefBoard _colorBlocksRef;
        private static readonly Color BlastPage = new Color32(56, 40, 68, 255);      // camera #382844
        private static readonly Color BlastFrame = new Color32(28, 17, 31, 255);     // GridVisuals/Frame #1C111F
        private static readonly Color BlastBoard = new Color32(35, 23, 42, 255);     // GridVisuals/Background #23172A
        private static readonly Color BlastSlot = new Color32(40, 26, 48, 255);      // SquareRow/Square #281A30
        private static readonly Color BlastPill = new Color32(35, 23, 42, 255);      // header pill (inferred from the board colour)
        private static readonly Color BlastPreviewGlow = new Color32(255, 254, 210, 255); // RowPreview/Glow #FFFED2
        private static readonly Color BlastNoSpace = new Color32(255, 236, 194, 255);    // NoSpaceLeftLabel #FFECC2
        private static readonly Color BlastOutline = new Color32(34, 20, 44, 255);
        // APK BlocksConfig.blockColorsConfig.
        private static readonly Color[] BlastColors = {
            new Color32(253, 187, 24, 255), new Color32(251, 113, 13, 255), new Color32(226, 50, 43, 255), new Color32(0, 220, 227, 255),
            new Color32(38, 87, 164, 255), new Color32(136, 75, 229, 255), new Color32(126, 219, 54, 255), new Color32(235, 69, 245, 255) };
        // APK InitialLayoutData.cellColors (intro grid, row order assumed top-down).
        private static readonly int[] BlastIntroColors = {
            1, 6, 6, 0, 0, 2, 2, 2, 1, 6, 0, 5, 5, 0, 4, 2, 1, 1, 0, 5, 5, 0, 4, 2, 6, 6, 3, 3, 0, 0, 4, 4,
            6, 6, 3, 1, 1, 5, 5, 5, 5, 5, 1, 4, 4, 1, 3, 5, 5, 2, 1, 4, 4, 1, 3, 3, 5, 2, 2, 1, 1, 6, 6, 3 };

        private void ShowReferenceColorBlocks() { BlockRefShow(BlockRefBoard.ColorBlast); }

        private static Color BlastShade(Color c, float k, float alpha)
        {
            return new Color(c.r * k, c.g * k, c.b * k, alpha);
        }

        // One block cell: dark border (TintableBorder + BlackFrame #00000074), colour face, BlockStyle bevel cover.
        private sealed class BlastCellView
        {
            public RectTransform Root;
            public Image Border, Inner, Bevel;
            public void Set(int color, float alpha)
            {
                if (color < 0) { Root.gameObject.SetActive(false); return; }
                Root.gameObject.SetActive(true);
                Color c = BlastColors[Mathf.Clamp(color, 0, BlastColors.Length - 1)];
                Border.color = BlastShade(c, .5f, alpha);
                Inner.color = new Color(c.r, c.g, c.b, alpha);
                if (Bevel != null) Bevel.color = new Color(1, 1, 1, alpha);
            }
        }

        private static BlastCellView BlastMakeBlock(Transform parent, float size)
        {
            var view = new BlastCellView();
            view.Root = new GameObject("Block", typeof(RectTransform)).GetComponent<RectTransform>();
            view.Root.SetParent(parent, false);
            view.Border = Panel(view.Root, Color.black).GetComponent<Image>(); view.Border.name = "Border"; view.Border.raycastTarget = false;
            Stretch(view.Border.rectTransform); ReviewPlate(view.Border.rectTransform, Color.black, size * .12f);
            var inner = Panel(view.Root, Color.white); inner.name = "Inner"; view.Inner = inner.GetComponent<Image>(); view.Inner.raycastTarget = false;
            Place(inner, size * .05f, size * .05f, size * .9f, size * .9f); ReviewPlate(inner, Color.white, size * .08f);
            var bevelSprite = Art.ReferenceIcon("B2_BlockStyle");
            if (bevelSprite != null)
            {
                view.Bevel = new GameObject("Bevel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                view.Bevel.transform.SetParent(inner, false); view.Bevel.sprite = bevelSprite; view.Bevel.raycastTarget = false;
                Stretch(view.Bevel.rectTransform);
            }
            return view;
        }

        private static BlastCellView BlastCellViewFor(Transform cell, float size)
        {
            var view = BlastMakeBlock(cell, size);
            Stretch(view.Root);
            view.Set(-1, 1);
            return view;
        }

        // Free-standing block at (x, y, size) with a centre pivot for scaling.
        private static RectTransform BlastBlock(Transform parent, float x, float y, float size, int color, float alpha)
        {
            var view = BlastMakeBlock(parent, size);
            PlaceCentered(view.Root, x, y, size, size);
            view.Set(color, alpha);
            return view.Root;
        }

        private void BlastBoardBackground(RectTransform boardRoot, float boardW, float pitch, float s)
        {
            float pad = 12 * s;
            var frame = Panel(boardRoot, BlastFrame); frame.name = "ColorBlocks.Frame"; frame.GetComponent<Image>().raycastTarget = false;
            Place(frame, -pad, -pad, boardW + pad * 2, boardW + pad * 2); ReviewPlate(frame, BlastFrame, 20 * s);
            var inner = Panel(boardRoot, BlastBoard); inner.name = "ColorBlocks.BoardFill"; inner.GetComponent<Image>().raycastTarget = false;
            Place(inner, -4 * s, -4 * s, boardW + 8 * s, boardW + 8 * s); ReviewPlate(inner, BlastBoard, 12 * s);
        }

        private static Sprite _blastGlow;
        private static Sprite BlastGlowSprite()
        {
            if (_blastGlow != null) return _blastGlow;
            var texture = Resources.Load<Texture2D>("ReferenceUI/B2_CircleGlow");
            if (texture == null) return null;
            _blastGlow = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(140, 140, 140, 140));
            return _blastGlow;
        }

        // Glowing bar around a row (horizontal) or column of the board (RowPreview/ColumnPreview, FXRowComplete bar).
        private static Image BlastBar(RectTransform layer, bool row, int index, int n, float pitch, Color tint, float spread)
        {
            var bar = new GameObject(row ? "Row" : "Column", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(layer, false); bar.raycastTarget = false; bar.color = tint;
            var sprite = BlastGlowSprite();
            float thick = pitch * spread, along = n * pitch + pitch * .5f;
            if (sprite != null) { bar.sprite = sprite; bar.type = Image.Type.Sliced; bar.pixelsPerUnitMultiplier = 140f / (thick * .5f); }
            float cx = row ? n * pitch / 2 : index * pitch + pitch / 2, cy = row ? index * pitch + pitch / 2 : n * pitch / 2;
            PlaceCentered(bar.rectTransform, cx - (row ? along : thick) / 2, cy - (row ? thick : along) / 2, row ? along : thick, row ? thick : along);
            return bar;
        }

        private List<GameObject> BlastPreviewBars(RectTransform layer, BlockRefBoard board, HashSet<int> ghost, float pitch)
        {
            var bars = new List<GameObject>();
            int n = board.Size;
            for (int line = 0; line < 2 * n; line++)
            {
                bool row = line < n; int index = row ? line : line - n;
                bool full = true;
                for (int k = 0; k < n && full; k++)
                {
                    int i = row ? index * n + k : k * n + index;
                    if (board.Cells[i] == BlockRefBoard.Empty && !ghost.Contains(i)) full = false;
                }
                if (!full) continue;
                var bar = BlastBar(layer, row, index, n, pitch, new Color(BlastPreviewGlow.r, BlastPreviewGlow.g, BlastPreviewGlow.b, .75f), 1.5f);
                bar.name = "ColorBlocks.PreviewLine." + (row ? "R" : "C") + index;
                bars.Add(bar.gameObject);
            }
            return bars;
        }

        // FXRowComplete / FXColComplete: bar flash per line (0.05 s apart), cells pop and burst into squares; shake on multi-line clears.
        private void BlastClearFx(RectTransform fx, RectTransform boardRoot, BlockRefMove mv, int n, float pitch, Vector2 local, Func<bool> alive)
        {
            var colorOf = new Dictionary<int, int>();
            for (int q = 0; q < mv.ClearedCells.Count; q++) colorOf[mv.ClearedCells[q]] = mv.ClearedColors[q] - 1;
            var spawned = new HashSet<int>();
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            int unit = 0;
            for (int line = 0; line < mv.Rows.Count + mv.Cols.Count; line++, unit++)
            {
                bool row = line < mv.Rows.Count; int index = row ? mv.Rows[line] : mv.Cols[line - mv.Rows.Count];
                float delay0 = unit * .05f; // fxDelayBetweenColsAndLines
                var bar = BlastBar(fx, row, index, n, pitch, new Color(1, 1, 1, 0), 1.2f);
                StartCoroutine(PetdokuTween(() => alive() && bar != null, delay0, .5f, t =>
                {
                    bar.color = new Color(BlastPreviewGlow.r, BlastPreviewGlow.g, BlastPreviewGlow.b, t < .15f ? t / .15f : 1 - (t - .15f) / .85f);
                    bar.rectTransform.localScale = row ? new Vector3(1, 1 + t * .8f, 1) : new Vector3(1 + t * .8f, 1, 1);
                }, () => { if (bar != null) Destroy(bar.gameObject); }));
                var cells = new List<int>();
                for (int k = 0; k < n; k++) { int i = row ? index * n + k : k * n + index; if (colorOf.ContainsKey(i) && spawned.Add(i)) cells.Add(i); }
                cells.Sort((a, b) =>
                {
                    float da = (new Vector2(a % n * pitch, a / n * pitch) - local).sqrMagnitude, db = (new Vector2(b % n * pitch, b / n * pitch) - local).sqrMagnitude;
                    return da.CompareTo(db);
                });
                for (int q = 0; q < cells.Count; q++)
                {
                    int i = cells[q], color = colorOf[i];
                    float x = i % n * pitch + pitch * .02f, y = i / n * pitch + pitch * .02f, size = pitch * .96f, delay = delay0 + q * .02f;
                    var block = BlastBlock(fx, x, y, size, color, 1);
                    StartCoroutine(PetdokuTween(() => alive() && block != null, delay, .32f, t =>
                    {
                        block.localScale = Vector3.one * (t < .3f ? Mathf.Lerp(1, 1.18f, t / .3f) : 1.18f * (1 - (t - .3f) / .7f));
                    }, () => { if (block != null) Destroy(block.gameObject); }));
                    for (int p = 0; p < 3; p++)
                    {
                        var bit = NutsFxImage(fx, null, BlastColors[Mathf.Clamp(color, 0, 7)], x + size / 2, y + size / 2, pitch * .18f, pitch * .18f);
                        var particle = bit.gameObject.AddComponent<NutsFxParticle>();
                        float a = (float)random.NextDouble() * Mathf.PI * 2;
                        particle.Velocity = new Vector2(Mathf.Cos(a) * 180, 220 + Mathf.Sin(a) * 160); particle.Gravity = 1100; particle.Spin = 360;
                        particle.Delay = delay + .08f; particle.Life = .7f; particle.FadeOut = .3f;
                    }
                }
            }
            if (mv.Units >= 2 && !MotionInstant) UiMotion.Shake(boardRoot); // cameraShakeIntensity 0.5
        }

        // Rising celebration text: scale in (OutBack 0.25 s), hold, fade; optional delay.
        private Text BlastFloatText(RectTransform page, string value, Color color, float x, float y, int size, float delay, float life, Func<bool> alive)
        {
            var text = ReviewText(page, value, x - 300, y - size, 600, size * 2, size, new Color(color.r, color.g, color.b, 0));
            text.alignment = TextAnchor.MiddleCenter; text.name = "ColorBlocks.Celebration";
            BlockRefOutline(text, BlastOutline);
            var rect = text.rectTransform; Vector2 start = rect.anchoredPosition;
            StartCoroutine(PetdokuTween(() => alive() && text != null, delay, life, t =>
            {
                float time = t * life;
                float pop = Mathf.Clamp01(time / .25f);
                rect.localScale = Vector3.one * BlockRefBack(pop);
                float alpha = time > life - .3f ? (life - time) / .3f : 1;
                text.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
                rect.anchoredPosition = start + new Vector2(0, 30 * t);
            }, () => { if (text != null) Destroy(text.gameObject); }));
            return text;
        }

        // TextCelebrationController: GOOD #6EFF0D / GREAT #C63DFF / EXCELLENT #FF5F57, COMBO (#D2FFFF) xN (#FFD600),
        // "+score" #FFBF2F (shown after 0.75 s), BOARD CLEARED #FFBF2E (1.75 s). Word thresholds are inferred.
        private void BlastCelebrate(RectTransform page, BlockRefBoard board, BlockRefMove mv, Vector2 centre, float boardX, float boardW, Func<bool> alive)
        {
            if (mv.Units == 0) return;
            foreach (Transform child in page) if (child.name == "ColorBlocks.Celebration") Destroy(child.gameObject);
            float x = Mathf.Clamp(centre.x, boardX + 150, boardX + boardW - 150), y = Mathf.Clamp(centre.y, 330, 900);
            string word = mv.Units >= 4 ? "EXCELLENT" : mv.Units == 3 ? "GREAT" : mv.Units == 2 ? "GOOD" : null;
            Color wordColor = mv.Units >= 4 ? (Color)new Color32(255, 95, 87, 255) : mv.Units == 3 ? (Color)new Color32(198, 61, 255, 255) : (Color)new Color32(110, 255, 13, 255);
            bool early = word != null || board.Combo >= 2;
            if (word != null) BlastFloatText(page, word, wordColor, x, y + 40, 64, .1f, 1.45f, alive);
            if (board.Combo >= 2)
            {
                BlastFloatText(page, "COMBO", new Color32(210, 255, 255, 255), x - 50, y + (word != null ? 110 : 40), 46, .1f, 1.45f, alive);
                BlastFloatText(page, "x" + board.Combo, new Color32(255, 214, 0, 255), x + 95, y + (word != null ? 108 : 38), 56, .2f, 1.35f, alive);
            }
            BlastFloatText(page, "+" + mv.Points, new Color32(255, 191, 47, 255), x, y - 30, 58, early ? .75f : .05f, 1f, alive);
            if (mv.BoardCleared)
            {
                var cleared = BlastFloatText(page, "BOARD CLEARED", new Color32(255, 191, 46, 255), boardX + boardW / 2, y - 120, 70, .2f, 1.75f, alive);
                cleared.resizeTextForBestFit = true; cleared.resizeTextMinSize = 40; cleared.resizeTextMaxSize = 70;
                Art.Sparkle(page, new Vector2(boardX + boardW / 2, y - 120), new Color32(255, 191, 46, 255), 18, 260);
            }
        }

        // NoSpaceLeft label (#FFECC2, stroked) and the end-game cell pop (endGameCellPopAudio).
        private void BlastNoSpaceLeft(RectTransform page, RectTransform fx, BlockRefBoard board, int n, float pitch, float labelY, Func<bool> alive)
        {
            var label = ReviewText(page, "No Space Left", 30, labelY - 45, 660, 90, 60, BlastNoSpace);
            label.alignment = TextAnchor.MiddleCenter; label.name = "ColorBlocks.NoSpaceLeft";
            BlockRefOutline(label, BlastOutline);
            if (MotionInstant) return;
            UiMotion.Pop(label, 0, .3f);
            int order = 0;
            for (int i = 0; i < board.Cells.Length; i++)
            {
                if (board.Cells[i] <= 0) continue;
                var shade = NutsFxImage(fx, null, new Color(0, 0, 0, 0), i % n * pitch + pitch / 2, i / n * pitch + pitch / 2, pitch * .96f, pitch * .96f);
                shade.name = "ColorBlocks.EndShade." + i;
                var image = shade.GetComponent<Image>();
                float delay = .3f + order++ * .015f;
                StartCoroutine(PetdokuTween(() => alive() && shade != null, delay, .25f, t =>
                {
                    image.color = new Color(.08f, .05f, .1f, .5f * t);
                    shade.localScale = Vector3.one * (t < .5f ? Mathf.Lerp(1, 1.12f, t * 2) : Mathf.Lerp(1.12f, 1, (t - .5f) * 2));
                }));
            }
        }

        // Game-over bonus (APK GridCell, re-read 2026-11-27): every remaining block shows the
        // endGameExtraScoreLabel "+10" (TMP text "+10" / "10", #FFE9B8) whose JTransition enters
        // after 0.2 s, rising 0.2 cell units while fading in over 0.5 s, and exits rising another
        // 0.2 units over 0.5 s; the block plays its colour-tinted LoseSolveEffect (one 0.6 s glow /
        // ring particle and a burst of 3 quads living 0.24-0.54 s) and endGameCellPopAudio.
        // Per-cell stagger (0.06 s, board order), the block popping away, particle sizes and the
        // exit starting right after the entry are inferred. tick(k) reports k blocks counted.
        private void BlastEndBonus(RectTransform fx, BlastCellView[] views, BlockRefBoard board, List<int> cells, int n, float pitch,
            Func<bool> alive, Action<int> tick, Action done)
        {
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            Color label = new Color32(255, 233, 184, 255);
            const float stagger = .06f;
            for (int q = 0; q < cells.Count; q++)
            {
                int i = cells[q], counted = q + 1;
                int color = Mathf.Clamp(board.Cells[i] - 1, 0, BlastColors.Length - 1);
                Color tint = BlastColors[color];
                float cx = i % n * pitch + pitch / 2, cy = i / n * pitch + pitch / 2, at = q * stagger;
                var shade = fx.Find("ColorBlocks.EndShade." + i);
                var block = views[i] != null ? views[i].Root : null;
                StartCoroutine(PetdokuTween(() => alive(), at, .3f, t =>
                {
                    if (shade != null) { Destroy(shade.gameObject); shade = null; }
                    if (block != null) block.localScale = Vector3.one * (t < .27f ? Mathf.Lerp(1, 1.15f, t / .27f) : 1.15f * (1 - (t - .27f) / .73f));
                }, () => { if (block != null) block.gameObject.SetActive(false); }));
                var glow = NutsFxImage(fx, Art.Glow, new Color(tint.r, tint.g, tint.b, .9f), cx, cy, pitch * 1.6f, pitch * 1.6f);
                var glowFx = glow.gameObject.AddComponent<NutsFxParticle>(); glowFx.Delay = at; glowFx.Life = .6f; glowFx.FadeIn = .04f; glowFx.FadeOut = .4f; glowFx.Grow = .5f;
                for (int p = 0; p < 3; p++)
                {
                    var quad = NutsFxImage(fx, null, p == 0 ? Color.white : tint, cx, cy, pitch * (.18f + .14f * (float)random.NextDouble()), pitch * (.18f + .14f * (float)random.NextDouble()));
                    var quadFx = quad.gameObject.AddComponent<NutsFxParticle>();
                    float a = (float)random.NextDouble() * Mathf.PI * 2;
                    quadFx.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * pitch * 1.6f; quadFx.Spin = 300;
                    quadFx.Delay = at; quadFx.Life = .24f + .3f * (float)random.NextDouble(); quadFx.FadeOut = .2f;
                }
                var text = ReviewText(fx, "+" + BlockRefBoard.EndBonusPerBlock, cx - pitch, cy - pitch * .4f, pitch * 2, pitch * .8f, Mathf.RoundToInt(pitch * .42f), new Color(label.r, label.g, label.b, 0));
                text.alignment = TextAnchor.MiddleCenter; text.name = "ColorBlocks.EndBonusLabel"; text.raycastTarget = false;
                BlockRefOutline(text, BlastOutline);
                var rect = text.rectTransform; Vector2 home = rect.anchoredPosition; float rise = pitch * .2f;
                bool sounded = false, ticked = false;
                StartCoroutine(PetdokuTween(() => alive() && text != null, at, 1.2f, t =>
                {
                    float time = t * 1.2f;
                    if (!sounded) { sounded = true; if (counted % 2 == 1 || counted == cells.Count) Play(Sfx.Pop); }
                    float alpha, offset;
                    if (time < .2f) { alpha = 0; offset = -rise; }
                    else if (time < .7f) { float e = (time - .2f) / .5f; e = 1 - (1 - e) * (1 - e); alpha = e; offset = -rise * (1 - e); if (!ticked) { ticked = true; tick(counted); } }
                    else { float e = (time - .7f) / .5f; alpha = 1 - e; offset = rise * e; }
                    rect.anchoredPosition = home + new Vector2(0, offset);
                    text.color = new Color(label.r, label.g, label.b, Mathf.Clamp01(alpha));
                }, () => { if (!ticked) tick(counted); if (text != null) Destroy(text.gameObject); }));
            }
            float last = (cells.Count - 1) * stagger + 1.2f + .3f;
            StartCoroutine(PetdokuTween(alive, last, 0, t => { }, () => { tick(cells.Count); if (done != null) done(); }));
        }

        // Yellow power buttons (APK PowerButtonUndo / PowerButtonReshuffle / PowerButtonHint, 218 x 0.6 canvas units,
        // labels hidden). Counts are designed: at 0 the badge shows the video icon and a tap grants one use (after a rewarded ad in AdMob builds).
        private Action BlastPowerButtons(RectTransform page, BlockRefBoard board, float y, float s, Func<bool> finished, Func<bool> blocked,
            Action afterUndo, Action afterShuffle, Action<int[]> afterHint)
        {
            var views = new ShellPowerButton[3];
            Action undo = null, shuffle = null, hint = null, rebuild = null;
            rebuild = () =>
            {
                foreach (var v in views) if (v != null && v.Button != null) { v.Button.gameObject.SetActive(false); Destroy(v.Button.gameObject); }
                float size = 109 * s;
                views[0] = ShellPower(page, "ColorBlocks.Undo", "Undo", null, 124, y, size, ShellYellow, () => undo(), board.Undos > 0 ? ShellBadge.Count : ShellBadge.Video, board.Undos);
                views[0].SetActive(board.CanUndo && !finished());
                views[1] = ShellPower(page, "ColorBlocks.Shuffle", "Reshuffle", null, 360, y, size, ShellYellow, () => shuffle(), board.Shuffles > 0 ? ShellBadge.Count : ShellBadge.Video, board.Shuffles);
                views[1].SetActive(!finished());
                views[2] = ShellPower(page, "ColorBlocks.Hint", "Hint", null, 596, y, size, ShellYellow, () => hint(), board.Hints > 0 ? ShellBadge.Count : ShellBadge.Video, board.Hints);
                views[2].SetActive(!finished());
            };
            // At 0 each power plays a rewarded ad in AdMob builds before its one
            // extra use (granted directly where there are no ads).
            undo = () =>
            {
                if (blocked() || !board.CanUndo) return;
                WithRewardedAd(board.Undos <= 0, () =>
                {
                    if (blocked() || !board.CanUndo) return;
                    if (board.Undos <= 0) board.Undos = 1;
                    if (!board.Undo()) return;
                    Play(Sfx.Tap); rebuild(); afterUndo();
                });
            };
            shuffle = () =>
            {
                if (blocked()) return;
                WithRewardedAd(board.Shuffles <= 0, () =>
                {
                    if (blocked()) return;
                    if (board.Shuffles <= 0) board.Shuffles = 1;
                    if (!board.Shuffle()) return;
                    Play(Sfx.Pop); rebuild(); afterShuffle();
                });
            };
            hint = () =>
            {
                if (blocked()) return;
                if (board.Hint() == null) return;
                WithRewardedAd(board.Hints <= 0, () =>
                {
                    if (blocked()) return;
                    var move = board.Hint();
                    if (move == null) return;
                    if (board.Hints <= 0) board.Hints = 1;
                    board.UseHint();
                    Play(Sfx.Pop); rebuild(); afterHint(move);
                });
            };
            return rebuild;
        }

        // Hint (not in the APK data beyond the button): pulsing ghost of the suggested placement; the piece is pre-selected.
        private void BlastHintGhost(RectTransform page, BlockRefBoard board, int[] move, float boardX, float boardY, float pitch, string ui, Func<bool> alive)
        {
            var shape = board.ShapeAt(move[0]);
            if (shape == null) return;
            var root = new GameObject(ui + ".HintGhost", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(page, false); Place(root, boardX, boardY, board.Size * pitch, board.Size * pitch);
            int x0 = move[1] % board.Size, y0 = move[1] / board.Size;
            for (int k = 0; k < shape.Count; k++)
                BlastBlock(root, (x0 + shape.Xs[k]) * pitch + pitch * .02f, (y0 + shape.Ys[k]) * pitch + pitch * .02f, pitch * .96f, board.TrayColors[move[0]], 1);
            var group = root.GetComponent<CanvasGroup>(); group.alpha = .6f; group.blocksRaycasts = false;
            if (MotionInstant) return;
            StartCoroutine(PetdokuTween(() => alive() && root != null, 0, 8, t => { group.alpha = .35f + .3f * (.5f + .5f * Mathf.Sin(t * 8 * 5)); }));
        }

        // IntroFakeGridController: the InitialLayoutData grid pops in (0.062 s cell animation) and away before play.
        private void BlastIntro(RectTransform fx, int n, float pitch, Func<bool> alive, Action done)
        {
            Play(Sfx.Good);
            float last = 0;
            for (int i = 0; i < n * n && i < BlastIntroColors.Length; i++)
            {
                int r = i / n, c = i % n;
                float x = c * pitch + pitch * .02f, y = r * pitch + pitch * .02f, size = pitch * .96f;
                var block = BlastBlock(fx, x, y, size, BlastIntroColors[i], 1);
                block.localScale = Vector3.zero;
                // cellIntroAnimationDuration 0.062 s per cell (APK); the diagonal
                // stagger and the hold are our own.
                const float pop = .062f;
                float inAt = (r + c) * .035f, outAt = 1.0f + (r + c) * .035f;
                last = Mathf.Max(last, outAt + pop);
                StartCoroutine(PetdokuTween(() => alive() && block != null, inAt, outAt + pop - inAt, t =>
                {
                    float time = inAt + t * (outAt + pop - inAt);
                    if (time < inAt + pop) block.localScale = Vector3.one * BlockRefBack(Mathf.Clamp01((time - inAt) / pop));
                    else if (time < outAt) block.localScale = Vector3.one;
                    else block.localScale = Vector3.one * (1 - Mathf.Clamp01((time - outAt) / pop));
                }, () => { if (block != null) Destroy(block.gameObject); }));
            }
            StartCoroutine(PetdokuTween(alive, last, 0, t => { }, () => { if (done != null) done(); }));
        }
    }
}
