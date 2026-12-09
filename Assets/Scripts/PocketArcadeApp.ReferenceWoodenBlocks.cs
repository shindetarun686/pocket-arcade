using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Wooden Blocks (62_BLOCKPUZZLE) presentation from the APK prefab
    // 62_BLOCKPUZZLE (BlockPuzzleController, Slot, Piece, Piece Tile,
    // GameOver canvas) and the decoded poster; evidence sheet
    // UIReview/apk-ui-analysis-20261125/62_BLOCKPUZZLE.md. No recording exists.
    // Plum page #7D535F, peach-framed 9 x 9 wooden board with alternating 3 x 3
    // boxes, light-tan pieces in a tray of three (scale 0.52), drag with a
    // lifted, enlarged piece and its shadow, peach placement highlight, white
    // "score highlight" on lines about to clear, sequential cell pops
    // (0.05 s apart, 0.3 s scale-down), "Nx STREAK" pill with the APK streak
    // colours/sizes, "No Space Left" and the APK results panel (Your results /
    // NEW DAILY BEST, Today's / Week's / Month's / All-time best, Continue).
    //
    // This file also holds the block-placement engine shared with Color Blocks
    // (PocketArcadeApp.ReferenceColorBlocks.cs). Rules: BlockPuzzleRefModels.cs.
    public sealed partial class PocketArcadeApp
    {
        private BlockRefBoard _woodBlocksRef;
        private static readonly Color WoodPageLight = new Color32(58, 29, 54, 255);    // camera light #7D535F
        private static readonly Color WoodPageDark = new Color32(32, 16, 32, 255);      // camera dark #35292C
        private static readonly Color WoodFrame = new Color32(125, 82, 54, 255);       // paper-theme walnut frame
        private static readonly Color WoodBoxLight = new Color32(49, 32, 25, 255);      // dark inlay behind the cells
        private static readonly Color WoodBoxDark = new Color32(43, 27, 21, 255);
        private static readonly Color WoodBoxLine = new Color32(30, 19, 15, 255);
        private static readonly Color WoodSlotDark = new Color32(84, 54, 32, 255);      // empty cell
        private static readonly Color WoodSlotLight = new Color32(92, 59, 35, 255);
        private static readonly Color WoodTile = new Color32(232, 197, 139, 255);       // occupied / Piece Tile (light tan)
        private static readonly Color[] WoodTones = {
            new Color32(232, 197, 139, 255), new Color32(215, 161, 78, 255), new Color32(196, 101, 76, 255), new Color32(147, 96, 63, 255) };
        private static readonly Color WoodHighlight = new Color32(255, 172, 120, 89);   // Slot.highlightColor #FFAC7859
        private static readonly Color WoodBlocked = new Color32(53, 35, 40, 255);       // Slot.blockedColor #352328
        private static readonly Color WoodUnavailable = new Color32(128, 122, 118, 255); // Piece Tile.unavailableColor (dimmed, greyed so it reads apart from wood tone 3)
        private static readonly Color WoodPill = new Color32(67, 40, 122, 255);          // GameOver panel #4B2F3D (pill: inferred)
        private static readonly Color WoodStreakPill = new Color32(66, 73, 82, 255);    // PlayInfo/Background #424952
        private static readonly Color[] WoodStreakColors = {
            Color.white, Color.white, new Color32(118, 202, 62, 255), new Color32(255, 191, 47, 255),
            new Color32(255, 95, 87, 255), new Color32(0, 194, 240, 255), new Color32(215, 0, 255, 255) };
        private static readonly float[] WoodStreakSizes = { 1, 1, 1.1f, 1.2f, 1.3f, 1.4f, 1.6f };

        private void ShowReferenceWoodenBlocks() { BlockRefShow(BlockRefBoard.Wooden); }

        private static Color WoodSlotColor(int i)
        {
            int r = i / 9, c = i % 9;
            return (r / 3 + c / 3) % 2 == 0 ? WoodSlotDark : WoodSlotLight;
        }

        private static Color WoodTone(int k) { return WoodTones[((k % 4) + 4) % 4]; }
        // Placed tiles use one consistent tone (no per-cell striping).
        private static Color WoodToneOf(int cell) { return WoodTone(1); }

        // ---- paper-theme decoration (presentation only) ----
        private static Sprite _woodGrain;
        private static Sprite WoodGrainSprite()
        {
            if (_woodGrain != null) return _woodGrain;
            const int w = 256, h = 128;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float f = y * .16f + 3.2f * Mathf.Sin(x * .022f + y * .045f) + 1.6f * Mathf.Sin(x * .07f);
                    float fr = f - Mathf.Floor(f);
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (fr < .12f) c = new Color32(40, 20, 10, 70);
                    else if (fr > .5f && fr < .58f) c = new Color32(255, 235, 200, 30);
                    pixels[y * w + x] = c;
                }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            _woodGrain = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100);
            return _woodGrain;
        }

        private static Image WoodGrain(Transform parent, float x, float y, float w, float h, float alpha)
        {
            var go = new GameObject("Wood.Grain", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = WoodGrainSprite(); image.color = new Color(1, 1, 1, alpha); image.raycastTarget = false;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        // Wooden tile: dark outline, grain, light top edge, darker lower edge. Returns the holder so a cell can hide it when empty.
        private static RectTransform WoodTileLook(RectTransform tile, float size)
        {
            var outline = tile.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.16f, .09f, .06f, .85f); outline.effectDistance = new Vector2(1.5f, -1.5f);
            var holder = new GameObject("Tile.Look", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(tile, false); Stretch(holder);
            WoodGrain(holder, size * .04f, size * .04f, size * .92f, size * .92f, .9f);
            var top = Panel(holder, new Color(1, 1, 1, .38f)); top.name = "Tile.Light"; top.GetComponent<Image>().raycastTarget = false;
            Place(top, size * .1f, size * .05f, size * .8f, Mathf.Max(2, size * .05f));
            var low = Panel(holder, new Color(0, 0, 0, .24f)); low.name = "Tile.Shade"; low.GetComponent<Image>().raycastTarget = false;
            Place(low, size * .1f, size * .87f, size * .8f, Mathf.Max(2, size * .07f));
            return holder;
        }

        // Fine tiled grid (white lines, tint with Image.color) for felt and board surfaces.
        private static Sprite _blockGrid;
        private static Sprite BlockGridSprite()
        {
            if (_blockGrid != null) return _blockGrid;
            const int size = 12;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Repeat; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = (x == 0 || y == 0) ? new Color32(255, 255, 255, 40) : new Color32(255, 255, 255, 0);
            texture.SetPixels32(pixels); texture.Apply(false, true);
            _blockGrid = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            return _blockGrid;
        }

        private static Image BlockGridOverlay(Transform parent, float x, float y, float w, float h, Color tint)
        {
            var go = new GameObject("Paper.Grid", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = BlockGridSprite(); image.type = Image.Type.Tiled; image.color = tint; image.raycastTarget = false;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        // Paper page without the old pattern backdrop.
        private RectTransform BlockPaperPage(string name)
        {
            var page = ReviewPage(PaperPage, name);
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) { backdrop.gameObject.SetActive(false); Destroy(backdrop.gameObject); }
            return page;
        }

        // Small muted difficulty word above the header plate (decoration; old tier text kept as the translation key).
        private void BlockPaperTierLabel(RectTransform page, int tier, string oldSuffix)
        {
            string name = SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)];
            var label = ReviewText(page, PaperT(PzTitleCase(name), name + oldSuffix), 160, 80, 400, 30, 24, PaperText2, false);
            label.name = "Paper.TierLabel"; label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
        }

        // Header figures on a plate: muted label above, bold figure below. Returns the figure texts.
        private Text[] BlockPaperFigures(RectTransform page, string[] labels, string[] values, float figureW)
        {
            int n = labels.Length;
            float gap = 24, w = n * figureW + (n - 1) * gap + 56, x0 = 360 - w / 2;
            PaperGameStatPlate(page, x0, 114, w, 92);
            var texts = new Text[n];
            for (int i = 0; i < n; i++)
            {
                float fx = x0 + 28 + i * (figureW + gap);
                var label = ReviewText(page, labels[i], fx, 120, figureW, 28, 22, PaperText2, false);
                label.name = "Paper.FigureLabel"; label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var value = ReviewText(page, values[i], fx, 146, figureW, 52, 42, PaperText);
                value.name = "Paper.FigureValue"; value.alignment = TextAnchor.MiddleCenter; value.raycastTarget = false;
                value.resizeTextForBestFit = true; value.resizeTextMinSize = 20; value.resizeTextMaxSize = 42;
                texts[i] = value;
            }
            return texts;
        }

        // ------------------------------------------------------------------
        // Shared block-placement screen (both games).
        // ------------------------------------------------------------------
        private void BlockRefShow(int kind)
        {
            int session = ++_screenSession;
            bool wood = kind == BlockRefBoard.Wooden;
            string id = wood ? "62_BLOCKPUZZLE" : "116_BLOCKBLAST";
            string ui = wood ? "WoodenBlocks" : "ColorBlocks";
            string logName = "Reference" + ui;
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            string saveKey = (wood ? "woodblocks.v2." : "colorblocks.v2.") + tier;
            string bestKey = id + ".score." + tier;
            var board = wood ? _woodBlocksRef : _colorBlocksRef;
            bool createdNow = false;
            if (board == null || board.Tier != tier)
            {
                board = null;
                var saved = SaveStore.Load<BlockRefSave>(saveKey);
                if (saved != null)
                    try { board = BlockRefBoard.FromSave(saved); if (board.Game != kind || board.Tier != tier) board = null; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid " + ui + " save: " + error.Message); board = null; }
                if (board == null) { board = BlockRefBoard.Create(kind, tier, Environment.TickCount ^ (tier * 7919 + 17)); createdNow = true; }
            }
            if (wood) _woodBlocksRef = board; else _colorBlocksRef = board;

            Action save = () => SaveStore.Write(saveKey, board.Save());
            Action newBoard = () =>
            {
                var fresh = BlockRefBoard.Create(kind, tier, Environment.TickCount ^ (tier * 7919 + 17));
                if (wood) _woodBlocksRef = fresh; else _colorBlocksRef = fresh;
                SaveStore.Write(saveKey, fresh.Save());
            };
            Action restart = () => { newBoard(); BlockRefShow(kind); };
            Action home = () => { newBoard(); BackToLobby(id); };

            // ---- Layout (APK world units -> 720 x 1612 reference units) ----
            // Wooden: board centre y +0.84 u, 1 u = 160 px, pieces at y -2.8 u, x -1.5/0/1.5 u.
            // Color: grid centre 2.71 u above the camera, 1 u = 80 px, options -3.3 u, x +-2.67 u,
            // power buttons 373 canvas units from the bottom (915 x 1931, match height).
            float H = ReviewHeight;
            float s = H >= 1612 ? 1 : Mathf.Clamp((H - (wood ? 508 : 506)) / (wood ? 1104f : 1106f), .55f, 1);
            Func<float, float> Y = y => H >= 1612 ? y + (H - 1612) / 2 : 250 + (y - 250) * s;
            float pitch = (wood ? 72 : 80) * s;
            int n = board.Size;
            float boardW = pitch * n;
            float boardX = 360 - boardW / 2, boardY = Y(wood ? 672 : 589) - boardW / 2;
            float trayY = Y(wood ? 1254 : 1070);
            float[] trayX = wood ? new[] { 120f, 360f, 600f } : new[] { 146f, 360f, 574f };
            float trayScale = wood ? .52f : .5f;
            float buttonsY = H >= 1612 ? 1301 + (H - 1612) : Y(1301);

            // ---- Page and header ----
            var page = BlockPaperPage("Reference." + ui);
            Func<bool> alive = () => session == _screenSession && page != null;
            bool finished = false, busy = false;
            _back = () => BackToLobby(id);
            PaperGameIconButton(page, ui + ".Back", "PaperBack", 18, 112, 96, 52, PaperText2, () => BackToLobby(id));
            PaperGameIconButton(page, ui + ".Restart", "PaperReset", 606, 112, 96, 52, PaperText2, () =>
            {
                if (finished) return;
                Confirm("New game?", "Start a new board? Your best score is kept.", () => { restart(); AnalyticsRestart(id); });
            });
            int bestAtStart = Mathf.Max(0, Best(bestKey));
            BlockPaperTierLabel(page, tier, " MODE");
            var pills = BlockPaperFigures(page, new[] { PaperT("Score", "SCORE"), PaperT("All time", "ALL TIME") },
                new[] { board.Score.ToString(), Mathf.Max(board.Score, bestAtStart).ToString() }, 150);

            // ---- Board ----
            var boardRoot = new GameObject(ui + ".Board", typeof(RectTransform)).GetComponent<RectTransform>();
            boardRoot.SetParent(page, false); Place(boardRoot, boardX, boardY, boardW, boardW);
            var cellButtons = new Button[n * n];
            var cellImages = new Image[n * n];
            var overlays = new Image[n * n];
            var blastViews = new BlastCellView[n * n];
            var woodLooks = new RectTransform[n * n];
            if (wood)
            {
                float frame = 16 * s;
                var drop = Panel(boardRoot, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); drop.name = ui + ".FrameShadow";
                drop.GetComponent<Image>().raycastTarget = false;
                Place(drop, -frame, -frame + 10 * s, boardW + frame * 2, boardW + frame * 2); ReviewPlate(drop, drop.GetComponent<Image>().color, 30 * s);
                var outer = Panel(boardRoot, WoodFrame); outer.name = ui + ".Frame"; outer.GetComponent<Image>().raycastTarget = false;
                Place(outer, -frame, -frame, boardW + frame * 2, boardW + frame * 2); ReviewPlate(outer, WoodFrame, 30 * s);
                WoodGrain(boardRoot, -frame + 8 * s, -frame + 8 * s, boardW + frame * 2 - 16 * s, boardW + frame * 2 - 16 * s, .55f);
                var ring = Panel(boardRoot, new Color32(27, 16, 12, 255)); ring.name = ui + ".InlayRing"; ring.GetComponent<Image>().raycastTarget = false;
                Place(ring, -9 * s, -9 * s, boardW + 18 * s, boardW + 18 * s); ReviewPlate(ring, new Color32(27, 16, 12, 255), 22 * s);
                var inlay = Panel(boardRoot, new Color32(43, 27, 21, 255)); inlay.name = ui + ".Inlay"; inlay.GetComponent<Image>().raycastTarget = false;
                Place(inlay, -6 * s, -6 * s, boardW + 12 * s, boardW + 12 * s); ReviewPlate(inlay, new Color32(43, 27, 21, 255), 18 * s);
                for (int b = 0; b < 9; b++)
                {
                    var box = Panel(boardRoot, (b / 3 + b % 3) % 2 == 0 ? WoodBoxDark : WoodBoxLight); box.name = ui + ".Box." + b;
                    box.GetComponent<Image>().raycastTarget = false; Place(box, b % 3 * 3 * pitch, b / 3 * 3 * pitch, 3 * pitch, 3 * pitch);
                }
                for (int k = 1; k < 3; k++)
                {
                    var v = Panel(boardRoot, WoodBoxLine); v.GetComponent<Image>().raycastTarget = false; Place(v, k * 3 * pitch - 2.5f * s, 0, 5 * s, boardW);
                    var h = Panel(boardRoot, WoodBoxLine); h.GetComponent<Image>().raycastTarget = false; Place(h, 0, k * 3 * pitch - 2.5f * s, boardW, 5 * s);
                }
            }
            else BlastBoardBackground(boardRoot, boardW, pitch, s);
            float slot = wood ? pitch * .88f : pitch * .94f, inset = (pitch - slot) / 2;
            Action<int> cellTap = null;
            for (int i = 0; i < n * n; i++)
            {
                int index = i;
                bool blocked = board.Cells[i] == BlockRefBoard.Blocked;
                float size = blocked ? slot * 1.15f : slot; // Slot.blockedScaleMultiplier 1.15
                float off = (pitch - size) / 2;
                var button = ReviewButton(boardRoot, ui + ".Cell." + i, "", wood ? WoodSlotColor(i) : BlastSlot, () => cellTap(index),
                    i % n * pitch + off, i / n * pitch + off, size, size);
                cellButtons[i] = button; cellImages[i] = button.image;
                if (wood) { ReviewPlate((RectTransform)button.transform, WoodSlotColor(i), size * .16f); woodLooks[i] = WoodTileLook((RectTransform)button.transform, size); woodLooks[i].gameObject.SetActive(false); }
                if (!wood) { ReviewPlate((RectTransform)button.transform, BlastSlot, 7 * s); blastViews[i] = BlastCellViewFor(button.transform, size); }
                var overlay = new GameObject("Highlight", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                overlay.transform.SetParent(button.transform, false); overlay.raycastTarget = false; overlay.color = Color.clear; Stretch(overlay.rectTransform);
                overlays[i] = overlay;
            }
            var previewLayer = new GameObject(ui + ".Preview", typeof(RectTransform)).GetComponent<RectTransform>();
            previewLayer.SetParent(boardRoot, false); Place(previewLayer, 0, 0, boardW, boardW);
            var fxLayer = new GameObject(ui + ".Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fxLayer.SetParent(page, false); Place(fxLayer, boardX, boardY, boardW, boardW);

            // Presentation only: tone of each placed tile (restored saves fall back to tone 1).
            var woodToneAt = new int[n * n];
            for (int wi = 0; wi < woodToneAt.Length; wi++) woodToneAt[wi] = 1;
            Action paint = () =>
            {
                for (int i = 0; i < n * n; i++)
                {
                    int v = board.Cells[i];
                    overlays[i].color = Color.clear;
                    if (wood)
                    {
                        cellImages[i].color = v == BlockRefBoard.Blocked ? WoodBlocked : v > 0 ? WoodTone(woodToneAt[i]) : WoodSlotColor(i);
                        if (woodLooks[i] != null)
                        {
                            woodLooks[i].gameObject.SetActive(v > 0);
                            var cellOutline = woodLooks[i].parent.GetComponent<Outline>();
                            if (cellOutline != null) cellOutline.enabled = v > 0;
                        }
                    }
                    else blastViews[i].Set(v > 0 ? v - 1 : -1, 1);
                }
            };

            // ---- Tray (three pieces) ----
            if (wood)
            {
                float th = 232 * s, ty = trayY - th / 2;
                var trayDrop = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); trayDrop.name = ui + ".TrayShadow";
                trayDrop.GetComponent<Image>().raycastTarget = false;
                Place(trayDrop, 8, ty + 10 * s, 704, th); ReviewPlate(trayDrop, trayDrop.GetComponent<Image>().color, 30 * s);
                var trayFrame = Panel(page, WoodFrame); trayFrame.name = ui + ".TrayFrame"; trayFrame.GetComponent<Image>().raycastTarget = false;
                Place(trayFrame, 8, ty, 704, th); ReviewPlate(trayFrame, WoodFrame, 30 * s);
                WoodGrain(page, 16, ty + 8 * s, 688, th - 16 * s, .55f);
                for (int k = 0; k < 3; k++)
                {
                    var well = Panel(page, new Color32(62, 38, 27, 255)); well.name = ui + ".TrayWell." + k; well.GetComponent<Image>().raycastTarget = false;
                    Place(well, trayX[k] - 102, ty + 16 * s, 204, th - 32 * s); ReviewPlate(well, new Color32(62, 38, 27, 255), 22 * s);
                }
            }
            var trayViews = new RectTransform[3];
            var bodies = new RectTransform[3];
            int selected = -1, dragSlot = -1;
            Action<int> pieceTap = null;
            Action<int, Vector2> dragDown = null, dragMove = null, dragUp = null;
            Action<bool> buildTray = spawn =>
            {
                for (int k = 0; k < 3; k++)
                {
                    if (trayViews[k] != null) { trayViews[k].gameObject.SetActive(false); Destroy(trayViews[k].gameObject); }
                    trayViews[k] = null; if (k != dragSlot) bodies[k] = null;
                }
                for (int k = 0; k < 3; k++)
                {
                    int captured = k;
                    float areaH = 200 * s;
                    var view = ReviewButton(page, ui + ".Piece." + k, "", new Color(1, 1, 1, 0), () => pieceTap(captured), trayX[k] - 110, trayY - areaH / 2, 220, areaH);
                    var label = view.GetComponentInChildren<Text>(); if (label != null) label.text = "";
                    trayViews[k] = (RectTransform)view.transform;
                    var drag = view.gameObject.AddComponent<BlockRefDrag>();
                    drag.Page = page;
                    drag.Down = p => dragDown(captured, p);
                    drag.Move = p => dragMove(captured, p);
                    drag.Up = p => dragUp(captured, p);
                    if (selected == k && board.Tray[k] >= 0)
                    {
                        var glow = NutsFxImage(view.transform, Art.Glow, new Color(1, 1, 1, .32f), 110, areaH / 2, 230, areaH * 1.05f);
                        glow.name = ui + ".Selected";
                    }
                    if (k == dragSlot || board.Tray[k] < 0) continue;
                    var shape = board.ShapeAt(k);
                    var body = BlockRefBody(view.transform, shape, wood ? board.Tray[k] : board.TrayColors[k], pitch, wood, board.Fits(k), ui + ".PieceBody." + k);
                    body.anchoredPosition = new Vector2(110, -areaH / 2);
                    body.localScale = Vector3.one * trayScale * (selected == k ? 1.12f : 1);
                    bodies[k] = body;
                    if (spawn && !MotionInstant)
                    {
                        // Wooden: spawnDuration 0.3 s ease-out; Color: Block tween 0.2 s + BlockAppearEffect glow.
                        float target = trayScale, duration = wood ? .3f : .2f, delay = k * .06f;
                        body.localScale = Vector3.zero;
                        var b = body;
                        StartCoroutine(PetdokuTween(() => alive() && b != null, delay, duration, t =>
                        {
                            float e = wood ? 1 - (1 - t) * (1 - t) : BlockRefBack(t);
                            b.localScale = Vector3.one * target * e;
                        }));
                        if (!wood)
                        {
                            var flash = NutsFxImage(view.transform, Art.Glow, BlastColors[board.TrayColors[k]], 110, areaH / 2, 190, 190);
                            var fx = flash.gameObject.AddComponent<NutsFxParticle>(); fx.Delay = delay; fx.Life = .5f; fx.FadeIn = .06f; fx.FadeOut = .4f; fx.StartAlpha = .8f; fx.Grow = .4f;
                        }
                    }
                }
            };

            // ---- Header, effects and log ----
            Action updateHeader = () =>
            {
                pills[0].text = board.Score.ToString();
                pills[1].text = Mathf.Max(board.Score, Mathf.Max(0, Best(bestKey))).ToString();
            };
            Action log = () =>
            {
                var fits = new string[3];
                for (int k = 0; k < 3; k++) fits[k] = board.Tray[k] < 0 ? "-" : board.Fits(k) ? "1" : "0";
                Debug.Log(logName + " tier=" + tier + " size=" + n + " score=" + board.Score + " best=" + Mathf.Max(0, Best(bestKey))
                    + " streak=" + board.Streak + " combo=" + board.Combo + " moves=" + board.Moves + " lines=" + board.Lines
                    + " tray=" + board.Describe() + " fits=" + string.Join(",", fits) + " filled=" + board.FilledCount
                    + " selected=" + selected + " over=" + board.IsOver + " revived=" + board.Revived
                    + (wood ? "" : " undos=" + board.Undos + " shuffles=" + board.Shuffles + " hints=" + board.Hints + " canUndo=" + board.CanUndo));
            };

            // ---- Preview while dragging (ghost + lines about to clear) ----
            int previewSlot = -1, previewCell = -1;
            var previewBars = new List<GameObject>();
            Action<int, int> preview = (k, cell) =>
            {
                if (k == previewSlot && cell == previewCell) return;
                previewSlot = k; previewCell = cell;
                paint();
                foreach (var bar in previewBars) if (bar != null) Destroy(bar);
                previewBars.Clear();
                if (k < 0 || cell < 0) return;
                var shape = board.ShapeAt(k);
                int x0 = cell % n, y0 = cell / n, color = board.TrayColors[k];
                var ghost = new HashSet<int>();
                for (int q = 0; q < shape.Count; q++) ghost.Add((y0 + shape.Ys[q]) * n + x0 + shape.Xs[q]);
                var clears = new HashSet<int>(board.WouldClear(k, cell));
                foreach (int i in ghost)
                {
                    if (wood) overlays[i].color = clears.Contains(i) ? Color.white : WoodHighlight;
                    else blastViews[i].Set(color, clears.Contains(i) ? 1 : .45f);
                }
                foreach (int i in clears)
                {
                    if (ghost.Contains(i)) continue;
                    if (wood) cellImages[i].color = Color.white;    // Slot.scoreHighlightColor
                    else blastViews[i].Set(color, 1);
                }
                if (!wood && clears.Count > 0) previewBars.AddRange(BlastPreviewBars(previewLayer, board, ghost, pitch));
            };

            // ---- Drag and drop ----
            RectTransform dragLayer = null;
            Vector2 downPos = Vector2.zero, lastPointer = Vector2.zero;
            bool dragMoved = false, lifted = false;
            Func<BlockRefShape, float> liftOf = shape => shape.Height * pitch / 2 + pitch * (wood ? 1.4f : 1.6f); // Piece.touchOffset 0.8 u / extraTouchDeltaY 2.2 u (designed mapping)
            Func<int, Vector2, int> ghostCell = (k, p) =>
            {
                var shape = board.ShapeAt(k);
                if (shape == null) return -1;
                float cx = p.x, cy = p.y - liftOf(shape);
                int gx = Mathf.RoundToInt((cx - shape.Width * pitch / 2 - boardX) / pitch);
                int gy = Mathf.RoundToInt((cy - shape.Height * pitch / 2 - boardY) / pitch);
                return board.CanPlace(shape, gx, gy) ? gy * n + gx : -1;
            };
            Action<RectTransform, bool> setShadow = (body, up) =>
            {
                if (body == null) return;
                var shadow = body.Find("Shadow") as RectTransform;
                if (shadow == null) return;
                float d = pitch * (up ? (wood ? .2f : .3f) : (wood ? .06f : .08f));
                shadow.anchoredPosition = new Vector2(d, -d);
                foreach (var img in shadow.GetComponentsInChildren<Image>()) { var c = img.color; c.a = up ? (wood ? .09f : .12f) : (wood ? .19f : .16f); img.color = c; }
            };

            Action<BlockRefMove, Vector2> clearFx = null;
            Action<BlockRefMove, Vector2> scoreFx = null;
            Action gameOver = null;
            Action clearHint = () => { var old = page.Find(ui + ".HintGhost"); if (old != null) Destroy(old.gameObject); };
            Action buildPowers = null;

            Action<int, int, RectTransform> commit = (k, cell, body) =>
            {
                if (!alive() || finished || board.Tray[k] < 0) return;
                var shape = board.ShapeAt(k);
                int woodToneNow = board.Tray[k];
                var mv = board.Place(k, cell);
                if (mv == null)
                {
                    Play(Sfx.Bad);
                    if (body != null) Destroy(body.gameObject);
                    buildTray(false);
                    return;
                }
                if (wood) foreach (int pc in mv.PlacedCells) woodToneAt[pc] = woodToneNow;
                selected = -1; clearHint();
                Play(Sfx.Place);
                Vector2 centre = new Vector2(boardX + (cell % n) * pitch + shape.Width * pitch / 2, boardY + (cell / n) * pitch + shape.Height * pitch / 2);
                if (body != null)
                {
                    if (MotionInstant) Destroy(body.gameObject);
                    else
                    {
                        var b = body; Vector2 from = b.anchoredPosition, to = new Vector2(centre.x, -centre.y);
                        setShadow(b, false);
                        StartCoroutine(PetdokuTween(() => alive() && b != null, 0, .06f, t => { b.anchoredPosition = Vector2.Lerp(from, to, t); b.localScale = Vector3.one; },
                            () => { if (b != null) Destroy(b.gameObject); }));
                    }
                }
                bodies[k] = null;
                paint();
                if (!MotionInstant)
                    foreach (int i in mv.PlacedCells)
                        if (board.Cells[i] > 0)
                        {
                            var t = cellButtons[i].transform;
                            StartCoroutine(PetdokuTween(() => alive() && t != null, .05f, .16f, e => { t.localScale = Vector3.one * (e < .5f ? Mathf.Lerp(1, 1.08f, e * 2) : Mathf.Lerp(1.08f, 1, (e - .5f) * 2)); }));
                        }
                if (mv.Units > 0) Play(mv.Units > 1 || board.Streak > 1 ? Sfx.Merge : Sfx.Good);
                clearFx(mv, centre);
                scoreFx(mv, centre);
                buildTray(mv.Refilled);
                if (buildPowers != null) buildPowers();
                updateHeader(); save(); log();
                AnalyticsScore(id, board.Score);
                if (wood && board.IsOver) AnalyticsLoss(id, board.Score);
                if (board.IsOver) gameOver();
            };

            dragDown = (k, p) =>
            {
                if (!alive() || finished || busy || dragSlot >= 0 || board.Tray[k] < 0 || bodies[k] == null) return;
                if (_root.Find("ConfirmationOverlay") != null) return;
                dragSlot = k; dragMoved = false; lifted = false; downPos = lastPointer = p;
                var body = bodies[k]; bodies[k] = null;
                if (dragLayer == null)
                {
                    dragLayer = new GameObject(ui + ".DragLayer", typeof(RectTransform)).GetComponent<RectTransform>();
                    dragLayer.SetParent(page, false); Place(dragLayer, 0, 0, 720, H);
                }
                dragLayer.SetAsLastSibling();
                body.SetParent(dragLayer, false);
                body.name = ui + ".Dragging";
                Vector2 start = new Vector2(trayX[k], -trayY);
                body.anchoredPosition = start;
                setShadow(body, true);
                clearHint();
                if (selected >= 0) { selected = -1; }
                Play(Sfx.Tap);
                var shape = board.ShapeAt(k);
                if (MotionInstant) { lifted = true; body.localScale = Vector3.one; body.anchoredPosition = new Vector2(p.x, -(p.y - liftOf(shape))); return; }
                // Piece.increaseDuration 0.2 s: tray scale -> board scale while rising to the finger.
                StartCoroutine(PetdokuTween(() => alive() && body != null && dragSlot == k, 0, .2f, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    body.localScale = Vector3.one * Mathf.Lerp(trayScale, 1, e);
                    body.anchoredPosition = Vector2.Lerp(start, new Vector2(lastPointer.x, -(lastPointer.y - liftOf(shape))), e);
                }, () => { lifted = true; }));
            };
            dragMove = (k, p) =>
            {
                if (k != dragSlot || !alive()) return;
                lastPointer = p;
                if ((p - downPos).magnitude > 10) dragMoved = true;
                var body = dragLayer != null ? dragLayer.Find(ui + ".Dragging") as RectTransform : null;
                if (body != null && lifted) body.anchoredPosition = new Vector2(p.x, -(p.y - liftOf(board.ShapeAt(k))));
                preview(k, ghostCell(k, p));
            };
            dragUp = (k, p) =>
            {
                if (k != dragSlot) return;
                var body = dragLayer != null ? dragLayer.Find(ui + ".Dragging") as RectTransform : null;
                int cell = dragMoved ? ghostCell(k, p) : -1;
                preview(-1, -1);
                dragSlot = -1;
                if (!alive()) return;
                if (cell >= 0) { commit(k, cell, body); return; }
                if (body != null && !dragMoved && trayViews[k] != null)
                {
                    // A tap: put the piece back without rebuilding, so the Button click (select) still fires.
                    body.SetParent(trayViews[k], false); body.name = ui + ".PieceBody." + k;
                    body.anchoredPosition = new Vector2(110, -100 * s); body.localScale = Vector3.one * trayScale;
                    setShadow(body, false); bodies[k] = body;
                    return;
                }
                if (body == null || MotionInstant) { if (body != null) Destroy(body.gameObject); buildTray(false); return; }
                // Invalid drop: back to the tray (0.2 s), shrinking to the tray scale.
                Play(Sfx.Bad);
                body.name = ui + ".Returning";
                Vector2 from = body.anchoredPosition, to = new Vector2(trayX[k], -trayY);
                float scaleFrom = body.localScale.x;
                setShadow(body, false);
                busy = true;
                StartCoroutine(PetdokuTween(() => alive() && body != null, 0, .2f, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    body.anchoredPosition = Vector2.Lerp(from, to, e);
                    body.localScale = Vector3.one * Mathf.Lerp(scaleFrom, trayScale, e);
                }, () => { busy = false; if (body != null) Destroy(body.gameObject); if (alive()) buildTray(false); }));
            };

            // ---- Click path (tests / tap play): select a tray piece, then tap the top-left cell ----
            pieceTap = k =>
            {
                if (!alive() || finished || dragSlot >= 0 || board.Tray[k] < 0) return;
                selected = selected == k ? -1 : k;
                buildTray(false); log();
            };
            cellTap = i =>
            {
                if (!alive() || finished || dragSlot >= 0 || selected < 0) return;
                if (!board.CanPlaceAt(selected, i))
                {
                    Play(Sfx.Bad);
                    if (!MotionInstant) UiMotion.Shake(cellButtons[i]);
                    return;
                }
                commit(selected, i, null);
            };

            // ---- Clear and score effects ----
            clearFx = (mv, centre) =>
            {
                if (mv.Units == 0 || MotionInstant) return;
                if (!wood) { BlastClearFx(fxLayer, boardRoot, mv, n, pitch, centre - new Vector2(boardX, boardY), alive); return; }
                // APK delayBetweenPops 0.05 s, Slot.scaleDownDuration 0.3 s, Solve ring particle.
                var order = new List<int>(mv.ClearedCells);
                Vector2 local = centre - new Vector2(boardX, boardY);
                order.Sort((a, b) =>
                {
                    float da = (new Vector2(a % n * pitch + pitch / 2, a / n * pitch + pitch / 2) - local).sqrMagnitude;
                    float db = (new Vector2(b % n * pitch + pitch / 2, b / n * pitch + pitch / 2) - local).sqrMagnitude;
                    return da.CompareTo(db);
                });
                // delayBetweenPops is a fixed 0.05 s in the APK data (the earlier
                // cap that sped multi-line clears up was our own; removed 2026-11-27).
                const float step = .05f;
                for (int q = 0; q < order.Count; q++)
                {
                    int i = order[q];
                    var tile = NutsFxImage(fxLayer, null, Color.white, i % n * pitch + pitch / 2, i / n * pitch + pitch / 2, slot, slot);
                    var image = tile.GetComponent<Image>();
                    float delay = q * step;
                    StartCoroutine(PetdokuTween(() => alive() && tile != null, 0, delay + .38f, t =>
                    {
                        float time = t * (delay + .38f) - delay;
                        if (time < 0) { image.color = WoodTile; return; }
                        if (time < .08f) { image.color = Color.Lerp(Color.white, WoodTile, time / .08f); tile.localScale = Vector3.one * Mathf.Lerp(1, 1.12f, time / .08f); return; }
                        float e = Mathf.Clamp01((time - .08f) / .3f);
                        tile.localScale = Vector3.one * 1.12f * (1 - e * e);
                        image.color = WoodTile;
                    }, () => { if (tile != null) Destroy(tile.gameObject); }));
                }
                var units = new List<Vector2>();
                foreach (int r in mv.Rows) units.Add(new Vector2(boardW / 2, r * pitch + pitch / 2));
                foreach (int c in mv.Cols) units.Add(new Vector2(c * pitch + pitch / 2, boardW / 2));
                foreach (int q in mv.Squares) units.Add(new Vector2(q % 3 * 3 * pitch + 1.5f * pitch, q / 3 * 3 * pitch + 1.5f * pitch));
                var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
                foreach (var u in units)
                {
                    var ring = NutsFxImage(fxLayer, Art.Glow, new Color(1, .93f, .8f, 1), u.x, u.y, pitch * 2.2f, pitch * 2.2f);
                    var ringFx = ring.gameObject.AddComponent<NutsFxParticle>(); ringFx.Life = .5f; ringFx.FadeIn = .05f; ringFx.FadeOut = .35f; ringFx.Grow = 1.4f; ringFx.StartAlpha = .7f;
                    for (int q = 0; q < 6; q++)
                    {
                        float a = q * Mathf.PI / 3 + (float)random.NextDouble() * .5f;
                        var star = NutsFxStar(fxLayer, q % 2 == 0 ? Color.white : WoodTile, u.x, u.y, 14 + (float)random.NextDouble() * 10);
                        var fx = star.gameObject.AddComponent<NutsFxParticle>();
                        fx.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (140 + (float)random.NextDouble() * 80); fx.Life = .55f; fx.FadeOut = .3f; fx.Spin = 200;
                    }
                }
            };
            scoreFx = (mv, centre) =>
            {
                if (MotionInstant) return;
                UiMotion.Pulse(pills[0]);
                if (!wood) { BlastCelebrate(page, board, mv, centre, boardX, boardW, alive); return; }
                if (mv.ClearPoints <= 0) return;
                var plus = ReviewText(page, "+" + mv.Points, centre.x - 150, centre.y - 40, 300, 80, 48, Color.white);
                plus.alignment = TextAnchor.MiddleCenter; BlockRefOutline(plus, new Color32(75, 47, 61, 255));
                var plusFx = plus.gameObject.AddComponent<NutsFxParticle>(); plusFx.Velocity = new Vector2(0, 110); plusFx.Life = .9f; plusFx.FadeIn = .05f; plusFx.FadeOut = .35f;
                if (mv.Units > 1)
                {
                    var combo = ReviewText(page, "Combo x" + mv.Units, 60, boardY - 84, 600, 70, 52, Color.white);
                    combo.alignment = TextAnchor.MiddleCenter; BlockRefOutline(combo, new Color32(75, 47, 61, 255));
                    UiMotion.Pop(combo, 0, .25f);
                    var comboFx = combo.gameObject.AddComponent<NutsFxParticle>(); comboFx.Life = 1.3f; comboFx.FadeIn = .05f; comboFx.FadeOut = .3f; comboFx.Velocity = new Vector2(0, 20);
                }
                if (board.Streak >= 2) WoodStreak(page, board.Streak, boardY + boardW / 2 - 60, alive);
            };

            // ---- Game over ----
            Action showResults = () =>
            {
                bool newDaily;
                var bests = BlockRefRecord(id, tier, board.Score, out newDaily);
                updateHeader();
                BlockRefResults(wood, ui, tier, board.Score, bests, newDaily, () => { restart(); AnalyticsNextLevel(id); }, home);
            };
            gameOver = () =>
            {
                if (finished) return;
                finished = true; selected = -1;
                if (buildPowers != null) buildPowers();
                log();
                Play(Sfx.Lose);
                if (wood)
                {
                    // APK GameOver: "No Space Left" over a #7D535FEF veil, then the results panel.
                    var veil = Panel(_root, new Color32(125, 83, 95, 239)); veil.name = ui + ".NoSpaceLeft"; Stretch(veil);
                    veil.GetComponent<Image>().raycastTarget = true;
                    var layer = new GameObject("Layer", typeof(RectTransform)).GetComponent<RectTransform>();
                    layer.SetParent(veil, false); Place(layer, 0, 0, 720, H); layer.localScale = Vector3.one * (ScreenW / 720f);
                    float f = Mathf.Min(.75f, H / 2150f);
                    var title = ReviewText(layer, "No Space Left", 0, H / 2 - 394 * f - 70, 720, 140, Mathf.RoundToInt(90 * f), Color.white);
                    title.alignment = TextAnchor.MiddleCenter;
                    if (!MotionInstant) { UiMotion.Fade(layer, .3f); UiMotion.Pop(title, .1f, .3f); }
                    // APK game-over data: durationBeforeFadeOut 3.0 s, then fadeOutDuration /
                    // uiFadeOutDuration 0.4 s on an ease-out curve before the results
                    // (was a 1.8 s hold and a hard cut).
                    Action toResults = () => { if (veil != null) Destroy(veil.gameObject); if (alive()) showResults(); };
                    if (MotionInstant) StartCoroutine(ResultAfter(session, 0, toResults));
                    else
                    {
                        var fade = UiMotion.Ensure<CanvasGroup>(layer.gameObject);
                        StartCoroutine(PetdokuTween(() => alive() && fade != null, 3f, .4f, t => { fade.alpha = 1 - (2 * t - t * t); }, toResults));
                    }
                }
                else
                {
                    BlastNoSpaceLeft(page, fxLayer, board, n, pitch, Y(545), alive);
                    // Color Blocks end bonus (APK GridCell FinalScoreLabel "+10"): only once the game
                    // has really ended (revive already used, or No thanks). A new screen session
                    // also cancels the shell's final LEVEL FAILED card (score game: results instead).
                    Action endGame = () =>
                    {
                        int endSession = ++_screenSession;
                        Func<bool> endAlive = () => _screenSession == endSession && page != null;
                        int before = board.Score;
                        var scored = board.ApplyEndBonus();
                        AnalyticsLoss(id, board.Score);
                        save(); log();
                        Debug.Log(logName + " endBonus cells=" + scored.Count + " points=" + (board.Score - before) + " score=" + board.Score);
                        if (MotionInstant || scored.Count == 0) { showResults(); return; }
                        int bestShown = Mathf.Max(0, Best(bestKey));
                        BlastEndBonus(fxLayer, blastViews, board, scored, n, pitch, endAlive, k =>
                        {
                            int value = before + k * BlockRefBoard.EndBonusPerBlock;
                            pills[0].text = value.ToString(); pills[1].text = Mathf.Max(value, bestShown).ToString();
                        }, () => { if (endAlive()) showResults(); });
                    };
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.9f, () =>
                    {
                        if (board.Revived || board.EndBonusApplied) { endGame(); return; }
                        // Offline "Save me": a fresh tray of blocks that fit (APK revive state exists; flow inferred).
                        ShowLevelFailed(() =>
                        {
                            if (board.Revive()) { save(); log(); }
                            BlockRefShow(kind);
                        }, () =>
                        {
                            // Skip the shell's final LEVEL FAILED card: this is a score game; the end
                            // bonus plays on the board, then its results.
                            endGame();
                        }, restart, home);
                    }));
                }
            };

            // ---- Build ----
            paint();
            buildTray(createdNow);
            if (!wood) buildPowers = BlastPowerButtons(page, board, buttonsY, s, () => finished, () => finished || dragSlot >= 0 || busy, () =>
            {
                paint(); buildTray(false); updateHeader(); save(); log();
                AnalyticsScore(id, board.Score);
            }, () =>
            {
                buildTray(true); save(); log();
            }, hintMove =>
            {
                AnalyticsHint(id);
                clearHint();
                selected = hintMove[0];
                buildTray(false);
                BlastHintGhost(page, board, hintMove, boardX, boardY, pitch, ui, alive);
                save(); log();
            });
            if (buildPowers != null) buildPowers();
            if (!wood && createdNow && !MotionInstant)
            {
                busy = true;
                BlastIntro(fxLayer, n, pitch, alive, () => { busy = false; });
            }
            save(); log();
            if (board.IsOver) gameOver();
        }

        // Ease used by the APK block tween (tweenEase 7, inferred OutBack).
        private static float BlockRefBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
        }

        private static void BlockRefOutline(Text text, Color color)
        {
            var outline = text.gameObject.AddComponent<Outline>(); outline.effectColor = color; outline.effectDistance = new Vector2(2.5f, -2.5f);
        }

        // One tray / drag piece: cells at board pitch around the centre pivot, shadow first.
        private RectTransform BlockRefBody(Transform parent, BlockRefShape shape, int color, float pitch, bool wood, bool available, string name)
        {
            float w = shape.Width * pitch, h = shape.Height * pitch;
            var body = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(parent, false);
            body.anchorMin = body.anchorMax = new Vector2(0, 1); body.pivot = new Vector2(.5f, .5f); body.sizeDelta = new Vector2(w, h);
            var shadow = new GameObject("Shadow", typeof(RectTransform)).GetComponent<RectTransform>();
            shadow.SetParent(body, false); Place(shadow, 0, 0, w, h);
            float size = wood ? pitch * .88f : pitch * .96f, inset = (pitch - size) / 2;
            for (int k = 0; k < shape.Count; k++)
            {
                float x = shape.Xs[k] * pitch, y = shape.Ys[k] * pitch;
                var sh = Panel(shadow, new Color(0, 0, 0, wood ? .19f : .16f)); sh.GetComponent<Image>().raycastTarget = false;
                Place(sh, x + inset, y + inset, size, size);
                if (!wood) ReviewPlate(sh, new Color(0, 0, 0, .16f), 6);
                if (wood)
                {
                    Color tileColor = available ? WoodTone(color) : WoodUnavailable;
                    var tile = Panel(body, tileColor); tile.name = "Tile"; tile.GetComponent<Image>().raycastTarget = false;
                    Place(tile, x + inset, y + inset, size, size);
                    ReviewPlate(tile, tileColor, size * .16f); WoodTileLook(tile, size);
                }
                else BlastBlock(body, x + inset, y + inset, size, color, available ? 1 : .35f);
            }
            float d = pitch * (wood ? .06f : .08f);
            shadow.anchoredPosition = new Vector2(d, -d);
            return body;
        }

        // APK PlayInfo: "Nx STREAK" on a #424952 pill; colour/size by streak; scale in 0.4 s, stay 0.8 s, fade 0.25 s.
        private void WoodStreak(RectTransform page, int streak, float y, Func<bool> alive)
        {
            var old = page.Find("WoodenBlocks.Streak"); if (old != null) Destroy(old.gameObject);
            int level = Mathf.Clamp(streak, 0, WoodStreakColors.Length - 1);
            var root = new GameObject("WoodenBlocks.Streak", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(page, false); PlaceCentered(root, 360 - 160, y - 35, 320, 70);
            var pill = Panel(root, WoodStreakPill); Stretch(pill); ReviewPlate(pill, WoodStreakPill, 35); pill.GetComponent<Image>().raycastTarget = false;
            var text = ReviewText(root, streak + "x STREAK", 0, 0, 320, 70, 44, WoodStreakColors[level]); text.alignment = TextAnchor.MiddleCenter;
            float size = WoodStreakSizes[level];
            var group = root.GetComponent<CanvasGroup>();
            root.localScale = Vector3.zero;
            StartCoroutine(PetdokuTween(() => alive() && root != null, 0, 1.45f, t =>
            {
                float time = t * 1.45f;
                if (time < .4f) { float e = time / .4f; root.localScale = Vector3.one * size * (1 - (1 - e) * (1 - e)); group.alpha = 1; }
                else if (time < 1.2f) { root.localScale = Vector3.one * size; group.alpha = 1; }
                else group.alpha = 1 - (time - 1.2f) / .25f;
            }, () => { if (root != null) Destroy(root.gameObject); }));
        }

        // Today / week / month / all-time bests per game and tier. Returns {day, week, month, all}.
        private static int[] BlockRefRecord(string id, int tier, int score, out bool newDaily)
        {
            var now = DateTime.Now;
            int[] stamps = {
                now.Year * 10000 + now.Month * 100 + now.Day,
                now.Year * 100 + CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday),
                now.Year * 100 + now.Month };
            string[] names = { "day", "week", "month" };
            string prefix = "blockref." + id + ".t" + tier + ".";
            var result = new int[4];
            newDaily = false;
            for (int k = 0; k < 3; k++)
            {
                int previous = SaveStore.GetInt(prefix + names[k] + ".stamp", 0) == stamps[k] ? SaveStore.GetInt(prefix + names[k], 0) : 0;
                if (k == 0 && score > previous && score > 0) newDaily = true;
                result[k] = Math.Max(previous, score);
                SaveStore.SetInt(prefix + names[k], result[k]); SaveStore.SetInt(prefix + names[k] + ".stamp", stamps[k]);
            }
            RecordBest(id + ".score." + tier, score, false);
            result[3] = Math.Max(0, Best(id + ".score." + tier));
            SaveStore.Flush();
            return result;
        }

        private static Sprite _blockRefBadge;
        private static Sprite BlockRefBadgeSprite()
        {
            if (_blockRefBadge != null) return _blockRefBadge;
            var texture = Resources.Load<Texture2D>("ReferenceUI/B2_HighscoreBadge");
            if (texture == null) return null;
            // APK HighscoreBadge border (100, 123, 100, 123).
            _blockRefBadge = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(100, 123, 100, 123));
            return _blockRefBadge;
        }

        // APK 62_BLOCKPUZZLE GameOver: NewHighscore ("NEW DAILY BEST", Great) or
        // ScoreResult ("Your results", Today's / Week's / Month's / All-time best,
        // Continue). Canvas 1242 x 2150 matched by height (scale <= 0.75).
        private void BlockRefResults(bool wood, string ui, int tier, int score, int[] bests, bool newDaily, Action playAgain, Action home)
        {
            var existing = _root.Find(ui + ".GameOver"); if (existing != null) Destroy(existing.gameObject);
            Color veil = wood ? (Color)new Color32(125, 83, 95, 239) : (Color)new Color32(56, 40, 68, 239);
            var overlay = Panel(_root, veil); overlay.name = ui + ".GameOver"; Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject(ui + ".GameOver.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            float H = ReviewHeight;
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, H); layer.localScale = Vector3.one * (ScreenW / 720f);
            float f = Mathf.Min(.75f, H / 2150f), cy = H / 2;
            Func<float, float> Yc = canvasY => cy - canvasY * f;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } };
            _back = () => { close(); home(); };
            Color panel = new Color32(75, 47, 61, 201); // #4B2F3DC9
            float panelY = newDaily ? 154.7f : 126.7f, panelH = newDaily ? 1040.3f : 1307.8f;
            var plate = Panel(layer, panel); plate.GetComponent<Image>().raycastTarget = false;
            Place(plate, 360 - 435 * f, Yc(panelY) - panelH * f / 2, 870 * f, panelH * f); ReviewPlate(plate, panel, 60 * f);

            if (newDaily)
            {
                // Light_Left / Light_Right: Impatto beams (#FE9B9B38) swinging from the top corners.
                var beam = Art.ReferenceIcon("Impatto");
                for (int side = 0; side < 2; side++)
                {
                    var light = new GameObject("Light." + side, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    light.transform.SetParent(layer, false); light.raycastTarget = false; light.sprite = beam;
                    light.color = new Color32(254, 155, 155, 70);
                    var rt = light.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(.5f, 0);
                    rt.anchoredPosition = new Vector2(side == 0 ? -2 : 722, 30); rt.sizeDelta = new Vector2(500 * f, 1406 * f);
                    float baseAngle = side == 0 ? -160 : 160;
                    rt.localRotation = Quaternion.Euler(0, 0, baseAngle);
                    rt.SetSiblingIndex(0);
                    if (!MotionInstant)
                    {
                        var r = rt; int sign = side == 0 ? 1 : -1;
                        StartCoroutine(PetdokuTween(() => r != null, 0, 30, t => { r.localRotation = Quaternion.Euler(0, 0, baseAngle + sign * 10 * Mathf.Sin(t * 30 * 1.6f)); }));
                    }
                }
                BlockRefFace(layer, tier, 360, Yc(724.2f), .8f * f);
                var title = ReviewText(layer, "NEW DAILY BEST", 40, Yc(287.2f) - 60, 640, 120, Mathf.RoundToInt(86 * f), Color.white);
                title.alignment = TextAnchor.MiddleCenter;
                BlockRefBadge(layer, score, Yc(-130.4f), .8f * f);
                BlockRefButton(layer, ui + ".Great", "Great", Yc(-602f), f, () => { close(); BlockRefResults(wood, ui, tier, score, bests, false, playAgain, home); });
                Play(Sfx.Win);
                if (!MotionInstant) { UiMotion.Pop(title, .2f, .3f); for (int k = 0; k < 14; k++) BlockRefConfetti(layer, k, Yc(287.2f)); }
            }
            else
            {
                BlockRefFace(layer, tier, 360, Yc(829.9f), .8f * f);
                var title = ReviewText(layer, "Your results", 40, Yc(449) - 60, 640, 120, Mathf.RoundToInt(92 * f), Color.white);
                title.alignment = TextAnchor.MiddleCenter;
                BlockRefBadge(layer, score, Yc(162.7f), .6f * f);
                string[] labels = { "Today's best", "Week's best", "Month's best", "All-time best" };
                Color[] colors = { new Color32(255, 202, 82, 255), new Color32(255, 145, 139, 255), new Color32(175, 249, 126, 255), new Color32(115, 227, 253, 255) };
                float[] rows = { -75.2f, -184.6f, -294f, -403.4f };
                for (int k = 0; k < 4; k++)
                {
                    float rowY = Yc(rows[k]) - 43 * f;
                    var label = ReviewText(layer, labels[k], 360 + (-98.2f - 260.8f) * f, rowY, 521.6f * f, 86 * f, Mathf.RoundToInt(59.6f * f), colors[k]);
                    label.name = ui + ".Best." + k;
                    var value = ReviewText(layer, bests[k].ToString(), 360 + (299.5f - 93.4f) * f, rowY, 186.9f * f + 40, 86 * f, Mathf.RoundToInt(59.6f * f), colors[k]);
                    value.name = ui + ".BestValue." + k;
                    if (!MotionInstant) { UiMotion.Fade(label, .25f, .15f + k * .08f); UiMotion.Fade(value, .25f, .15f + k * .08f); }
                }
                BlockRefButton(layer, ui + ".Continue", "Continue", Yc(-673f), f, () => { close(); playAgain(); });
            }
            if (!MotionInstant) UiMotion.Fade(layer, .3f);
            Debug.Log("Reference" + ui + " results score=" + score + " day=" + bests[0] + " week=" + bests[1] + " month=" + bests[2] + " all=" + bests[3] + " newDaily=" + newDaily);
        }

        // Difficulty mascot (440 px image), label below.
        private void BlockRefFace(RectTransform layer, int tier, float cx, float cy, float k)
        {
            Color[] faces = { new Color32(118, 202, 62, 255), new Color32(255, 191, 47, 255), new Color32(226, 87, 255, 255), ReferenceDifficultyColors[3], ReferenceDifficultyColors[4] };
            Color[] labels = { new Color32(118, 202, 62, 255), new Color32(255, 191, 47, 255), new Color32(221, 88, 255, 255), ReferenceDifficultyColors[3], ReferenceDifficultyColors[4] };
            Color face = faces[Mathf.Clamp(tier, 0, 4)];
            var slot = new GameObject("Face", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(ReferenceDifficultyFaceSlot));
            slot.transform.SetParent(layer, false); slot.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(slot.GetComponent<RectTransform>(), cx - 220 * k, cy - 15 * k - 220 * k, 440 * k, 440 * k);
            slot.GetComponent<ReferenceDifficultyFaceSlot>().Show(Mathf.Clamp(tier, 0, 4), face, 1, 1, 0);
            var text = ReviewText(layer, SortDifficultyNames[Mathf.Clamp(tier, 0, 4)], cx - 300, cy + 250 * k - 65 * k, 600, 130 * k, Mathf.RoundToInt(90 * k), labels[Mathf.Clamp(tier, 0, 4)]);
            text.alignment = TextAnchor.MiddleCenter;
            if (!MotionInstant) UiMotion.Pop(slot.GetComponent<Image>(), 0, .3f);
        }

        // HighscoreBadge ribbon (#FF9B9B) with "Score" above and the value (#424952).
        private void BlockRefBadge(RectTransform layer, int score, float cy, float k)
        {
            float w = 816.5f * k, h = 247 * k;
            var badge = new GameObject("ScoreBadge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            badge.transform.SetParent(layer, false); badge.raycastTarget = false; badge.color = new Color32(255, 155, 155, 255);
            var sprite = BlockRefBadgeSprite();
            if (sprite != null) { badge.sprite = sprite; badge.type = Image.Type.Sliced; badge.pixelsPerUnitMultiplier = 247f / h; }
            Place(badge.rectTransform, 360 - w / 2, cy - h / 2, w, h);
            var title = ReviewText(layer, "Score", 60, cy - 191.4f * k - 50 * k, 600, 100 * k, Mathf.RoundToInt(80.75f * k), Color.white);
            title.alignment = TextAnchor.MiddleCenter;
            var value = ReviewText(badge.transform, score.ToString(), 0, -3.5f * k, w, h, Mathf.RoundToInt(150 * k), new Color32(66, 73, 82, 255));
            value.alignment = TextAnchor.MiddleCenter; value.name = "Score";
            if (!MotionInstant) UiMotion.Pop(badge, .1f, .3f);
        }

        // Cyan APK button (Sfondo #00C2F0 over a #0095BC lip, shadowed white label).
        private void BlockRefButton(RectTransform layer, string name, string label, float cy, float f, Action action)
        {
            float w = Mathf.Min(460, 455 * f / .75f), h = Mathf.Max(80, 105 * f / .75f);
            var lip = Panel(layer, new Color32(0, 149, 188, 255)); lip.GetComponent<Image>().raycastTarget = false;
            Place(lip, 360 - w / 2, cy - h / 2 + 7, w, h); ReviewPlate(lip, new Color32(0, 149, 188, 255), h / 2);
            var button = ReviewButton(layer, name, "", new Color32(0, 194, 240, 255), action, 360 - w / 2, cy - h / 2, w, h);
            ReviewPlate((RectTransform)button.transform, new Color32(0, 194, 240, 255), h / 2);
            var shadow = ReviewText(button.transform, label, 2, 2, w, h, Mathf.RoundToInt(h * .5f), new Color(0, 0, 0, .5f)); shadow.alignment = TextAnchor.MiddleCenter;
            var text = ReviewText(button.transform, label, 0, 0, w, h, Mathf.RoundToInt(h * .5f), Color.white); text.alignment = TextAnchor.MiddleCenter;
            if (!MotionInstant) UiMotion.Pop(button, .35f, .25f);
        }

        private void BlockRefConfetti(RectTransform layer, int k, float y)
        {
            Color[] tints = { new Color32(255, 202, 82, 255), new Color32(255, 145, 139, 255), new Color32(175, 249, 126, 255), new Color32(115, 227, 253, 255), Color.white };
            var random = new System.Random(k * 7919 + 3);
            float x = 360 + ((float)random.NextDouble() - .5f) * 520;
            var bit = NutsFxImage(layer, null, tints[k % tints.Length], x, y - 40, 12, 18);
            var fx = bit.gameObject.AddComponent<NutsFxParticle>();
            fx.Velocity = new Vector2(((float)random.NextDouble() - .5f) * 260, 380 + (float)random.NextDouble() * 220); fx.Gravity = 700; fx.Spin = 300;
            fx.Life = 1.6f; fx.FadeOut = .5f; fx.Delay = .15f + k * .03f; fx.Sway = 60;
        }

        // Pointer input on a tray piece in page units (x right, y down).
        private sealed class BlockRefDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public RectTransform Page;
            public Action<Vector2> Down, Move, Up;
            private bool _down;
            private Vector2 Local(PointerEventData data)
            {
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Page, data.position, data.pressEventCamera, out local);
                return new Vector2(local.x, -local.y);
            }
            public void OnPointerDown(PointerEventData data) { if (Page == null) return; _down = true; if (Down != null) Down(Local(data)); }
            public void OnBeginDrag(PointerEventData data) { }
            public void OnDrag(PointerEventData data) { if (_down && Page != null && Move != null) Move(Local(data)); }
            public void OnEndDrag(PointerEventData data) { }
            public void OnPointerUp(PointerEventData data) { if (!_down || Page == null) return; _down = false; if (Up != null) Up(Local(data)); }
        }
    }
}
