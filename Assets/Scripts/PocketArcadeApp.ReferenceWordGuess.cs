using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Word Guess presentation following the original APK prefab 74_WORDLE
    // (UIReview/apk-ui-analysis-20261124/74_WORDLE.md; no recording exists):
    // cream page #FFECCE, streak pills and a language flag in the header,
    // six rows of five tiles on every tier (prefab Board has 6 rows, tutorial
    // "SIX attempts"), a three-row keyboard with DEL, the wide SUBMIT button
    // (light scheme: grey until five letters, green when valid, red when not
    // a word) with the pink Hint power button to its right, the red "Invalid
    // Word" notice and the "The correct answer is:" failure screen. Tile and
    // key colours are the prefab lightScheme. Tiers differ by the APK
    // startHints (4 / 2 / 0 absent letters greyed on the keyboard at the
    // start: semantics inferred). Hints are a persistent pool (APK
    // startNumHints 1, extraHintEveryInitial 5 growing to 8); at 0 the video
    // badge shows: a rewarded ad in AdMob builds, granted directly where there
    // are no ads. Rules, word list and saves
    // are the existing WordGuessGame (wordguess.v1); geometry is in 720-wide
    // units and otherwise independently laid out (no recording).
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color WordPage = new Color32(239, 233, 255, 255);     // APK camera #FFECCE
        private static readonly Color WordPill = new Color32(107, 63, 176, 255);        // independent (dark pill on a cream page)
        private static readonly Color WordRefGreen = new Color32(47, 190, 122, 255);   // APK tutorial #32B744
        private static readonly Color WordRefYellow = new Color32(245, 178, 46, 255); // APK tutorial #FFBF2F
        private static readonly Color WordRefGray = new Color32(106, 90, 140, 255);     // APK tutorial #565758
        private static readonly Color WordKeyInk = new Color32(58, 32, 102, 255);      // APK key text #424952
        private static readonly Color WordInvalid = new Color32(229, 53, 55, 255);    // APK #E53537
        private static readonly Color WordTileOutline = new Color32(201, 184, 240, 255); // APK emptyState outline #F8E8D1
        private static readonly Color WordTyped = new Color32(230, 220, 255, 255);     // APK occupiedState fill #F1D7B7
        private static readonly Color WordTypedOutline = new Color32(106, 90, 140, 255); // APK occupiedState outline #565758
        private static readonly Color WordKeyFill = new Color32(255, 255, 255, 255);   // APK key image / emptyState #F1D7B9
        private static readonly Color WordAbsentKeyInk = new Color32(207, 196, 234, 255); // APK incorrectState keyboard text #A9AEB4
        private static readonly Color WordTeal = new Color32(54, 199, 181, 255);
        // APK SubmitButton lightModeScheme.
        private static readonly Color WordSubmitReady = new Color32(47, 190, 122, 255);  // #76CA3E
        private static readonly Color WordSubmitWait = new Color32(185, 172, 220, 255);  // #AEB4BC
        private static readonly Color WordSubmitWaitInk = new Color32(238, 238, 238, 255); // #EEEEEE
        private static readonly Color WordSubmitInvalid = new Color32(255, 95, 87, 255); // #FF5F57
        // APK Wordle settings: startHints per tier (tiers 3-4 independent).
        private static readonly int[] WordStartHints = { 4, 2, 0, 0, 0 };

        // Letters not in the target, greyed at the start (deterministic from the seed).
        private static string WordStartAbsent(WordGuessGame game, int tier)
        {
            var pool = new System.Collections.Generic.List<char>();
            for (char c = 'A'; c <= 'Z'; c++) if (game.Target.IndexOf(c) < 0) pool.Add(c);
            var random = new System.Random(game.Seed ^ 0x77A1);
            string picked = "";
            for (int i = 0; i < WordStartHints[Mathf.Clamp(tier, 0, 4)] && pool.Count > 0; i++)
            { int k = random.Next(pool.Count); picked += pool[k]; pool.RemoveAt(k); }
            return picked;
        }

        private void ShowReferenceWordGuess()
        {
            int session = ++_screenSession;
            const string id = "74_WORDLE";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            const int guessLimit = WordGuessGame.MaxGuesses; // six on every tier (APK)
            if (_wordGuess == null || _wordGuess.GuessLimit != guessLimit)
            {
                var saved = SaveStore.Load<WordGuessSave>("wordguess.v1");
                _wordGuess = new WordGuessGame(saved != null && saved.version == 1 ? saved.seed : Environment.TickCount, guessLimit);
                _wordHintMask = saved != null ? saved.hintMask : 0;
                if (saved != null && saved.version == 1)
                    try { _wordGuess.Restore(saved.guesses); }
                    catch (ArgumentException) { _wordGuess = new WordGuessGame(Environment.TickCount, guessLimit); _wordHintMask = 0; }
            }
            // A finished game was already counted when it ended.
            if (_wordGuess.IsOver) { _wordGuess = new WordGuessGame(Environment.TickCount, guessLimit); _wordHintMask = 0; }
            var game = _wordGuess;
            Action save = () => SaveStore.Write("wordguess.v1", new WordGuessSave { seed = game.Seed, guesses = game.Guesses, hintMask = _wordHintMask });
            Action newGame = () => { _wordGuess = new WordGuessGame(Environment.TickCount, guessLimit); _wordHintMask = 0; SaveStore.Write("wordguess.v1", new WordGuessSave { seed = _wordGuess.Seed, guesses = _wordGuess.Guesses, hintMask = 0 }); };
            Action fresh = () => { newGame(); ShowReferenceWordGuess(); };
            string startAbsent = WordStartAbsent(game, tier);
            // Persistent hint pool; +1 after every N solved words, N 5 growing to 8.
            Func<int> hintPool = () => Mathf.Max(0, SaveStore.GetInt("wordguess.hints", 1));

            string entry = "";
            int revealRow = -1; bool shakeRow = false, invalid = false, finished = false, popLast = false;
            Action render = null;
            Action<char> type = null; Action erase = null, submit = null, hint = null;

            render = () =>
            {
                if (session != _screenSession) return;
                var page = ReviewPage(WordPage, "Reference.WordGuess");
                _back = () => BackToLobby(id);
                float H = ReviewHeight;

                // ---- Header: Back, streak pills, language flag (hasLanguage) ----
                ReviewCircle(page, "WordGuess.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                int streak = Streak(id), best = Mathf.Max(streak, Mathf.Max(0, Best(id + ".streak")));
                var pills = ShellModeHeader(page, "CURRENT STREAK", streak.ToString(), "ALL TIME", best.ToString(), WordPill, WordTeal);
                foreach (var label in pills[1].transform.parent.GetComponentsInChildren<Text>())
                    if (label.text == "ALL TIME") label.color = WordTeal;
                ReviewCircle(page, "WordGuess.Language", "ref:Flag_UK", null, 606, 112, 96, Color.white, Color.white,
                    () => Toast("Offline word list: English"));

                // ---- Vertical layout from the bottom (APK Submit 430 x 80 at 257 above the bottom) ----
                float submitCy = H - Mathf.Clamp(H * .16f, 140, 257);
                const float keyH = 86, keyGap = 12;
                float kbTop = submitCy - 70 - (3 * keyH + 2 * keyGap);
                float invalidY = kbTop - 56;
                int rows = game.GuessLimit;
                float boardTop = 248, boardSpace = invalidY - 8 - boardTop;
                float tile = Mathf.Min(100, (boardSpace - (rows - 1) * 10) / rows);
                float boardW = tile * 5 + 40, boardH = tile * rows + (rows - 1) * 10;
                float boardX = (720 - boardW) / 2, boardY = boardTop + Mathf.Max(0, (boardSpace - boardH) / 2);

                // ---- Tiles ----
                var guesses = game.Guesses;
                var keyState = new int[26]; for (int k = 0; k < 26; k++) keyState[k] = -1;
                foreach (char absent in startAbsent) keyState[absent - 'A'] = 0;
                var boardRect = new GameObject("WordGuess.Board", typeof(RectTransform)).GetComponent<RectTransform>();
                boardRect.SetParent(page, false); Place(boardRect, boardX, boardY, boardW, boardH);
                for (int row = 0; row < rows; row++)
                {
                    string word = row < guesses.Length ? guesses[row] : row == guesses.Length ? entry : "";
                    var feedback = row < guesses.Length ? WordGuessGame.Feedback(game.Target, word) : null;
                    for (int col = 0; col < 5; col++)
                    {
                        int state = feedback == null ? -1 : feedback[col];
                        bool typed = feedback == null && col < word.Length;
                        bool hinted = row == guesses.Length && !game.IsOver && (_wordHintMask & (1 << col)) != 0 && col >= word.Length;
                        Color fill = state == 2 ? WordRefGreen : state == 1 ? WordRefYellow : state == 0 ? WordRefGray : typed ? WordTyped : Color.white;
                        Color edge = state >= 0 ? fill : typed ? WordTypedOutline : WordTileOutline;
                        var cell = Panel(boardRect, edge); cell.name = "WordGuess.Cell." + (row * 5 + col);
                        cell.GetComponent<Image>().raycastTarget = false;
                        PlaceCentered(cell, col * (tile + 10), row * (tile + 10), tile, tile); ReviewPlate(cell, edge, tile * .12f);
                        var face = Panel(cell, fill); face.GetComponent<Image>().raycastTarget = false;
                        Place(face, 3, 3, tile - 6, tile - 6); ReviewPlate(face, fill, tile * .12f - 3);
                        GrapeGem(cell, tile * .12f, 5);
                        string shown = col < word.Length ? word[col].ToString() : hinted ? game.Target[col].ToString() : "";
                        if (shown.Length > 0)
                        {
                            Color ink = state >= 0 ? Color.white : hinted ? new Color(WordKeyInk.r, WordKeyInk.g, WordKeyInk.b, .35f) : WordKeyInk;
                            var letter = ReviewText(cell, shown, 0, 2, tile, tile, Mathf.RoundToInt(tile * .6f), ink);
                            letter.alignment = TextAnchor.MiddleCenter;
                        }
                        if (feedback != null) keyState[word[col] - 'A'] = Math.Max(keyState[word[col] - 'A'], state);
                        if (MotionInstant) continue;
                        if (row == revealRow)
                        {
                            // APK showIfCorrectStaggering 0.21. Fixed 2026-11-27: the tile
                            // keeps its typed look until its own flip (UiMotion.Flip collapsed
                            // every tile at once and showed the result colours early), and
                            // the win hop starts from rest (UiMotion.Bounce lifted the row
                            // by 0.4 tile during its delay).
                            StartCoroutine(WordFlipReveal(cell, word[col].ToString(), tile, col * .21f, .25f, game.IsWon ? .85f + col * .09f : -1, session));
                        }
                        else if (row == guesses.Length && shakeRow) UiMotion.Shake(cell);
                        else if (row == guesses.Length && popLast && col == word.Length - 1) UiMotion.Pop(cell, 0, .12f);
                    }
                }

                // ---- "Invalid Word" (APK Canvas/InvalidWord, red, hidden by default) ----
                if (invalid)
                {
                    var notice = ReviewText(page, "Invalid Word", 60, invalidY, 600, 48, 36, WordInvalid);
                    notice.alignment = TextAnchor.MiddleCenter; notice.name = "WordGuess.InvalidWord";
                    var group = UiMotion.Ensure<CanvasGroup>(notice.gameObject);
                    if (!MotionInstant) { UiMotion.Pop(notice, 0, .18f); StartCoroutine(ShellFadeAway(group, 1.2f, .3f)); }
                }

                // ---- Keyboard: three rows, DEL key at the end of row 3 ----
                string[] keyRows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
                float keyW = (720 - 28 - 9 * 7) / 10f;
                for (int r = 0; r < 3; r++)
                {
                    int count = keyRows[r].Length;
                    float rowW = count * keyW + (count - 1) * 7 + (r == 2 ? 7 + keyW * 1.5f : 0);
                    float x = (720 - rowW) / 2, y = kbTop + r * (keyH + keyGap);
                    for (int k = 0; k < count; k++)
                    {
                        char letter = keyRows[r][k];
                        int s = keyState[letter - 'A'];
                        Color fill = s == 2 ? WordRefGreen : s == 1 ? WordRefYellow : s == 0 ? WordRefGray : WordKeyFill;
                        var key = ReviewButton(page, "WordKey_" + letter, "", fill, () => type(letter), x + k * (keyW + 7), y, keyW, keyH);
                        ReviewPlate(key.GetComponent<RectTransform>(), fill, 12);
                        GrapeDrop(key, 5);
                        var text = ReviewText(key.transform, letter.ToString(), 0, 1, keyW, keyH, 40, s == 0 ? WordAbsentKeyInk : s > 0 ? Color.white : WordKeyInk);
                        text.alignment = TextAnchor.MiddleCenter;
                    }
                    if (r == 2)
                    {
                        float dx = x + count * (keyW + 7);
                        var del = ReviewButton(page, "WordKey_DEL", "", WordKeyFill, () => erase(), dx, y, keyW * 1.5f, keyH);
                        ReviewPlate(del.GetComponent<RectTransform>(), WordKeyFill, 12);
                        var arrow = Glyph(del.transform, "arrow0", WordKeyInk, keyW * .75f - 22, keyH / 2 - 22, 44, 44); arrow.Weight = 6; arrow.raycastTarget = false;
                    }
                }

                // ---- Submit (APK 430 x 80 at x -34 from centre) and pink Hint (x +250) ----
                bool fullRow = !game.IsOver && entry.Length == 5, validRow = fullRow && ArcadeWords.Contains(entry);
                Color submitFill = !fullRow ? WordSubmitWait : validRow ? WordSubmitReady : WordSubmitInvalid;
                var lip = Panel(page, Color.Lerp(submitFill, Color.black, .16f)); Place(lip, 111, submitCy - 40 + 5, 430, 80); ReviewPlate(lip, lip.GetComponent<Image>().color, 20);
                lip.GetComponent<Image>().raycastTarget = false;
                var submitButton = ReviewButton(page, "WordEnter", "", submitFill, () => submit(), 111, submitCy - 40, 430, 75);
                ReviewPlate(submitButton.GetComponent<RectTransform>(), submitFill, 20);
                var submitText = ReviewText(submitButton.transform, Loc.T("SUBMIT"), 0, 0, 430, 75, 40, fullRow ? Color.white : WordSubmitWaitInk);
                submitText.alignment = TextAnchor.MiddleCenter;
                int hintsLeft = hintPool();
                var hintView = ShellPower(page, "WordGuess.Hint", "Hint", null, 610, submitCy, 100, ShellPink, () => hint(),
                    hintsLeft > 0 ? ShellBadge.Count : ShellBadge.Video, hintsLeft);
                hintView.SetActive(!game.IsOver);

                Debug.Log("ReferenceWordGuess tier=" + tier + " limit=" + game.GuessLimit + " row=" + guesses.Length + " entry=" + entry + " hints=" + hintsLeft + " absent=" + startAbsent
                    + " streak=" + streak + " won=" + game.IsWon + " over=" + game.IsOver + " tile=" + Mathf.RoundToInt(tile));
                revealRow = -1; shakeRow = false; invalid = false; popLast = false;
            };

            type = letter =>
            {
                if (session != _screenSession || finished || game.IsOver || entry.Length >= 5) return;
                entry += letter; popLast = true; Play(Sfx.Tap); render();
            };
            erase = () =>
            {
                if (session != _screenSession || finished || game.IsOver || entry.Length == 0) return;
                entry = entry.Substring(0, entry.Length - 1); Play(Sfx.Tap); render();
            };
            submit = () =>
            {
                if (session != _screenSession || finished || game.IsOver) return;
                if (entry.Length != 5) { shakeRow = true; Play(Sfx.Bad); render(); return; }
                if (!game.Submit(entry)) { shakeRow = true; invalid = true; Play(Sfx.Bad); render(); return; }
                revealRow = game.Guesses.Length - 1; entry = "";
                save();
                Play(game.IsWon ? Sfx.Good : Sfx.Flip);
                render();
                if (!game.IsOver) return;
                finished = true;
                int streak = Streak(id, game.IsWon);
                if (game.IsWon)
                {
                    AnalyticsWin(id, streak);
                    RecordBest(id + ".streak", streak, false);
                    // Hint pool: one more after every N solved words (N = 5, then +1 up to 8; inferred from APK names).
                    int every = Mathf.Clamp(SaveStore.GetInt("wordguess.hintevery", 5), 5, 8), solved = SaveStore.GetInt("wordguess.hintsolved", 0) + 1;
                    if (solved >= every) { solved = 0; SaveStore.SetInt("wordguess.hints", hintPool() + 1); SaveStore.SetInt("wordguess.hintevery", Mathf.Min(8, every + 1)); }
                    SaveStore.SetInt("wordguess.hintsolved", solved); SaveStore.Flush();
                    // Streak game (GameInfo isLevelBased 0, hasStreakAsScore 1, same as the
                    // recorded Hangman): the "YEAH, YOU DID IT" overlay, not a level transition.
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.6f, () => RefStreakWinOverlay(id, () => { fresh(); AnalyticsNextLevel(id); })));
                }
                else
                {
                    AnalyticsLoss(id);
                    string answer = game.Target;
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.2f, () => WordGuessFailed(session, answer, () => { fresh(); AnalyticsNextLevel(id); }, () => { newGame(); BackToLobby(id); })));
                }
            };
            hint = () =>
            {
                if (session != _screenSession || finished || game.IsOver) return;
                int column = -1;
                for (int c = 0; c < 5 && column < 0; c++)
                {
                    bool known = (_wordHintMask & (1 << c)) != 0;
                    foreach (var g in game.Guesses) if (g[c] == game.Target[c]) known = true;
                    if (!known) column = c;
                }
                if (column < 0) { Toast("You already know every position"); return; }
                // Free hints first; then a rewarded ad (AdMob builds) or, without ads, free.
                WithRewardedAd(hintPool() <= 0, () =>
                {
                    if (finished || game.IsOver || (_wordHintMask & (1 << column)) != 0) return;
                    int pool = hintPool();
                    if (pool > 0) SaveStore.SetInt("wordguess.hints", pool - 1);
                    SaveStore.Flush();
                    Debug.Log("ReferenceWordGuess hint column=" + column + " source=" + (pool > 0 ? "count" : "video") + " left=" + hintPool());
                    AnalyticsHint(id);
                    _wordHintMask |= 1 << column; Play(Sfx.Pop); save(); render();
                });
            };

            save();
            render();
            StartCoroutine(TypingInput(session, c => type(c), () => erase(), () => submit()));
        }

        // Shell "Level Failed" variant with "The correct answer is:" and the
        // answer in letter tiles (APK end-screen strings); layout follows the
        // recorded LEVEL FAILED screen (plum dim, coral Home, green PLAY AGAIN).
        // The extra-life offer is omitted: a Word Guess game cannot be extended.
        private void WordGuessFailed(int session, string answer, Action playAgain, Action home)
        {
            if (session != _screenSession) return;
            var existing = _root.Find("WordGuess.Failed"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, new Color(53 / 255f, 42 / 255f, 60 / 255f, .95f)); overlay.name = "WordGuess.Failed";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("WordGuess.Failed.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var title = ReviewText(layer, "LEVEL FAILED", 20, 380 + shift, 680, 100, 76, Color.white); title.alignment = TextAnchor.MiddleCenter;
            var body = ReviewText(layer, "The correct answer is:", 20, 640 + shift, 680, 60, 40, Color.white); body.alignment = TextAnchor.MiddleCenter;
            float tile = 96, left = (720 - (tile * 5 + 40)) / 2;
            for (int k = 0; k < answer.Length && k < 5; k++)
            {
                var cell = Panel(layer, WordRefGreen); cell.name = "WordGuess.Answer." + k; cell.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(cell, left + k * (tile + 10), 730 + shift, tile, tile); ReviewPlate(cell, WordRefGreen, 12);
                var letter = ReviewText(cell, answer[k].ToString(), 0, 2, tile, tile, 58, Color.white); letter.alignment = TextAnchor.MiddleCenter;
                if (!MotionInstant) UiMotion.Flip(cell, .25f + k * .12f, .25f);
            }
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } };
            var homeButton = ShellLipButton(layer, "WordGuess.Home", "", ShellCoral, new Color32(211, 106, 89, 255), 88, 1069 + shift, 119, 119, () => { close(); home(); });
            var house = Art.ReferenceIcon("Home");
            if (house != null)
            {
                var img = new GameObject("HomeIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(homeButton.transform, false); img.sprite = house; img.preserveAspect = true; img.raycastTarget = false;
                Place(img.rectTransform, 28, 26, 63, 60);
            }
            ShellLipButton(layer, "WordGuess.PlayAgain", "PLAY AGAIN", ShellGreen, new Color32(34, 157, 58, 255), 242, 1069 + shift, 390, 119, () => { close(); playAgain(); });
            _back = () => { close(); home(); };
            Play(Sfx.Lose);
            if (!MotionInstant) UiMotion.Fade(layer, .25f);
            Debug.Log("ReferenceWordGuess failed answer=" + answer);
        }
        // Flip reveal: a typed-look cover hides the result until the tile's
        // turn; the tile squeezes shut, the cover goes, and it opens on the
        // result colour. Optional hop (win) starts from rest.
        private IEnumerator WordFlipReveal(RectTransform cell, string letter, float tile, float delay, float duration, float hopAt, int session)
        {
            var cover = Panel(cell, WordTypedOutline); cover.name = "WordGuess.TypedCover"; Stretch(cover);
            ReviewPlate(cover, WordTypedOutline, tile * .12f); cover.GetComponent<Image>().raycastTarget = false;
            var coverFace = Panel(cover, WordTyped); Place(coverFace, 3, 3, tile - 6, tile - 6); ReviewPlate(coverFace, WordTyped, tile * .12f - 3);
            coverFace.GetComponent<Image>().raycastTarget = false;
            var coverText = ReviewText(cover, letter, 0, 2, tile, tile, Mathf.RoundToInt(tile * .6f), WordKeyInk); coverText.alignment = TextAnchor.MiddleCenter;
            float time = 0, half = duration / 2;
            while (time < delay) { yield return null; if (cell == null || session != _screenSession) yield break; time += Time.unscaledDeltaTime; }
            for (time = 0; time < half; time += Time.unscaledDeltaTime)
            {
                if (cell == null || session != _screenSession) yield break;
                float t = time / half; cell.localScale = new Vector3(Mathf.Max(.02f, 1 - t * t), 1, 1);
                yield return null;
            }
            if (cover != null) Destroy(cover.gameObject);
            for (time = 0; time < half; time += Time.unscaledDeltaTime)
            {
                if (cell == null || session != _screenSession) yield break;
                float t = time / half; cell.localScale = new Vector3(Mathf.Max(.02f, 1 - (1 - t) * (1 - t)), 1, 1);
                yield return null;
            }
            if (cell == null) yield break;
            cell.localScale = Vector3.one;
            if (hopAt < 0) yield break;
            Vector2 home = cell.anchoredPosition;
            for (time = delay + duration; time < hopAt; time += Time.unscaledDeltaTime) { yield return null; if (cell == null || session != _screenSession) yield break; }
            for (time = 0; time < .45f; time += Time.unscaledDeltaTime)
            {
                if (cell == null || session != _screenSession) yield break;
                float t = time / .45f;
                cell.anchoredPosition = home + new Vector2(0, tile * .4f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 1.5f)) * (1 - t));
                yield return null;
            }
            if (cell != null) cell.anchoredPosition = home;
        }
    }
}
