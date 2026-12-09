using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Tap Match after the original APK (no recording exists; evidence sheet
    // UIReview/apk-ui-analysis-20261125/64_TAPMATCH.md). From the APK: chapter
    // background colours, the 521 packaged layouts (9 x 11 board, odd layers
    // half a tile right), the white fruit/food card sprites (B2_TapTileNN) with
    // their drop shadow, covered cards tinted #ABABAB, the dark rounded stack
    // tray with seven pale slots, yellow Undo (Back) / Hint (Solve) /
    // Reshuffle power buttons with count badges, "Ohh, the stack is full",
    // the triple-solve light + dots burst and the level-1 speech bubble text.
    // Measured canvas units were scaled by 720 / 1473. Motion timing, the
    // icon dealing and the burst drawing are independently designed.
    // Rules: TapMatchRefModels.cs; save "tapmatch.v2" (Codex's v1 untouched).
    public sealed partial class PocketArcadeApp
    {
        private TapMatchRefBoard _tapMatchRef;
        private bool _tapMatchArrived;
        private static bool _tapMatchLevelsLoaded;
        private const string TapMatchRefKey = "tapmatch.v2";
        private static readonly Color[] TapMatchChapterColors = {
            new Color32(61, 22, 80, 255), new Color32(30, 42, 98, 255), new Color32(74, 32, 56, 255), new Color32(16, 68, 63, 255),
            new Color32(85, 24, 60, 255), new Color32(70, 26, 92, 255), new Color32(30, 63, 42, 255), new Color32(18, 63, 102, 255),
            new Color32(55, 32, 106, 255), new Color32(15, 74, 72, 255), new Color32(87, 32, 78, 255), new Color32(23, 64, 90, 255),
            new Color32(36, 27, 82, 255)
        };
        private static readonly Color TapMatchLocked = new Color32(171, 171, 171, 255);
        private static readonly Color TapMatchTray = new Color32(0, 0, 0, 0);
        private static readonly Color TapMatchSlot = new Color32(62, 38, 27, 255);
        private static readonly Color TapMatchIconPink = new Color32(206, 138, 170, 255);
        private static readonly Color TapMatchPill = new Color32(67, 40, 122, 235);
        private static readonly Color TapMatchBubble = new Color32(255, 225, 158, 255);
        private static readonly Color TapMatchInk = new Color32(66, 73, 82, 255);
        private const float TapMatchPitch = 78, TapMatchSlotW = 70, TapMatchSlotH = 75, TapMatchTrayW = 573, TapMatchTrayH = 115;
        private const float TapMatchCardRatio = 175f / 160f * .95f;

        private static void EnsureTapMatchLevels()
        {
            if (_tapMatchLevelsLoaded) return;
            _tapMatchLevelsLoaded = true;
            var asset = Resources.Load<TextAsset>("ReferenceUI/B2_TapMatchLevels");
            if (asset != null) TapMatchRefLevels.Load(asset.text);
            if (TapMatchRefLevels.Loaded == 0) Debug.LogWarning("ReferenceTapMatch: packaged layouts missing, using the designed fallback.");
        }

        private static Sprite TapMatchCardSprite(int icon) { return Art.ReferenceIcon("B2_TapTile" + icon.ToString("00")); }

        private void ShowReferenceTapMatch()
        {
            const string id = "64_TAPMATCH";
            EnsureTapMatchLevels();
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            int level = Level(id);
            if (_tapMatchRef == null || _tapMatchRef.Tier != tier || _tapMatchRef.Level != level)
            {
                _tapMatchRef = null;
                var saved = SaveStore.Load<TapMatchRefSave>(TapMatchRefKey);
                if (saved != null)
                {
                    try { var restored = TapMatchRefBoard.FromSave(saved); if (restored.Tier == tier && restored.Level == level && !restored.IsWon) _tapMatchRef = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Tap Match save: " + error.Message); }
                }
                if (_tapMatchRef == null) { _tapMatchRef = TapMatchRefBoard.Create(tier, level, LevelSeed(id, level) + tier * 101); _tapMatchArrived = true; }
            }
            RenderReferenceTapMatch(id);
        }

        private void RenderReferenceTapMatch(string id)
        {
            int session = ++_screenSession;
            var board = _tapMatchRef;
            int tier = board.Tier, level = board.Level, chapter = TapMatchRefLevels.ChapterFor(level);
            bool intro = (_tapMatchArrived || board.AtStart) && !MotionInstant;
            _tapMatchArrived = false;
            bool busy = false, finished = board.IsWon;
            int version = 0, tutorialTile = -1;
            var trayPrevX = new Dictionary<int, float>();      // tile -> tray x before the change
            var fromTray = new Dictionary<int, Vector2>();     // tile -> tray position it returns from
            var brighten = new HashSet<int>();
            bool shuffled = false;
            Action save = () => SaveStore.Write(TapMatchRefKey, board.Save());
            save();

            Action next = () =>
            {
                int n = Level(id) + 1; SetLevel(id, n);
                _tapMatchRef = TapMatchRefBoard.Create(tier, n, LevelSeed(id, n) + tier * 101);
                SaveStore.Write(TapMatchRefKey, _tapMatchRef.Save());
                _tapMatchArrived = true;
                ShowReferenceTapMatch();
            };

            Action render = null;
            Action<int> tap = null;
            Action undo = null, solve = null, shuffle = null, afterChange = null;
            RectTransform page = null, fx = null, trayLayer = null;
            var cellViews = new Dictionary<int, RectTransform>();
            var trayViews = new Dictionary<int, RectTransform>();
            float H = 0, trayCy = 0, slotX0 = 0;
            Func<int, float> slotX = s => slotX0 + s * TapMatchPitch;
            Func<int, Vector2> cellCentre = null;
            float cardW = 60, cardH = 60;

            render = () =>
            {
                if (session != _screenSession) return;
                version++;
                page = BlockPaperPage("Reference.TapMatch");
                H = ReviewHeight;
                _back = () => BackToLobby(id);
                PaperGameIconButton(page, "TapMatch.Back", "PaperBack", 18, 112, 96, 52, PaperText2, () => BackToLobby(id));
                var restart = PaperGameIconButton(page, "TapMatch.Restart", "PaperReset", 605, 112, 97, 52, PaperText2, () =>
                {
                    if (busy || finished) return;
                    Confirm("Restart level?", "Put every card back where it started?", () =>
                    {
                        board.Restart(); save(); _tapMatchArrived = true; RenderReferenceTapMatch(id);
                        AnalyticsRestart(id);
                    });
                });
                restart.interactable = !board.AtStart && !finished;
                var restartIcon = restart.transform.Find("Paper.Icon.PaperReset");
                if (restartIcon != null && !restart.interactable) { var faded = PaperText2; faded.a = .4f; restartIcon.GetComponent<Image>().color = faded; }
                BlockPaperTierLabel(page, tier, "");
                BlockPaperFigures(page, new[] { PaperT("Level", "LEVEL") }, new[] { level.ToString() }, 150)[0].name = "Shell.Level";

                // ---- Geometry: APK canvas 1473 wide -> 720 (x .4888). Stack tray
                // 1172 x 235 with seven 160 x 170 slots (scale .9); powers 218.
                float powersCy = H - 142;
                trayCy = H - 290;
                slotX0 = 360 - TapMatchPitch * 3;
                float boardTop = 236, boardBottom = trayCy - TapMatchTrayH / 2 - 22;
                float unit = Mathf.Min(690f / 9.2f, (boardBottom - boardTop) / 11.4f);
                int minX2 = int.MaxValue, maxX2 = int.MinValue, minY4 = int.MaxValue, maxY4 = int.MinValue;
                for (int i = 0; i < board.Count; i++)
                {
                    var t = board.Tile(i);
                    minX2 = Math.Min(minX2, t.X2); maxX2 = Math.Max(maxX2, t.X2); minY4 = Math.Min(minY4, t.Y4); maxY4 = Math.Max(maxY4, t.Y4);
                }
                float bw = (maxX2 - minX2) / 2f + 1, bh = (maxY4 - minY4) / 4f + 1;
                float ox = 360 - bw * unit / 2, oy = (boardTop + boardBottom) / 2 - bh * unit / 2;
                cardW = unit * .985f; cardH = cardW * TapMatchCardRatio;
                int capturedMinX2 = minX2, capturedMinY4 = minY4; float capturedUnit = unit;
                cellCentre = i =>
                {
                    var t = board.Tile(i);
                    return new Vector2(ox + ((t.X2 - capturedMinX2) / 2f + .5f) * capturedUnit, oy + ((t.Y4 - capturedMinY4) / 4f + .5f) * capturedUnit);
                };

                // ---- Board: lower layers first; within a layer upper rows first so
                // a card's lower lip sits behind the card in front of it.
                // Felt table behind the cards (decoration only).
                {
                    float feltY = boardTop - 14, feltH = boardBottom - boardTop + 28;
                    var feltDrop = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); feltDrop.name = "TapMatch.FeltShadow";
                    feltDrop.GetComponent<Image>().raycastTarget = false;
                    Place(feltDrop, 8, feltY + 10, 704, feltH); ReviewPlate(feltDrop, feltDrop.GetComponent<Image>().color, 32);
                    var felt = Panel(page, new Color32(47, 110, 94, 255)); felt.name = "TapMatch.Felt"; felt.GetComponent<Image>().raycastTarget = false;
                    Place(felt, 8, feltY, 704, feltH); ReviewPlate(felt, new Color32(47, 110, 94, 255), 32);
                    BlockGridOverlay(page, 18, feltY + 10, 684, feltH - 20, new Color(1, 1, 1, .5f));
                }
                var boardLayer = new GameObject("TapMatch.Board", typeof(RectTransform)).GetComponent<RectTransform>();
                boardLayer.SetParent(page, false); Place(boardLayer, 0, 0, 720, H);
                var order = new List<int>();
                for (int i = 0; i < board.Count; i++) if (board.Tile(i).State == 0) order.Add(i);
                order.Sort((a, b) =>
                {
                    var ta = board.Tile(a); var tb = board.Tile(b);
                    if (ta.Layer != tb.Layer) return ta.Layer.CompareTo(tb.Layer);
                    if (ta.Y4 != tb.Y4) return ta.Y4.CompareTo(tb.Y4);
                    return ta.X2.CompareTo(tb.X2);
                });
                cellViews.Clear(); trayViews.Clear();
                var introTargets = new List<KeyValuePair<RectTransform, int>>();
                foreach (int i in order)
                {
                    int index = i;
                    var c = cellCentre(i);
                    bool open = board.IsAccessible(i);
                    var button = ReviewButton(boardLayer, "TapMatch.Cell." + i, "", new Color(0, 0, 0, 0), () => tap(index), c.x - cardW / 2, c.y - cardH / 2, cardW, cardH);
                    button.transition = Selectable.Transition.None;
                    var rect = button.GetComponent<RectTransform>();
                    PlaceCentered(rect, c.x - cardW / 2, c.y - cardH / 2, cardW, cardH);
                    var card = TapMatchCard(rect, board.Tile(i).Icon, open ? Color.white : TapMatchLocked);
                    button.interactable = open && !finished && !board.IsLost;
                    cellViews[i] = rect;
                    if (brighten.Contains(i) && !MotionInstant)
                    {
                        card.color = TapMatchLocked;
                        var image = card;
                        StartCoroutine(SceTween(() => session == _screenSession && image != null, .05f, .2f, t => image.color = Color.Lerp(TapMatchLocked, Color.white, t), null));
                        UiMotion.Pulse(rect, .05f);
                    }
                    Vector2 back;
                    if (fromTray.TryGetValue(i, out back) && !MotionInstant)
                        UiMotion.Slide(rect, new Vector2(back.x - c.x, -(back.y - c.y)), .28f);
                    if (shuffled && !MotionInstant) UiMotion.Flip(card, (i % 7) * .025f, .22f);
                    if (intro) introTargets.Add(new KeyValuePair<RectTransform, int>(rect, board.Tile(i).Layer));
                }
                brighten.Clear(); fromTray.Clear(); shuffled = false;

                // ---- Stack tray (APK LevelStack: #0000003A plate, #FAFFD728 slots).
                {
                    float fx0 = 360 - TapMatchTrayW / 2 - 10, fy0 = trayCy - TapMatchTrayH / 2 - 6, fw = TapMatchTrayW + 20, fh = TapMatchTrayH + 12;
                    var trayDrop = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); trayDrop.name = "TapMatch.TrayShadow";
                    trayDrop.GetComponent<Image>().raycastTarget = false;
                    Place(trayDrop, fx0, fy0 + 8, fw, fh); ReviewPlate(trayDrop, trayDrop.GetComponent<Image>().color, 34);
                    var trayFrame = Panel(page, WoodFrame); trayFrame.name = "TapMatch.TrayFrame"; trayFrame.GetComponent<Image>().raycastTarget = false;
                    Place(trayFrame, fx0, fy0, fw, fh); ReviewPlate(trayFrame, WoodFrame, 34);
                    WoodGrain(page, fx0 + 8, fy0 + 6, fw - 16, fh - 12, .55f);
                }
                var tray = Panel(page, TapMatchTray); tray.name = "TapMatch.Tray";
                Place(tray, 360 - TapMatchTrayW / 2, trayCy - TapMatchTrayH / 2, TapMatchTrayW, TapMatchTrayH);
                ReviewPlate(tray, TapMatchTray, 46); tray.GetComponent<Image>().raycastTarget = false;
                for (int s = 0; s < TapMatchRefBoard.StackSize; s++)
                {
                    var slot = Panel(page, TapMatchSlot); slot.name = "TapMatch.Slot." + s;
                    Place(slot, slotX(s) - TapMatchSlotW / 2, trayCy - TapMatchSlotH / 2, TapMatchSlotW, TapMatchSlotH);
                    ReviewPlate(slot, TapMatchSlot, 16); slot.GetComponent<Image>().raycastTarget = false;
                }
                trayLayer = new GameObject("TapMatch.StackCards", typeof(RectTransform)).GetComponent<RectTransform>();
                trayLayer.SetParent(page, false); Place(trayLayer, 0, 0, 720, H);
                float tw = TapMatchPitch - 4, th = tw * TapMatchCardRatio;
                for (int s = 0; s < board.StackCount; s++)
                {
                    int tile = board.StackTile(s);
                    var view = new GameObject("TapMatch.Stack." + s, typeof(RectTransform)).GetComponent<RectTransform>();
                    view.SetParent(trayLayer, false); PlaceCentered(view, slotX(s) - tw / 2, trayCy - th / 2, tw, th);
                    TapMatchCard(view, board.Tile(tile).Icon, Color.white);
                    trayViews[tile] = view;
                    float prev;
                    if (trayPrevX.TryGetValue(tile, out prev) && Mathf.Abs(prev - slotX(s)) > .5f && !MotionInstant)
                        UiMotion.Slide(view, new Vector2(prev - slotX(s), 0), .18f);
                }
                trayPrevX.Clear();

                // ---- Powers (APK order BackPower, CompletePower, ReshufflePower;
                // shared yellow PowerButtons, labels hidden, count badges).
                var undoView = BlockPaperTool(page, "TapMatch.Undo", "Undo", "Undo", 208, powersCy, 96, () => undo(),
                    board.Backs > 0 ? ShellBadge.Count : ShellBadge.Video, board.Backs);
                undoView.SetActive(board.CanUndo && !finished);
                var solveView = BlockPaperTool(page, "TapMatch.Hint", "Hint", "Hint", 360, powersCy, 96, () => solve(),
                    board.Solves > 0 ? ShellBadge.Count : ShellBadge.Video, board.Solves);
                solveView.SetActive(board.CanSolve && !finished);
                var shuffleView = BlockPaperTool(page, "TapMatch.Shuffle", "Reshuffle", "Reshuffle", 512, powersCy, 96, () => shuffle(),
                    board.Shuffles > 0 ? ShellBadge.Count : ShellBadge.Video, board.Shuffles);
                shuffleView.SetActive(board.CanShuffle && !finished);

                fx = new GameObject("TapMatch.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
                fx.SetParent(page, false); Place(fx, 0, 0, 720, H);

                // ---- Level intro: layers fly in one after another (APK Layer_FlyIn).
                if (intro)
                {
                    intro = false;
                    foreach (var pair in introTargets)
                        UiMotion.Slide(pair.Key, new Vector2(0, 420 + pair.Value * 30), .34f, .05f + pair.Value * .11f + (pair.Key.anchoredPosition.x / 720f) * .06f);
                }

                // ---- Level-1 tutorial bubble (APK TapMatchTutorial_1 text, #FFE19E
                // bubble, hand pointer); never blocks input.
                tutorialTile = -1;
                if (level == 1 && board.AtStart && SaveStore.GetInt("tapmatch.v2.tutorial", 0) == 0)
                {
                    if (version == 1 && Analytics.IsActive(id)) AnalyticsTutorial(id);
                    var plan = board.Plan;
                    foreach (int t in plan) if (board.IsAccessible(t)) { tutorialTile = t; break; }
                    var bubble = Panel(page, TapMatchBubble); bubble.name = "TapMatch.Tutorial";
                    Place(bubble, 98, boardTop - 6, 524, 172); ReviewPlate(bubble, TapMatchBubble, 30); bubble.GetComponent<Image>().raycastTarget = false;
                    var text = ReviewText(bubble, "Tap to collect cards.\nComplete sets of 3 to clear cards.\nYou can hold up to 7 cards in your stack, so collect strategically!", 20, 10, 484, 152, 25, TapMatchInk);
                    text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                    if (!MotionInstant) UiMotion.Pop(bubble, .6f, .25f);
                    var hand = Art.ReferenceIcon("Mano");
                    if (hand != null && tutorialTile >= 0)
                    {
                        var c = cellCentre(tutorialTile);
                        var img = new GameObject("TapMatch.TutorialHand", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        img.transform.SetParent(page, false); img.sprite = hand; img.preserveAspect = true; img.raycastTarget = false;
                        img.color = new Color32(255, 238, 174, 255);
                        Place(img.rectTransform, c.x - 4, c.y + 4, 70, 106);
                        if (!MotionInstant) UiMotion.Pulse(img, .9f);
                    }
                }

                // ---- One log line per render (tests: click TapMatch.Cell.<next>).
                var stackText = new System.Text.StringBuilder();
                for (int s = 0; s < board.StackCount; s++) { if (s > 0) stackText.Append(','); stackText.Append(board.Tile(board.StackTile(s)).Icon); }
                var openText = new System.Text.StringBuilder(); int openCount = 0;
                for (int i = 0; i < board.Count; i++) if (board.IsAccessible(i)) { if (openCount++ > 0) openText.Append(','); openText.Append(i); }
                int nextTile = -1;
                foreach (int t in board.Plan) if (board.Tile(t).State == 0) { nextTile = board.IsAccessible(t) ? t : -1; break; }
                Debug.Log("ReferenceTapMatch level=" + level + " tier=" + tier + " chapter=" + chapter + " layout=" + board.LayoutIndex
                    + " tiles=" + board.Remaining + "/" + board.Count + " board=" + board.OnBoard + " open=" + openCount + " stack=[" + stackText + "]"
                    + " moves=" + board.Moves + " back=" + board.Backs + " solve=" + board.Solves + " shuffle=" + board.Shuffles
                    + " won=" + board.IsWon + " lost=" + board.IsLost + " busy=" + busy + " next=" + nextTile + " openTiles=" + openText
                    + " unit=" + unit.ToString("0.0"));
            };

            // Remember tray x positions, accessible tiles; returns the open set.
            Func<bool[]> snapshot = () =>
            {
                trayPrevX.Clear();
                for (int s = 0; s < board.StackCount; s++) trayPrevX[board.StackTile(s)] = slotX(s);
                var open = new bool[board.Count];
                for (int i = 0; i < board.Count; i++) open[i] = board.IsAccessible(i);
                return open;
            };
            Action<bool[]> markUncovered = before =>
            {
                for (int i = 0; i < board.Count; i++) if (!before[i] && board.IsAccessible(i)) brighten.Add(i);
            };

            // Win / loss checks after every settled change.
            afterChange = () =>
            {
                if (session != _screenSession) return;
                if (board.IsWon)
                {
                    if (finished && busy) return;
                    finished = true; busy = true;
                    SaveStore.Delete(TapMatchRefKey);
                    AnalyticsWin(id);
                    Play(Sfx.Win);
                    if (!MotionInstant && page != null)
                    {
                        var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
                        for (int k = 0; k < 3; k++) NutsFirework(page, new Vector2(180 + k * 180, 520 + (k % 2) * 90), k * .12f, random);
                    }
                    StartCoroutine(ResultAfter(session, MotionInstant ? .05f : 1.1f, () => ShowResult(true, "Level " + level + " clear!", "Every card is matched.", null, "NEXT LEVEL", next)));
                    return;
                }
                if (board.IsLost)
                {
                    busy = true;
                    Play(Sfx.Bad);
                    Action offer = () =>
                    {
                        if (session != _screenSession) return;
                        ShowLevelFailed(() =>
                        {
                            if (session != _screenSession || !board.IsLost) return;
                            var stackBefore = new Dictionary<int, Vector2>();
                            for (int s = 0; s < board.StackCount; s++) stackBefore[board.StackTile(s)] = new Vector2(slotX(s), trayCy);
                            snapshot();
                            var back = board.SaveMe();
                            foreach (int t in back) fromTray[t] = stackBefore[t];
                            busy = false; save(); render();
                        }, null, () =>
                        {
                            board.Restart(); save(); _tapMatchArrived = true; RenderReferenceTapMatch(id);
                        }, () => BackToLobby(id));
                    };
                    if (MotionInstant || page == null) { offer(); return; }
                    // APK GameOver text "Ohh, the stack is full" over a shaking tray.
                    if (trayLayer != null) UiMotion.Shake(trayLayer);
                    var note = ReviewText(page, "Ohh, the stack is full", 0, trayCy - TapMatchTrayH / 2 - 92, 720, 70, 44, Color.white);
                    note.alignment = TextAnchor.MiddleCenter; note.name = "TapMatch.StackFull"; note.raycastTarget = false;
                    var shadow = note.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, .45f); shadow.effectDistance = new Vector2(2, -3);
                    UiMotion.Pop(note, 0, .25f);
                    StartCoroutine(ResultAfter(session, 1.15f, offer));
                }
            };

            // Burst for a cleared set: APK Tile_CollectLastCard has "Light" and
            // "Dots" particle systems; drawn here as a glow flash, a star and dots.
            Action<Vector2> burst = centre =>
            {
                if (fx == null || MotionInstant) return;
                var flash = NutsFxImage(fx, Art.Glow, new Color(1, .97f, .82f, 1), centre.x, centre.y, 110, 110);
                var flashFx = flash.gameObject.AddComponent<NutsFxParticle>(); flashFx.Life = .38f; flashFx.Grow = 1.5f; flashFx.FadeIn = .03f; flashFx.FadeOut = .28f;
                var star = NutsFxStar(fx, Color.white, centre.x, centre.y, 34);
                var starFx = star.gameObject.AddComponent<NutsFxParticle>(); starFx.Life = .32f; starFx.Grow = .9f; starFx.Spin = 220; starFx.FadeOut = .22f;
                var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
                for (int k = 0; k < 12; k++)
                {
                    float angle = k * Mathf.PI * 2 / 12 + (float)random.NextDouble() * .4f, speed = 170 + (float)random.NextDouble() * 140;
                    Color tint = k % 3 == 0 ? Color.white : k % 3 == 1 ? (Color)new Color32(255, 214, 90, 255) : (Color)new Color32(255, 170, 200, 255);
                    var dot = NutsFxImage(fx, ReviewDisc(), tint, centre.x, centre.y, 11, 11);
                    var dotFx = dot.gameObject.AddComponent<NutsFxParticle>();
                    dotFx.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed; dotFx.Gravity = 260; dotFx.Life = .55f + (float)random.NextDouble() * .25f; dotFx.FadeOut = .3f;
                }
            };

            // Cleared set: the three cards slide together, squash, then pop.
            Action<List<RectTransform>, Action> popSet = (views, done) =>
            {
                if (views.Count == 0) { done(); return; }
                Vector2 middle = Vector2.zero;
                foreach (var v in views) middle += v.anchoredPosition;
                middle /= views.Count;
                var starts = new List<Vector2>();
                foreach (var v in views) starts.Add(v.anchoredPosition);
                Func<bool> alive = () => session == _screenSession && views[0] != null;
                StartCoroutine(SceTween(alive, 0, .13f, t =>
                {
                    float e = t * t * (3 - 2 * t);
                    for (int k = 0; k < views.Count; k++) if (views[k] != null) views[k].anchoredPosition = Vector2.Lerp(starts[k], middle, e * .82f);
                }, () =>
                {
                    StartCoroutine(SceTween(alive, 0, .2f, t =>
                    {
                        float sx = t < .4f ? 1 + .18f * (t / .4f) : 1.18f - 1.18f * ((t - .4f) / .6f);
                        float sy = t < .4f ? 1 - .16f * (t / .4f) : .84f - .84f * ((t - .4f) / .6f);
                        foreach (var v in views) if (v != null) v.localScale = new Vector3(Mathf.Max(0, sx), Mathf.Max(0, sy), 1);
                    }, () =>
                    {
                        burst(new Vector2(middle.x, -middle.y));
                        Play(Sfx.Pop);
                        done();
                    }));
                }));
            };

            tap = index =>
            {
                if (session != _screenSession || busy || finished || board.IsLost || !board.IsAccessible(index)) return;
                if (tutorialTile >= 0) SaveStore.SetInt("tapmatch.v2.tutorial", 1);
                var before = snapshot();
                var oldStack = board.StackTiles();
                var move = board.Tap(index);
                if (move == null) return;
                save();
                Play(Sfx.Tap);
                markUncovered(before);
                // Cards that stay in the tray shift right of the insert slot.
                var shifted = new List<int>(oldStack);
                shifted.Insert(move.Slot, index);
                trayPrevX.Clear();
                for (int s = 0; s < shifted.Count; s++) if (shifted[s] != index) trayPrevX[shifted[s]] = slotX(s);
                if (MotionInstant || page == null) { render(); afterChange(); return; }
                busy = true;
                int myVersion = version;
                Func<bool> alive = () => session == _screenSession && version == myVersion;
                for (int s = move.Slot; s < oldStack.Length; s++)
                {
                    RectTransform view;
                    if (!trayViews.TryGetValue(oldStack[s], out view) || view == null) continue;
                    var from = view.anchoredPosition; var to = from + new Vector2(TapMatchPitch, 0); var v = view;
                    StartCoroutine(SceTween(() => alive() && v != null, 0, .14f, t => v.anchoredPosition = Vector2.Lerp(from, to, 1 - (1 - t) * (1 - t)), null));
                }
                RectTransform flying;
                if (!cellViews.TryGetValue(index, out flying) || flying == null) { busy = false; render(); afterChange(); return; }
                var button = flying.GetComponent<Button>(); if (button != null) button.interactable = false;
                flying.SetParent(fx, true); flying.SetAsLastSibling();
                Vector2 start = flying.anchoredPosition, target = new Vector2(slotX(move.Slot), -trayCy);
                Vector2 startSize = flying.sizeDelta, endSize = new Vector2(TapMatchPitch - 4, (TapMatchPitch - 4) * TapMatchCardRatio);
                var card = flying;
                // Lift (scale up), then an arcing flight into the slot.
                StartCoroutine(SceTween(() => alive() && card != null, 0, .07f, t => card.localScale = Vector3.one * (1 + .12f * t), () =>
                {
                    StartCoroutine(SceTween(() => alive() && card != null, 0, .27f, t =>
                    {
                        float e = t < .5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
                        card.anchoredPosition = Vector2.Lerp(start, target, e) + new Vector2(0, Mathf.Sin(t * Mathf.PI) * 46);
                        card.sizeDelta = Vector2.Lerp(startSize, endSize, e);
                        card.localScale = Vector3.one * Mathf.Lerp(1.12f, 1, e);
                    }, () =>
                    {
                        Play(Sfx.Place);
                        if (move.ClearedIcon < 0) { busy = false; render(); afterChange(); return; }
                        var set = new List<RectTransform>();
                        foreach (int c in move.Cleared)
                        {
                            RectTransform view;
                            if (c == index) set.Add(card);
                            else if (trayViews.TryGetValue(c, out view) && view != null) set.Add(view);
                        }
                        popSet(set, () => { busy = false; render(); afterChange(); });
                    }));
                }));
            };

            undo = () =>
            {
                if (session != _screenSession || busy || finished) return;
                if (!board.CanUndo) { Toast("Nothing to undo"); return; }
                // Free uses first; then a rewarded ad (AdMob builds) or, without ads, free.
                WithRewardedAd(board.Backs <= 0, () =>
                {
                    if (busy || finished || !board.CanUndo) return;
                    if (board.Backs <= 0) { board.Backs++; Toast("Free power added"); }
                    snapshot();
                    var positions = new Dictionary<int, Vector2>();
                    for (int s = 0; s < board.StackCount; s++) positions[board.StackTile(s)] = new Vector2(slotX(s), trayCy);
                    int tile = board.Undo();
                    if (tile < 0) return;
                    board.Backs--;
                    fromTray[tile] = positions[tile];
                    save(); Play(Sfx.Flip);
                    render(); afterChange();
                });
            };

            solve = () =>
            {
                if (session != _screenSession || busy || finished || !board.CanSolve) return;
                // Free uses first; then a rewarded ad (AdMob builds) or, without ads, free.
                WithRewardedAd(board.Solves <= 0, () =>
                {
                    if (busy || finished || !board.CanSolve) return;
                    if (board.Solves <= 0) { board.Solves++; Toast("Free power added"); }
                    var before = snapshot();
                    var move = board.Solve();
                    if (move == null) { Toast("No set to complete"); return; }
                    board.Solves--;
                    AnalyticsHint(id);
                    save(); Play(Sfx.Good);
                    markUncovered(before);
                    if (MotionInstant || page == null) { render(); afterChange(); return; }
                    busy = true;
                    int myVersion = version;
                    Func<bool> alive = () => session == _screenSession && version == myVersion;
                    var views = new List<RectTransform>();
                    foreach (int c in move.Cleared)
                    {
                        RectTransform view;
                        if (!cellViews.TryGetValue(c, out view) && !trayViews.TryGetValue(c, out view)) continue;
                        if (view == null) continue;
                        view.SetParent(fx, true); view.SetAsLastSibling();
                        views.Add(view);
                    }
                    // The set gathers above the tray, then pops.
                    var starts = new List<Vector2>(); var sizes = new List<Vector2>();
                    foreach (var v in views) { starts.Add(v.anchoredPosition); sizes.Add(v.sizeDelta); }
                    Vector2 meet = new Vector2(360, -(trayCy - TapMatchTrayH / 2 - 70));
                    Vector2 small = new Vector2(TapMatchPitch - 4, (TapMatchPitch - 4) * TapMatchCardRatio);
                    StartCoroutine(SceTween(() => alive() && views.Count > 0 && views[0] != null, 0, .3f, t =>
                    {
                        float e = t < .5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
                        for (int k = 0; k < views.Count; k++)
                        {
                            if (views[k] == null) continue;
                            views[k].anchoredPosition = Vector2.Lerp(starts[k], meet + new Vector2((k - 1) * TapMatchPitch, 0), e);
                            views[k].sizeDelta = Vector2.Lerp(sizes[k], small, e);
                        }
                    }, () => popSet(views, () => { busy = false; render(); afterChange(); })));
                });
            };

            shuffle = () =>
            {
                if (session != _screenSession || busy || finished || !board.CanShuffle) return;
                // Free uses first; then a rewarded ad (AdMob builds) or, without ads, free.
                WithRewardedAd(board.Shuffles <= 0, () =>
                {
                    if (busy || finished || !board.CanShuffle) return;
                    if (board.Shuffles <= 0) { board.Shuffles++; Toast("Free power added"); }
                    if (!board.Shuffle(Environment.TickCount)) { Toast("Nothing to shuffle"); return; }
                    board.Shuffles--;
                    save(); Play(Sfx.Flip);
                    shuffled = true;
                    render(); afterChange();
                });
            };

            render();
            afterChange();
        }

        // One card: APK drop shadow (offset .1 tile right/down) under the card sprite.
        private static Image TapMatchCard(RectTransform parent, int icon, Color tint)
        {
            var shadowSprite = Art.ReferenceIcon("B2_TapTileShadow");
            if (shadowSprite != null)
            {
                var shadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shadow.transform.SetParent(parent, false); shadow.sprite = shadowSprite; shadow.raycastTarget = false;
                var r = shadow.rectTransform; r.anchorMin = new Vector2(.1f, -.09f); r.anchorMax = new Vector2(1.1f, .91f); r.offsetMin = r.offsetMax = Vector2.zero;
            }
            var card = new GameObject("Card." + icon, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            card.transform.SetParent(parent, false); card.raycastTarget = false; card.color = tint;
            var sprite = TapMatchCardSprite(icon);
            if (sprite != null) card.sprite = sprite;
            else { card.sprite = LauncherRounded(); card.type = Image.Type.Sliced; }
            Stretch(card.rectTransform);
            if (sprite == null)
            {
                // Missing art: plain card with the card number.
                var label = new GameObject("Number", typeof(RectTransform), typeof(CrispText)).GetComponent<Text>();
                label.transform.SetParent(card.transform, false); label.text = icon.ToString(); label.alignment = TextAnchor.MiddleCenter;
                label.color = new Color32(66, 73, 82, 255); label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.fontSize = 28; label.raycastTarget = false;
                Stretch(label.rectTransform);
            }
            return card;
        }
    }
}
