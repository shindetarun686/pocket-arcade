using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Word Finder (75_WORDFINDER) reference screen. Gameplay follows the APK
    // data (UIReview/apk-ui-analysis-20261130/75_WORDFINDER.md); the word
    // list, levels, drawing, colours of the page and all wording are ours.
    // [D] crossword grid on top (900 u square in a 1080 u canvas -> 600 px),
    //   letter circle below (circleRadius 170 u -> keys on a 113 px ring,
    //   circle image 530 u), guess text above the circle, Reshuffle power
    //   button left / Hint power button right with a count; swipe across the
    //   letters (touchDistanceLeniency 1); tile states: empty, revealed by a
    //   hint (white, letter #FF5F57), found (#76CA3E, letter #424952); key
    //   highlight #FFBF2F; timings guessBulgeTime 0.15 s + pause 0.03 s,
    //   shake 2 x 12 u x 0.05 s, letterShuffleTime 0.3 s, correct letters
    //   0.15 s apart, start hints staggered 0.2 s after 0.2 s.
    // [I] page colours, the wheel disc drawing, line style, flight curve,
    //   toasts, words-found chip. UI/UX Pro Max: 92 px keys (>= 44 pt),
    //   tap-to-spell fallback with a submit bubble besides swiping (drag is
    //   not the only input), states by fill + letter colour + motion, short
    //   motion that is skipped under MotionInstant.
    public sealed partial class PocketArcadeApp
    {
        private WordFinderRefGame _wordFinderRef;
        private const string WordFinderRefKey = "wordfinder.ref.v1.";
        private static readonly Color WordFinderPage = new Color32(15, 62, 74, 255);        // camera light colour #935B98 [D DarkModeToggler]
        private static readonly Color WordFinderCircle = new Color32(243, 236, 222, 255);     // CircleImage #CE8AAA [D]
        private static readonly Color WordFinderCircleRim = new Color32(206, 196, 182, 255);  // CircleImage (1) #CE8AAAC9 [D]
        private static readonly Color WordFinderPower = new Color32(47, 166, 160, 255);      // power button Pink #DE669E [D]
        private static readonly Color WordFinderPlum = new Color32(20, 108, 112, 255);        // GameInfo gameColor #935B97 [F]
        private static readonly Color WordFinderInk = new Color32(36, 26, 38, 255);           // lightScheme text #433A4D [D]
        private static readonly Color WordFinderGold = new Color32(122, 31, 61, 255);        // highlighted fill #FFBF2F [D]
        private static readonly Color WordFinderGreen = new Color32(92, 168, 138, 255);       // filledState #76CA3E [D]
        private static readonly Color WordFinderDark = new Color32(36, 26, 38, 255);          // #424952 [D]
        private static readonly Color WordFinderHintInk = new Color32(122, 31, 61, 255);      // notFilledState text #FF5F57 [D]
        private static readonly Color WordFinderEmptyTile = new Color32(248, 244, 234, 255);
        // Canvas 915 x 1931, Expand: canvas units -> page units.
        private float WordFinderUnit { get { return Mathf.Min(720f / 915f, ReviewHeight / 1931f); } }
        private const float WordFinderBulge = .15f, WordFinderBulgePause = .03f, WordFinderShakeDist = 12 * 720f / 915f,
            WordFinderShakeTime = .05f, WordFinderShuffleTime = .3f, WordFinderLetterGap = .15f;

        private void ShowReferenceWordFinder()
        {
            int session = ++_screenSession;
            const string id = "75_WORDFINDER";
            int tier = WordFinderRefGame.ClampTier(ReferenceDifficultyFor(id));
            string key = WordFinderRefKey + tier;
            if (_wordFinderRef == null || _wordFinderRef.Tier != tier)
            {
                _wordFinderRef = null;
                var saved = SaveStore.Load<WordFinderRefSave>(key);
                if (saved != null)
                    try { _wordFinderRef = WordFinderRefGame.FromSave(saved); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Word Finder save: " + error.Message); }
                catch (InvalidOperationException) { _wordFinderRef = null; }
            }
            if (_wordFinderRef == null) _wordFinderRef = new WordFinderRefGame(tier, 1, WordFinderRefGame.StartHints[tier]);
            if (_wordFinderRef.IsComplete)
                _wordFinderRef = new WordFinderRefGame(tier, _wordFinderRef.Level + 1, _wordFinderRef.HintsForNextLevel());
            var game = _wordFinderRef;
            var board = game.Board;
            Action save = () => { var s = new WordFinderRefSave(); game.WriteTo(s); SaveStore.Write(key, s); };
            save();
            var random = new System.Random(MotionInstant ? 75 : Environment.TickCount);

            float H = ReviewHeight;
            var page = WordKitPage(PaperPage, "Reference.WordFinder");
            _back = () => BackToLobby(id);
            PaperGameIconButton(page, "WordFinder.Back", "PaperBack", 8, 64, 96, 44, PaperText, () => BackToLobby(id));
            var headFigures = WordKitHeader(page, new[] { PaperT("Level", "LEVEL"), PaperT("Words", "WORDS") },
                new[] { game.Level.ToString(), game.FoundCount + " " + PaperT("of", "OF") + " " + board.Words.Count }, new[] { PaperText, PaperText }, new[] { 150f, 200f });
            // The level transition reads the figure by this name from the page.
            headFigures[0].transform.SetParent(page, true); headFigures[0].name = "Shell.Level";
            var wordsFigure = headFigures[1];

            // ---- geometry ----
            // [D] Canvas 915 x 1931 (Expand): grid 900 u square centred 292 u above the
            // middle, letter circle (530 u, rim 581 u) centred 586 u below it, keys
            // 120 u on a 170 u ring, guess pill 223 u below the middle, power
            // buttons at (+-337, -354) scaled 0.6 (218 u discs).
            float u = WordFinderUnit, mid = H / 2;
            float wheelR = 265f * u, rimR = 290.6f * u, keyRing = 170 * u, keySize = 120 * u;
            float wheelCY = mid + 586 * u;
            float bubbleY = mid + 223 * u;
            float gridSide = 900 * u, gridCY = mid - 292 * u;
            // [D] template cells of 150 u (6 x 6 in the 900 u grid), tiles scaled 0.9; larger grids shrink to fit.
            float tile = Mathf.Min(150 * u, gridSide / Mathf.Max(board.Width, board.Height));
            float gap = tile * .1f;
            float gridW = tile * board.Width, gridH = tile * board.Height;
            float gridX = 360 - gridW / 2, gridY = gridCY - gridH / 2;

            // ---- crossword ----
            WordKitFrame(page, "WordFinder.Frame", gridX - 28, gridY - 28, gridW + 56, gridH + 56, new Color32(88, 141, 190, 255), new Color32(58, 106, 152, 255), 40, 22);
            var gridLayer = new GameObject("WordFinder.Grid", typeof(RectTransform)).GetComponent<RectTransform>();
            gridLayer.SetParent(page, false); Place(gridLayer, 0, 0, 720, H);
            var tiles = new Dictionary<int, Image>(); var lips = new Dictionary<int, Image>(); var letters = new Dictionary<int, Text>();
            Func<int, Vector2> tileCentre = c => new Vector2(gridX + (c % board.Width + .5f) * tile, gridY + (c / board.Width + .5f) * tile);
            for (int c = 0; c < board.Cells.Length; c++)
            {
                if (board.Cells[c] == '\0') continue;
                var at = tileCentre(c); float s = tile - gap;
                // [D] Tile: Cerchio_1024 sliced, pixelsPerUnitMultiplier 32 -> 16 u corners on a 135 u tile.
                var lip = Panel(gridLayer, Color.Lerp(WordFinderEmptyTile, Color.black, .2f)); lip.name = "WordFinder.CellLip." + c;
                PlaceCentered(lip, at.x - s / 2, at.y - s / 2 + 5, s, s); ReviewPlate(lip, lip.GetComponent<Image>().color, s * 16f / 135f);
                lip.GetComponent<Image>().raycastTarget = false; lips[c] = lip.GetComponent<Image>();
                var cell = Panel(gridLayer, WordFinderEmptyTile); cell.name = "WordFinder.Cell." + c;
                PlaceCentered(cell, at.x - s / 2, at.y - s / 2, s, s); ReviewPlate(cell, WordFinderEmptyTile, s * 16f / 135f);
                cell.GetComponent<Image>().raycastTarget = false;
                var letter = ReviewText(cell, "", 0, 0, s, s, Mathf.RoundToInt(s * .62f), WordFinderDark);
                letter.alignment = TextAnchor.MiddleCenter; letter.raycastTarget = false;
                tiles[c] = cell.GetComponent<Image>(); letters[c] = letter;
            }
            Action<int> paintTile = c =>
            {
                Image img; if (!tiles.TryGetValue(c, out img)) return;
                bool found = false;
                for (int w = 0; w < board.Words.Count && !found; w++)
                    if (game.IsFound(w)) for (int k = 0; k < board.Words[w].Text.Length && !found; k++) found = board.Words[w].Cell(k, board.Width) == c;
                bool shown = game.IsRevealed(c);
                img.color = found ? WordFinderGreen : WordFinderEmptyTile;
                Image lipImage; if (lips.TryGetValue(c, out lipImage)) lipImage.color = Color.Lerp(img.color, Color.black, .2f);
                letters[c].text = shown ? board.Cells[c].ToString() : "";
                letters[c].color = found ? Color.white : WordFinderHintInk;
            };
            Action paintAll = () => { foreach (int c in tiles.Keys) paintTile(c); };
            paintAll();

            // ---- guess bubble (also the tap-to-spell submit button) ----
            Action submit = null;
            float pillH = 82 * u;
            var bubble = ReviewButton(page, "WordFinder.Submit", "", WordFinderGold, () => { if (submit != null) submit(); }, 360 - 97 * u, bubbleY - pillH / 2, 194 * u, pillH);
            ReviewPlate(bubble.GetComponent<RectTransform>(), WordFinderGold, pillH / 2);       // [D] BackgroundImage #FFBF2F pill
            bubble.transition = Selectable.Transition.None;
            var bubbleRect = bubble.GetComponent<RectTransform>();
            var guessText = bubble.GetComponentInChildren<Text>(); guessText.color = Color.white; guessText.fontSize = Mathf.RoundToInt(50 * u);   // [D] #424952, 50 u
            if (Art.ReferenceMenuFont != null) guessText.font = Art.ReferenceMenuFont;
            bubble.gameObject.SetActive(false);
            Vector2 bubbleHome = bubbleRect.anchoredPosition;

            // ---- letter circle ----
            var wheel = new GameObject("WordFinder.Wheel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            wheel.SetParent(page, false); PlaceCentered(wheel, 360 - wheelR, wheelCY - wheelR, wheelR * 2, wheelR * 2);
            var wheelImage = wheel.GetComponent<Image>(); wheelImage.sprite = ReviewDisc(); wheelImage.color = new Color(0, 0, 0, 0);
            var wheelShadow = Panel(wheel, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .16f)); wheelShadow.GetComponent<Image>().sprite = ReviewDisc(); wheelShadow.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(wheelShadow, wheelR - rimR, wheelR - rimR + 8, rimR * 2, rimR * 2);
            var rim = Panel(wheel, WordFinderCircleRim); rim.GetComponent<Image>().sprite = ReviewDisc(); rim.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(rim, wheelR - rimR, wheelR - rimR, rimR * 2, rimR * 2);
            var inner = Panel(wheel, WordFinderCircle); inner.GetComponent<Image>().sprite = ReviewDisc(); inner.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(inner, 0, 0, wheelR * 2, wheelR * 2);
            var goldRing = Panel(wheel, new Color32(222, 196, 140, 255)); goldRing.GetComponent<Image>().sprite = ReviewDisc(); goldRing.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(goldRing, wheelR * .07f, wheelR * .07f, wheelR * 1.86f, wheelR * 1.86f);
            var goldInner = Panel(wheel, WordFinderCircle); goldInner.GetComponent<Image>().sprite = ReviewDisc(); goldInner.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(goldInner, wheelR * .07f + 3, wheelR * .07f + 3, wheelR * 1.86f - 6, wheelR * 1.86f - 6);
            var lineLayer = new GameObject("WordFinder.Lines", typeof(RectTransform)).GetComponent<RectTransform>();
            lineLayer.SetParent(wheel, false); Stretch(lineLayer);
            int n = board.Letters.Length;
            var keyRects = new RectTransform[n]; var keyFills = new Image[n]; var keyTexts = new Text[n];
            Func<int, Vector2> slotLocal = slot =>
            {
                float a = Mathf.PI / 2 - slot * Mathf.PI * 2 / n;     // first letter at the top, clockwise
                return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * keyRing;
            };
            var chain = new List<int>();
            Action refreshKeys = null, refreshGuess = null, refreshLines = null;
            Action<int> tapKey = null;
            for (int slot = 0; slot < n; slot++)
            {
                int at = slot;
                var b = ReviewButton(wheel, "WordFinder.Key." + slot, "", new Color(1, 1, 1, 0), () => { if (tapKey != null) tapKey(at); }, 0, 0, keySize, keySize);
                b.transition = Selectable.Transition.None; b.image.raycastTarget = false; b.image.sprite = ReviewDisc(); b.image.type = Image.Type.Simple; GrapeDrop(b, 4);
                var r = b.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                r.anchoredPosition = slotLocal(slot); r.sizeDelta = new Vector2(keySize, keySize);
                var label = b.GetComponentInChildren<Text>(); label.fontSize = Mathf.RoundToInt(80 * u); label.color = WordFinderInk;   // [D] key letter 80 u
                if (Art.ReferenceMenuFont != null) label.font = Art.ReferenceMenuFont;
                keyRects[slot] = r; keyFills[slot] = b.image; keyTexts[slot] = label;
            }
            refreshKeys = () =>
            {
                for (int s = 0; s < n; s++)
                {
                    bool on = chain.Contains(s);
                    keyFills[s].color = on ? WordFinderGold : new Color32(252, 249, 243, 255);
                    keyTexts[s].text = game.WheelLetter(s).ToString();
                    keyTexts[s].color = on ? Color.white : WordFinderInk;
                }
            };
            Vector2? finger = null;
            refreshLines = () =>
            {
                for (int i = lineLayer.childCount - 1; i >= 0; i--) Destroy(lineLayer.GetChild(i).gameObject);
                var points = new List<Vector2>(); foreach (int s in chain) points.Add(keyRects[s].anchoredPosition);
                if (finger.HasValue && points.Count > 0) points.Add(finger.Value);
                for (int i = 0; i + 1 < points.Count; i++)
                {
                    Vector2 a = points[i], b = points[i + 1], d = b - a;
                    // [D] UILineRenderer #FFBF2F, thickness 18 u.
                    float thick = 18 * u;
                    if (d.sqrMagnitude < .01f) continue;
                    var seg = Panel(lineLayer, WordFinderGold); seg.GetComponent<Image>().raycastTarget = false;
                    ReviewPlate(seg, WordFinderGold, thick / 2);
                    seg.anchorMin = seg.anchorMax = new Vector2(.5f, .5f); seg.pivot = new Vector2(0, .5f);
                    seg.anchoredPosition = a - d.normalized * thick / 2; seg.sizeDelta = new Vector2(d.magnitude + thick, thick);
                    seg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
            };
            refreshGuess = () =>
            {
                string word = game.Spell(chain);
                bubble.gameObject.SetActive(word.Length > 0);
                guessText.text = word;
                // [D] guessTextExtraWidth 34 u on each side of the text.
                float width = Mathf.Max(pillH * 1.4f, guessText.preferredWidth + 34 * u * 2);
                bubbleRect.sizeDelta = new Vector2(width, pillH);
                bubbleRect.anchoredPosition = new Vector2(360 - width / 2, bubbleHome.y);
            };

            // ---- power buttons ----
            WordKitToolView hint = null;
            bool busy = false;
            Func<string> state = () => "tier=" + tier + " level=" + game.Level + " letters=" + board.Letters + " wheel=" + game.Spell(new List<int>(WordFinderRange(n)))
                + " found=" + game.FoundCount + "/" + board.Words.Count + " hints=" + game.Hints + " grid=" + board.Width + "x" + board.Height + " guess=" + game.Spell(chain);
            Action refreshProgress = () =>
            {
                if (wordsFigure != null) wordsFigure.text = game.FoundCount + " " + PaperT("of", "OF") + " " + board.Words.Count;
                if (hint != null) { hint.SetActive(game.Hints > 0 && !game.IsComplete); if (hint.Count != null) hint.Count.text = game.Hints.ToString(); }
            };
            float powerSize = 218 * .6f * u, powerY = mid + 354 * u;
            WordKitTool(page, "WordFinder.Shuffle", "Reshuffle", PaperT("Shuffle", "RESHUFFLE"), 360 - 337 * u - 52, powerY - 52, 104, () =>
            {
                if (session != _screenSession || busy || game.IsComplete) return;
                var from = new Vector2[n]; for (int s = 0; s < n; s++) from[s] = keyRects[s].anchoredPosition;
                var before = game.Wheel;
                game.Shuffle(random); save();
                var after = game.Wheel;
                chain.Clear(); finger = null; refreshLines(); refreshGuess();
                // Each letter travels from its old slot to its new one.
                var start = new Vector2[n];
                for (int s = 0; s < n; s++) { int old = Array.IndexOf(before, after[s]); start[s] = from[old]; }
                refreshKeys();
                Play(Sfx.Flip);
                VersusAnimate(session, 0, WordFinderShuffleTime, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    for (int s = 0; s < n; s++) if (keyRects[s] != null) keyRects[s].anchoredPosition = Vector2.Lerp(start[s], slotLocal(s), e);
                }, null);
                Debug.Log("ReferenceWordFinder shuffle " + state());
            });
            Action finishLevel = null, hintTap = null;
            hint = WordKitTool(page, "WordFinder.Hint", "Hint", PaperT("Hint", "HINT"), 360 + 337 * u - 52, powerY - 52, 104, () => { if (hintTap != null) hintTap(); }, game.Hints);
            hintTap = () =>
            {
                if (session != _screenSession || busy) return;
                int cell; List<int> completed;
                if (!game.UseHint(out cell, out completed)) { if (!MotionInstant) UiMotion.Shake(hint.Button); return; }
                AnalyticsHint(id);
                save(); paintAll(); refreshProgress();
                Image img; if (tiles.TryGetValue(cell, out img) && !MotionInstant) UiMotion.Pop(img, 0, .22f);
                Play(Sfx.Pop);
                Debug.Log("ReferenceWordFinder hint cell=" + cell + " autoFound=" + completed.Count + " " + state());
                if (game.IsComplete) finishLevel();
            };

            // ---- word handling ----
            Action<string, string> toast = (text, word) => ShellToast(page, text, word, 1.2f);
            Action<int> flyWord = wordIndex =>
            {
                var w = board.Words[wordIndex];
                for (int k = 0; k < w.Text.Length; k++)
                {
                    int cell = w.Cell(k, board.Width); float delay = k * WordFinderLetterGap;
                    if (MotionInstant) { paintTile(cell); continue; }
                    float step = guessText.preferredWidth / Mathf.Max(1, w.Text.Length);
                    Vector2 from = new Vector2(bubbleRect.anchoredPosition.x + bubbleRect.sizeDelta.x / 2 - (w.Text.Length - 1) * step / 2 + k * step, bubbleRect.anchoredPosition.y - pillH / 2);
                    Vector2 to = tileCentre(cell); to.y = -to.y;
                    var flyer = ReviewText(page, w.Text[k].ToString(), 0, 0, 60, 60, Mathf.RoundToInt(50 * u), WordFinderDark);
                    flyer.alignment = TextAnchor.MiddleCenter; flyer.rectTransform.anchorMin = flyer.rectTransform.anchorMax = new Vector2(0, 1);
                    flyer.rectTransform.pivot = new Vector2(.5f, .5f); flyer.rectTransform.anchoredPosition = from; flyer.gameObject.SetActive(false);
                    int c2 = cell; var f2 = flyer;
                    VersusAnimate(session, delay, .32f, t =>
                    {
                        if (f2 == null) return;
                        f2.gameObject.SetActive(true);
                        float e = t * t * (3 - 2 * t);
                        f2.rectTransform.anchoredPosition = Vector2.Lerp(from, to, e) + new Vector2(0, Mathf.Sin(t * Mathf.PI) * 70);
                        f2.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, tile / 60f, e);
                    }, () =>
                    {
                        if (f2 != null) Destroy(f2.gameObject);
                        paintTile(c2);
                        Image img; if (tiles.TryGetValue(c2, out img) && img != null) { UiMotion.Pop(img, 0, .2f); WordFinderBurst(gridLayer, tileCentre(c2), WordFinderGreen, 5, tile); }
                    });
                }
            };
            Action<string> shakeBubble = word =>
            {
                if (MotionInstant) { bubble.gameObject.SetActive(false); return; }
                Vector2 home = bubbleRect.anchoredPosition;
                float total = WordFinderShakeTime * 2 * 2;   // numShakes 2, out and back
                VersusAnimate(session, 0, total, t =>
                {
                    if (bubbleRect == null) return;
                    bubbleRect.anchoredPosition = home + new Vector2(Mathf.Sin(t * Mathf.PI * 4) * WordFinderShakeDist, 0);
                }, () => VersusAnimate(session, .12f, .15f, t => { if (bubble != null) bubble.image.color = new Color(WordFinderGold.r, WordFinderGold.g, WordFinderGold.b, 1 - t); },
                    () => { if (bubble != null) { bubble.gameObject.SetActive(false); bubble.image.color = WordFinderGold; bubbleRect.anchoredPosition = home; } }));
            };
            submit = () =>
            {
                if (session != _screenSession || busy || chain.Count == 0) return;
                string word = game.Spell(chain);
                int index; int result = game.Submit(word, out index);
                chain.Clear(); finger = null; refreshKeys(); refreshLines();
                Debug.Log("ReferenceWordFinder submit=" + word + " result=" + (result == WordFinderRefGame.NewWord ? "found" : result == WordFinderRefGame.Repeated ? "repeat" : result == WordFinderRefGame.TooShort ? "short" : "wrong") + " " + state());
                if (result == WordFinderRefGame.NewWord)
                {
                    save(); refreshProgress(); Play(Sfx.Good);
                    if (!MotionInstant)
                        VersusAnimate(session, 0, WordFinderBulge, t => { if (bubbleRect != null) bubbleRect.localScale = Vector3.one * (1 + .18f * Mathf.Sin(t * Mathf.PI)); },
                            () => VersusAfter(session, WordFinderBulgePause, () => { if (bubble != null) { bubbleRect.localScale = Vector3.one; bubble.gameObject.SetActive(false); } }));
                    else bubble.gameObject.SetActive(false);
                    flyWord(index);
                    if (game.IsComplete) finishLevel();
                }
                else if (result == WordFinderRefGame.Repeated)
                {
                    Play(Sfx.Tap); bubble.gameObject.SetActive(false);
                    var w = board.Words[index];
                    for (int k = 0; k < w.Text.Length; k++) { Image img; if (tiles.TryGetValue(w.Cell(k, board.Width), out img) && !MotionInstant) UiMotion.Pulse(img, k * .05f); }
                    toast("You already found " + word, word);
                }
                else { Play(Sfx.Bad); shakeBubble(word); }
            };

            tapKey = slot =>
            {
                if (session != _screenSession || busy || game.IsComplete) return;
                int at = chain.IndexOf(slot);
                if (at >= 0) { if (at == chain.Count - 1) chain.RemoveAt(at); else return; }
                else { chain.Add(slot); if (!MotionInstant) UiMotion.Pop(keyRects[slot], 0, .15f); Play(Sfx.Tap); }
                refreshKeys(); refreshLines(); refreshGuess();
            };

            // Swipe input across the circle [D]; a press without a swipe starts tap-to-spell.
            var input = UiMotion.Ensure<VersusPointerInput>(wheel.gameObject);
            bool dragging = false, moved = false;
            Func<Vector2, int> keyAt = p =>
            {
                for (int s = 0; s < n; s++) if ((keyRects[s].anchoredPosition - p).magnitude <= keySize * .5f * 1.0f) return s;
                return -1;
            };
            input.Pressed = p =>
            {
                if (session != _screenSession || busy || game.IsComplete) return;
                int k = keyAt(p);
                if (k < 0) { if (chain.Count > 0) { chain.Clear(); refreshKeys(); refreshLines(); refreshGuess(); } return; }
                if (chain.Count == 0) { dragging = true; moved = false; chain.Add(k); if (!MotionInstant) UiMotion.Pop(keyRects[k], 0, .15f); Play(Sfx.Tap); finger = p; refreshKeys(); refreshLines(); refreshGuess(); }
                else tapKey(k);
            };
            input.Dragged = p =>
            {
                if (!dragging || session != _screenSession) return;
                finger = p;
                int k = keyAt(p);
                if (k >= 0)
                {
                    if (!chain.Contains(k)) { chain.Add(k); moved = true; if (!MotionInstant) UiMotion.Pop(keyRects[k], 0, .15f); Play(Sfx.Tap); refreshKeys(); refreshGuess(); }
                    else if (chain.Count >= 2 && chain[chain.Count - 2] == k) { chain.RemoveAt(chain.Count - 1); moved = true; refreshKeys(); refreshGuess(); }
                }
                refreshLines();
            };
            input.Released = p =>
            {
                if (!dragging) return;
                dragging = false; finger = null;
                if (moved || chain.Count >= 2) submit(); else refreshLines();
            };

            finishLevel = () =>
            {
                busy = true; refreshProgress();
                int finished = game.Level;
                AnalyticsWin(id);
                Debug.Log("ReferenceWordFinder complete " + state());
                Action next = () =>
                {
                    _wordFinderRef = new WordFinderRefGame(tier, finished + 1, game.HintsForNextLevel());
                    var s = new WordFinderRefSave(); _wordFinderRef.WriteTo(s); SaveStore.Write(key, s);
                    ShowReferenceWordFinder();
                };
                float wait = MotionInstant ? 0 : .45f + board.Letters.Length * WordFinderLetterGap + .4f;
                VersusAfter(session, wait, () =>
                {
                    if (session != _screenSession) return;
                    Play(Sfx.Win);
                    ShowResult(true, "Level " + finished + " complete!", "Every word is in the crossword.",
                        new[] { new Stat("Words", board.Words.Count.ToString()), new Stat("Hints left", game.HintsForNextLevel().ToString()) }, "NEXT LEVEL", next);
                });
            };

            refreshKeys(); refreshGuess(); refreshProgress();
            // [D] start letters appear one by one (0.2 s stagger after 0.2 s).
            if (!MotionInstant)
            {
                int k = 0;
                foreach (int c in tiles.Keys)
                {
                    if (!game.IsRevealed(c)) continue;
                    Image img = tiles[c]; if (img != null) UiMotion.Pop(img, .2f + .2f * k++, .2f);
                }
            }
            Debug.Log("ReferenceWordFinder enter " + state());
        }

        private static int[] WordFinderRange(int count) { var r = new int[count]; for (int i = 0; i < count; i++) r[i] = i; return r; }
    
        // Small spark burst (independent effect; page units, y down).
        private void WordFinderBurst(RectTransform layer, Vector2 at, Color tint, int count, float cell)
        {
            if (MotionInstant || layer == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2 / count + UnityEngine.Random.value * .4f;
                var star = NutsFxStar(layer, i % 3 == 0 ? Color.white : tint, at.x, at.y, cell * (.14f + UnityEngine.Random.value * .1f));
                var fx = star.gameObject.AddComponent<NutsFxParticle>();
                float speed = cell * (2.2f + UnityEngine.Random.value * 1.6f);
                fx.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                fx.Gravity = cell * 3; fx.Spin = (i % 2 == 0 ? 1 : -1) * 220; fx.Life = .45f; fx.FadeIn = .03f; fx.FadeOut = .25f;
            }
        }
    }
}
