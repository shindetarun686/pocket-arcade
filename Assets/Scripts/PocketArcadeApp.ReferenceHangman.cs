using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Line or ring stroke with round caps, given in the 720 x 1612 reference
    // units (y down) of its own top-left anchored rect. Progress draws it
    // partially (a line grows from A to B, a ring clockwise from the top).
    public sealed class HangStrokeGraphic : MaskableGraphic
    {
        public Vector2 A, B, Center;
        public float Radius, Width = 12;
        public bool Ring;
        private float _progress = 1;
        public float Progress { get { return _progress; } }
        public void SetProgress(float value) { _progress = Mathf.Clamp01(value); SetVerticesDirty(); }

        private Vector2 Local(Vector2 p) { var r = rectTransform.rect; return new Vector2(r.xMin + p.x, r.yMax - p.y); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_progress <= 0) return;
            float h = Width / 2;
            if (Ring)
            {
                Vector2 c = Local(Center);
                int segments = Mathf.Max(2, Mathf.CeilToInt(56 * _progress)), start = vh.currentVertCount;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = Mathf.PI / 2 - Mathf.PI * 2 * _progress * i / segments;
                    var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    vh.AddVert(c + dir * (Radius - h), color, Vector2.zero);
                    vh.AddVert(c + dir * (Radius + h), color, Vector2.zero);
                    if (i > 0) { int k = start + i * 2; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
                }
                return;
            }
            Vector2 a = Local(A), b = Local(A + (B - A) * _progress), d = b - a;
            if (d.sqrMagnitude > .01f)
            {
                var n = new Vector2(-d.y, d.x).normalized * h; int q = vh.currentVertCount;
                vh.AddVert(a - n, color, Vector2.zero); vh.AddVert(a + n, color, Vector2.zero);
                vh.AddVert(b + n, color, Vector2.zero); vh.AddVert(b - n, color, Vector2.zero);
                vh.AddTriangle(q, q + 1, q + 2); vh.AddTriangle(q, q + 2, q + 3);
            }
            Cap(vh, a, h); Cap(vh, b, h);
        }

        private void Cap(VertexHelper vh, Vector2 c, float r)
        {
            int start = vh.currentVertCount;
            vh.AddVert(c, color, Vector2.zero);
            for (int i = 0; i <= 14; i++)
            {
                float angle = Mathf.PI * 2 * i / 14;
                vh.AddVert(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, color, Vector2.zero);
                if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }

    // Hangman following UIReview/specs-20261124/76_HANGMAN.md (win) and
    // 76_HANGMAN-failure.md (loss), plus the APK sheet 76_HANGMAN.md: slate page,
    // CURRENT STREAK / ALL TIME pills, round language flag, cream notebook card
    // with binder rings, hills and clouds, gallows base + post at the start,
    // nine parts drawn stroke by stroke, purple letters with a crown pop, bare
    // QWERTY letters (green + white tile when right, dark slash when wrong),
    // gold hint bulb. Words, other tiers and Save Me are independently designed.
    public sealed partial class PocketArcadeApp
    {
        private HangmanRefGame _hangmanRef;
        private float _hangToastAt = -10;
        private static readonly Color HangPage = new Color32(48, 88, 114, 255);           // #305872
        private static readonly Color HangPill = new Color32(19, 31, 43, 255);            // #131F2B
        private static readonly Color HangTeal = new Color32(63, 219, 185, 255);          // #3FDBB9
        private static readonly Color HangFrame = new Color32(145, 89, 153, 255);         // #915999
        private static readonly Color HangFrameShade = new Color32(129, 71, 129, 255);    // #814781
        private static readonly Color HangPaper = new Color32(253, 245, 228, 255);        // #FDF5E4
        private static readonly Color HangPaperEdge = new Color32(248, 225, 179, 255);    // #F8E1B3
        private static readonly Color HangHill = new Color32(253, 237, 204, 255);         // #FDEDCC
        private static readonly Color HangHillDeep = new Color32(251, 228, 190, 255);
        private static readonly Color HangInk = new Color32(52, 38, 36, 255);             // #342624
        private static readonly Color HangPurple = new Color32(130, 71, 128, 255);        // #824780
        private static readonly Color HangGreen = new Color32(50, 183, 71, 255);          // #32B747
        private static readonly Color HangCoral = new Color32(245, 114, 92, 255);         // #F5725C
        private static readonly Color HangKey = new Color32(66, 72, 81, 255);             // #424851
        private static readonly Color HangHintGold = new Color32(253, 191, 46, 255);      // #FDBF2E
        private static readonly Color HangGold = new Color32(252, 190, 46, 255);          // #FCBE2E
        private static readonly string[] HangRows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        private static readonly float[] HangRowX = { 102.5f, 131f, 188f };
        private static readonly float[] HangRowY = { 1069f, 1134f, 1199f };
        private const float HangKeyPitch = 57.2f;
        // Stages after the base (APK Hangman.stages): post (grows up from the
        // base), beam, brace, rope, head (ring: centre + radius), body, right
        // arm, left arm, right leg, left leg. Recording px.
        private static readonly Vector4[] HangParts = {
            new Vector4(216, 751, 216, 389.5f),
            new Vector4(216, 390, 451, 390), new Vector4(230, 495, 322, 405), new Vector4(400.5f, 384, 400.5f, 463),
            new Vector4(400.5f, 500, 31.5f, 0), new Vector4(400.5f, 538, 400.5f, 632), new Vector4(400.5f, 566, 453, 534),
            new Vector4(400.5f, 566, 349, 533), new Vector4(400.5f, 632, 443, 703), new Vector4(400.5f, 632, 357, 703) };
        // Measured growth: beam one frame, brace 0.22 s, rope 0.12 s, head/body
        // 0.30 s, arms 0.25 s, legs 0.24 s (the losing leg 0.12 s). The post
        // is only drawn by a wrong letter on EASY (never recorded): 0.3 s, inferred.
        private static readonly float[] HangPartSeconds = { .3f, 0, .22f, .12f, .3f, .3f, .25f, .25f, .24f, .24f };

        private void ShowReferenceHangman()
        {
            int session = ++_screenSession;
            const string id = "76_HANGMAN";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, HangmanRefGame.Tiers - 1);
            if (_hangmanRef == null || _hangmanRef.Tier != tier)
            {
                _hangmanRef = null;
                var saved = SaveStore.Load<HangmanRefSave>("hangman.v2");
                if (saved != null)
                    try { var restored = HangmanRefGame.FromSave(saved); if (restored.Tier == tier) _hangmanRef = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Hangman save: " + error.Message); }
            }
            if (_hangmanRef == null || (_hangmanRef.IsOver && _hangmanRef.Resolved)) _hangmanRef = new HangmanRefGame(HangSeed(_hangmanRef, tier), tier);
            var game = _hangmanRef;
            Action save = () => SaveStore.Write("hangman.v2", game.Save());
            save();
            Action nextWord = () =>
            {
                _hangmanRef = new HangmanRefGame(HangSeed(game, tier), tier);
                SaveStore.Write("hangman.v2", _hangmanRef.Save());
                ShowReferenceHangman();
            };

            var page = ReviewPage(HangPage, "Reference.Hangman");
            // GameInfo closeNeedsConfirmation=1: leaving a word the player has
            // started asks "Are you sure?" (recorded dialog, 57_DOTSBOXES.md);
            // YES abandons the word and resets the streak (APK
            // ResetStreakIfMadeGuesses, inferred), so the next visit starts a new word.
            Action leave = () =>
            {
                bool started = !game.IsOver && game.Guessed.Length > HangmanRefGame.TierStartLetters[tier];
                if (!started || _root.Find("Shell.LevelFailed") != null) { BackToLobby(id); return; }
                HangQuitDialog(session, () =>
                {
                    SaveStore.SetInt("streak." + id, 0); SaveStore.Flush();
                    _hangmanRef = new HangmanRefGame(HangSeed(game, tier), tier);
                    SaveStore.Write("hangman.v2", _hangmanRef.Save());
                    Debug.Log("ReferenceHangman quit word=" + game.Word + " streak=0");
                    BackToLobby(id);
                });
            };
            _back = leave;
            ReviewCircle(page, "Hangman.Back", "chevron0", null, 20, 112, 96, Color.white, ReviewPink, () => leave());
            int streak = Streak(id), best = Mathf.Max(streak, Mathf.Max(0, Best(id + ".streak")));
            var pills = RefScorePills(page, "CURRENT STREAK", streak, best, HangPill, HangTeal);
            HangLanguageButton(page);

            // Notebook card, scaled about its top centre on short screens.
            float fit = Mathf.Clamp((ReviewHeight - 235f) / (1370f - 205f), .6f, 1f);
            var card = new GameObject("Hangman.Card", typeof(RectTransform)).GetComponent<RectTransform>();
            card.SetParent(page, false); Place(card, 360 * (1 - fit), 205 * (1 - fit), 720, 1612); card.localScale = Vector3.one * fit;
            HangPlate(card, new Color32(40, 72, 95, 255), 24, 238, 686, 1128, 30);
            HangPlate(card, HangFrameShade, 16, 222, 687, 1123, 30);
            HangPlate(card, HangFrame, 16, 222, 679, 1115, 30);
            HangPlate(card, HangPaperEdge, 38, 232, 640, 1092, 22);
            HangPlate(card, HangPaper, 62, 250, 594, 1058, 14);
            var scene = new GameObject("Hangman.Scene", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            scene.SetParent(card, false); Place(scene, 62, 250, 594, 502);
            HangPlate(scene, HangHill, 58, 85, 190, 620, 95);
            HangPlate(scene, HangHill, 306, 175, 232, 620, 116);
            HangPlate(scene, HangHillDeep, 166, 328, 112, 420, 56);
            HangPlate(scene, HangHillDeep, 393, 278, 145, 420, 72);
            var clouds = new[] { HangCloud(scene, 238, 68, 110, 62), HangCloud(scene, 323, 173, 100, 56) };
            if (!MotionInstant) StartCoroutine(HangDriftClouds(clouds, session));
            foreach (float ringX in new[] { 110f, 600f })
            {
                var hole = HangPlate(card, new Color32(84, 44, 92, 255), ringX - 17, 259, 34, 34, 17);
                hole.GetComponent<Image>().sprite = ReviewDisc(); hole.GetComponent<Image>().type = Image.Type.Simple;
                HangPlate(card, new Color32(142, 151, 166, 255), ringX - 10, 204, 20, 80, 10);
                HangPlate(card, new Color32(196, 202, 212, 255), ringX - 5, 212, 5, 40, 2.5f);
            }

            // The base is always there; the post is stage 0 (present at the start
            // on MEDIUM, recorded; drawn by a wrong letter on EASY, and HARD also
            // starts with the beam: APK startStage 0 / 1 / 2). The post stroke
            // sits under the base so its round foot is hidden.
            var parts = new HangStrokeGraphic[HangmanRefGame.Stages];
            for (int i = 0; i < parts.Length; i++)
            {
                if (i == 1)
                {
                    HangPlate(card, new Color32(253, 148, 65, 255), 114, 752, 491, 22, 11);
                    HangPlate(card, new Color32(244, 122, 43, 255), 122, 757, 92, 6, 3);
                }
                var p = HangParts[i];
                Color tint = i == 0 ? (Color)new Color32(206, 30, 43, 255) : i == 1 ? (Color)new Color32(231, 88, 54, 255)
                    : i == 2 ? (Color)new Color32(224, 42, 54, 255) : HangInk;
                parts[i] = HangStroke(card, i == 0 ? "Hangman.Post" : "Hangman.Part." + (i - 1), tint, i == 0 ? 19 : i < 3 ? 20 : 12);
                if (i == 4) { parts[i].Ring = true; parts[i].Center = new Vector2(p.x, p.y); parts[i].Radius = p.z; }
                else { parts[i].A = new Vector2(p.x, p.y); parts[i].B = new Vector2(p.z, p.w); }
                parts[i].SetProgress(i < game.StagesShown ? 1 : 0);
            }
            var face = new GameObject("Hangman.DeadFace", typeof(RectTransform)).GetComponent<RectTransform>();
            face.SetParent(card, false); Place(face, 0, 0, 720, 1612);
            foreach (var line in new[] { new Vector4(387, 485, 397, 495), new Vector4(387, 495, 397, 485), new Vector4(403, 485, 413, 495), new Vector4(403, 495, 413, 485) })
            { var s = HangStroke(face, "Eye", HangInk, 3.5f); s.A = new Vector2(line.x, line.y); s.B = new Vector2(line.z, line.w); }
            var mouth = HangStroke(face, "Mouth", HangInk, 5); mouth.A = new Vector2(392, 514); mouth.B = new Vector2(413, 508);
            face.gameObject.SetActive(game.IsLost);

            // Word: 64 x 10 black bars, pitch 69.3 (8 letters) to 89.5 (5 letters).
            string word = game.Word; int n = word.Length;
            float pitch = n > 1 ? Mathf.Min(89.5f, 486f / (n - 1)) : 0, slotW = Mathf.Min(64, n > 1 ? pitch - 5 : 64);
            float left = 360 - ((n - 1) * pitch + slotW) / 2;
            var letters = new Text[n]; var slotX = new float[n];
            for (int i = 0; i < n; i++)
            {
                slotX[i] = left + i * pitch + slotW / 2;
                HangPlate(card, Color.black, left + i * pitch, 968, slotW, 10, 1).name = "Hangman.Slot." + i;
                bool shown = game.IsRevealed(i) || (game.IsLost && game.Resolved);
                letters[i] = ReviewText(card, shown ? word[i].ToString() : "", slotX[i] - 50, 894, 100, 80, 58,
                    game.IsWon ? HangGreen : game.IsLost && game.Resolved ? HangCoral : HangPurple);
                letters[i].name = "Hangman.Cell." + i; letters[i].alignment = TextAnchor.MiddleCenter;
            }

            // Keyboard: bare letters on the card.
            var keyLetters = new Text[26]; var keyTiles = new Image[26]; var slashes = new HangStrokeGraphic[26];
            bool ending = game.IsOver;
            Action<char> guess = null;
            for (int row = 0; row < HangRows.Length; row++)
            for (int col = 0; col < HangRows[row].Length; col++)
            {
                char letter = HangRows[row][col]; int k = letter - 'A';
                float cx = HangRowX[row] + col * HangKeyPitch, cy = HangRowY[row];
                var key = ReviewButton(card, "Hangman.Key." + letter, "", new Color(1, 1, 1, 0), () => guess(letter), cx - HangKeyPitch / 2, cy - 31, HangKeyPitch, 62);
                key.transition = Selectable.Transition.None;
                keyTiles[k] = HangPlate(key.transform, Color.white, HangKeyPitch / 2 - 26, 5, 52, 52, 9).GetComponent<Image>();
                bool right = game.HasGuessed(letter) && game.InWord(letter);
                keyTiles[k].color = new Color(1, 1, 1, right ? 1 : 0);
                keyLetters[k] = ReviewText(key.transform, letter.ToString(), 0, -3, HangKeyPitch, 62, 43, right ? HangGreen : HangKey);
                keyLetters[k].alignment = TextAnchor.MiddleCenter;
            }
            var marks = new GameObject("Hangman.KeyMarks", typeof(RectTransform)).GetComponent<RectTransform>();
            marks.SetParent(card, false); Place(marks, 0, 0, 720, 1612);
            for (int row = 0; row < HangRows.Length; row++)
            for (int col = 0; col < HangRows[row].Length; col++)
            {
                char letter = HangRows[row][col]; float cx = HangRowX[row] + col * HangKeyPitch, cy = HangRowY[row];
                var slash = HangStroke(marks, "Hangman.Slash." + letter, new Color32(52, 40, 37, 255), 8);
                slash.A = new Vector2(cx - 15, cy + 24); slash.B = new Vector2(cx + 15, cy - 24);
                slash.SetProgress(game.HasGuessed(letter) && !game.InWord(letter) ? 1 : 0);
                slashes[letter - 'A'] = slash;
            }

            // Hint pool (APK PowerButtonHint + Hangman settings): EASY starts with
            // 2, MEDIUM/HARD with 1 (recorded badge "1" on MEDIUM); the count is
            // kept across words, +1 every 5 / 6 / 7 solved words. At 0 the
            // original shows a rewarded-video badge; AdMob builds play a rewarded
            // ad first (granted directly where there are no ads).
            string hintKey = "hangman.v2.hints." + tier, solvedKey = "hangman.v2.solved." + tier;
            Func<int> hintPool = () => Mathf.Max(0, SaveStore.GetInt(hintKey, HangmanRefGame.StartHints[tier]));
            ShellPowerButton hint = null;
            Action buildHint = null, useHint = null;
            Action log = () => Debug.Log("ReferenceHangman tier=" + tier + " word=" + game.Word + " length=" + game.Word.Length + " guessed=" + game.Guessed
                + " mistakes=" + game.Mistakes + "/" + game.MistakeLimit + " stages=" + game.StagesShown + " hints=" + hintPool() + " hintsUsed=" + game.HintsUsed
                + " won=" + game.IsWon + " lost=" + game.IsLost + " streak=" + Streak(id));
            Action<char> reveal = letter =>
            {
                for (int i = 0; i < n; i++)
                {
                    if (word[i] != letter) continue;
                    letters[i].text = letter.ToString(); letters[i].color = HangPurple;
                    if (!MotionInstant) StartCoroutine(HangCrown(card, slotX[i], session));
                }
                int k = letter - 'A';
                keyLetters[k].color = HangGreen;
                if (MotionInstant) keyTiles[k].color = Color.white;
                else StartCoroutine(HangFadeIn(keyTiles[k], .62f, .1f, session));
            };
            Action win = () =>
            {
                ending = true; game.MarkResolved(); save();
                int solved = SaveStore.GetInt(solvedKey, 0) + 1; SaveStore.SetInt(solvedKey, solved);
                bool earned = HangmanRefGame.EarnsHint(tier, solved);
                if (earned) SaveStore.SetInt(hintKey, hintPool() + 1);
                buildHint();
                if (earned && !MotionInstant) { UiMotion.Pulse(hint.Button); Play(Sfx.Good); }
                int now = Streak(id, true); RecordBest(id + ".streak", now, false);
                AnalyticsWin(id, now);
                int shownBest = Mathf.Max(now, Mathf.Max(0, Best(id + ".streak")));
                foreach (var text in letters) text.color = HangGreen;
                Play(Sfx.Good);
                if (MotionInstant)
                {
                    pills[0].text = now.ToString(); pills[1].text = shownBest.ToString();
                    RefStreakWinOverlay(id, () => { nextWord(); AnalyticsNextLevel(id); });
                    return;
                }
                StartCoroutine(HangWinSequence(card, slotX, pills, now, shownBest, shownBest > best, session, () => RefStreakWinOverlay(id, () => { nextWord(); AnalyticsNextLevel(id); })));
            };
            Action offerSaveMe = null;
            offerSaveMe = () =>
            {
                if (session != _screenSession) return;
                ShowLevelFailed(() =>
                {
                    // Save Me (rewarded ad gated by ShowLevelFailed): one more wrong letter; the last part goes away.
                    if (session != _screenSession || !game.SaveMe()) return;
                    save();
                    parts[Mathf.Clamp(game.StagesShown, 0, parts.Length - 1)].SetProgress(0);
                    face.gameObject.SetActive(false); ending = false;
                    buildHint();
                    log();
                }, () =>
                {
                    if (session != _screenSession) return;
                    game.MarkResolved(); save(); Streak(id, false);
                    AnalyticsLoss(id);
                    StartCoroutine(HangRevealLoss(letters, word, pills, session));
                }, nextWord, ShowLauncher, 2.2f); // recorded: coral word + streak drop stay visible >= 2 s
            };
            Action<float> lose = growSeconds =>
            {
                ending = true;
                face.gameObject.SetActive(true);
                buildHint();
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : growSeconds + .43f, offerSaveMe));
            };
            guess = letter =>
            {
                if (session != _screenSession || ending || game.IsOver || _root.Find("Shell.LevelFailed") != null) return;
                int before = game.StagesShown;
                var result = game.Guess(letter);
                if (result == HangmanRefResult.Rejected) return;
                save();
                if (result == HangmanRefResult.Correct)
                {
                    Play(Sfx.Pop); reveal(letter);
                    if (game.IsWon) win();
                }
                else
                {
                    Play(Sfx.Bad); Haptic(20);
                    var slash = slashes[letter - 'A'];
                    if (MotionInstant) slash.SetProgress(1); else StartCoroutine(HangGrow(slash, .1f, session));
                    float grow = 0;
                    for (int i = before; i < game.StagesShown; i++)
                    {
                        float seconds = game.IsLost && i == game.StagesShown - 1 ? .12f : HangPartSeconds[i];
                        grow = Mathf.Max(grow, seconds);
                        if (MotionInstant || seconds <= 0) parts[i].SetProgress(1); else StartCoroutine(HangGrow(parts[i], seconds, session));
                    }
                    if (game.IsLost) lose(grow);
                }
                log();
            };

            useHint = () =>
            {
                if (session != _screenSession || ending || game.IsOver) return;
                // Free hints first; at 0 the video badge plays a rewarded ad in
                // AdMob builds (granted directly where there are no ads).
                WithRewardedAd(hintPool() <= 0, () =>
                {
                    if (ending || game.IsOver) return;
                    int pool = hintPool();
                    char letter = game.UseHint();
                    if (letter == '\0') return;
                    AnalyticsHint(id);
                    if (pool > 0) SaveStore.SetInt(hintKey, pool - 1);
                    SaveStore.Flush();
                    save(); Play(Sfx.Pop); reveal(letter);
                    Debug.Log("ReferenceHangman hint letter=" + letter + " source=" + (pool > 0 ? "count" : "video") + " left=" + hintPool());
                    if (game.IsWon) win(); else buildHint();
                    log();
                });
            };
            buildHint = () =>
            {
                if (hint != null && hint.Button != null)
                {
                    var old = hint.Button.gameObject; old.name = "Hangman.Hint.Old"; old.SetActive(false); Destroy(old);
                }
                int pool = hintPool();
                hint = ShellPower(card, "Hangman.Hint", "Hint", null, 360, 1315, 95, HangHintGold, () => useHint(),
                    pool > 0 ? ShellBadge.Count : ShellBadge.Video, pool);
                hint.SetActive(!ending && !game.IsOver);
            };
            buildHint();

            StartCoroutine(TypingInput(session, letter => guess(letter), null, null));
            log();
            // A lost word that was not confirmed yet offers Save Me again.
            if (game.IsLost && !game.Resolved) StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .3f, offerSaveMe));
        }

        private static int HangSeed(HangmanRefGame previous, int tier)
        {
            int seed = Environment.TickCount;
            for (int i = 0; i < 8 && previous != null && HangmanRefGame.ChooseWord(seed, tier) == previous.Word; i++) seed += 7919;
            return seed;
        }

        private static RectTransform HangPlate(Transform parent, Color color, float x, float y, float w, float h, float radius)
        {
            var plate = Panel(parent, color); Place(plate, x, y, w, h);
            ReviewPlate(plate, color, radius); plate.GetComponent<Image>().raycastTarget = false;
            return plate;
        }

        private static HangStrokeGraphic HangStroke(Transform parent, string name, Color color, float width)
        {
            var stroke = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(HangStrokeGraphic)).GetComponent<HangStrokeGraphic>();
            stroke.transform.SetParent(parent, false); stroke.raycastTarget = false; stroke.color = color; stroke.Width = width;
            Place(stroke.rectTransform, 0, 0, 720, 1612);
            return stroke;
        }

        private static RectTransform HangCloud(Transform parent, float cx, float cy, float w, float h)
        {
            var cloud = new GameObject("Hangman.Cloud", typeof(RectTransform)).GetComponent<RectTransform>();
            cloud.SetParent(parent, false); Place(cloud, cx - w / 2, cy - h / 2, w, h);
            HangPlate(cloud, Color.white, 0, h * .42f, w, h * .58f, h * .29f);
            var a = HangPlate(cloud, Color.white, w * .1f, h * .2f, h * .62f, h * .62f, h * .31f);
            var b = HangPlate(cloud, Color.white, w * .36f, 0, h * .86f, h * .86f, h * .43f);
            foreach (var disc in new[] { a, b }) { disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().type = Image.Type.Simple; }
            return cloud;
        }

        // The two clouds were seen at different x in the two recordings, so they
        // drift slowly (rate independently chosen) and wrap behind the card edge.
        private IEnumerator HangDriftClouds(RectTransform[] clouds, int session)
        {
            while (session == _screenSession)
            {
                foreach (var cloud in clouds)
                {
                    if (cloud == null) yield break;
                    var p = cloud.anchoredPosition; p.x += 6 * Time.unscaledDeltaTime;
                    if (p.x > 620) p.x = -130;
                    cloud.anchoredPosition = p;
                }
                yield return null;
            }
        }

        private IEnumerator HangGrow(HangStrokeGraphic stroke, float seconds, int session)
        {
            float time = 0;
            stroke.SetProgress(0);
            while (stroke != null && session == _screenSession && time < seconds)
            {
                time += Time.unscaledDeltaTime; stroke.SetProgress(time / seconds);
                yield return null;
            }
            if (stroke != null) stroke.SetProgress(1);
        }

        private IEnumerator HangFadeIn(Graphic graphic, float delay, float seconds, int session)
        {
            yield return Wait(delay);
            float time = 0;
            while (graphic != null && session == _screenSession && time < seconds)
            {
                time += Time.unscaledDeltaTime; var c = graphic.color; c.a = Mathf.Clamp01(time / seconds); graphic.color = c;
                yield return null;
            }
            if (graphic != null) { var c = graphic.color; c.a = 1; graphic.color = c; }
        }

        // Crown over a revealed letter: grows 10x6 to 73x48 in 0.21 s, then fades in 0.1 s.
        private IEnumerator HangCrown(RectTransform card, float cx, int session)
        {
            var crown = NutsFxImage(card, Art.ReferenceIcon("BackgroundCrown"), HangPurple, cx, 875, 10, 6);
            var image = crown.GetComponent<Image>(); image.preserveAspect = true;
            float time = 0;
            while (crown != null && session == _screenSession && time < .36f)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / .21f), eased = 1 - (1 - t) * (1 - t);
                crown.sizeDelta = new Vector2(Mathf.Lerp(10, 73, eased), Mathf.Lerp(6, 48, eased));
                var c = HangPurple; c.a = time < .26f ? 1 : Mathf.Clamp01(1 - (time - .26f) / .1f); image.color = c;
                yield return null;
            }
            if (crown != null) Destroy(crown.gameObject);
        }

        // Word solved (re-measured 2026-11-27, frames 51.84-52.60 s): from
        // 0.42 s one gold ring (~120 px, stroke ~14) per letter appears on every
        // letter at once, faint and slightly large, tightens to full colour by
        // ~0.6 s, then fades out while easing open by ~1.0 s; ~4 four-point
        // stars per letter (dark green, light green, white, 10-36 px) twinkle
        // over the word and drift slightly until ~1.2 s. Then the streak pills
        // change at 1.18 s and the overlay starts at 2.2 s.
        private IEnumerator HangWinSequence(RectTransform card, float[] slotX, Text[] pills, int streak, int best, bool record, int session, Action overlay)
        {
            yield return Wait(.4f);
            if (session != _screenSession) yield break;
            var random = new System.Random(slotX.Length * 97 + streak);
            Color[] starColors = { HangGreen, new Color32(140, 214, 150, 255), Color.white };
            for (int i = 0; i < slotX.Length; i++)
            {
                var ring = NutsFxImage(card, Art.ReferenceIcon("BordoCircle"), HangGold, slotX[i], 937, 120, 120);
                var ringImage = ring.GetComponent<Image>();
                var ringRect = ring;
                StartCoroutine(PetdokuTween(() => session == _screenSession && ringRect != null, 0, .6f, t =>
                {
                    float time = t * .6f, scale, alpha;
                    if (time < .18f) { float k = time / .18f; scale = Mathf.Lerp(1.2f, 1f, 1 - (1 - k) * (1 - k)); alpha = k; }
                    else { float k = (time - .18f) / .42f; scale = Mathf.Lerp(1f, 1.08f, k); alpha = 1 - k * k; }
                    ringRect.localScale = Vector3.one * scale;
                    var c = HangGold; c.a = alpha; ringImage.color = c;
                }, () => { if (ringRect != null) Destroy(ringRect.gameObject); }));
                for (int s = 0; s < 4; s++)
                {
                    var star = NutsFxStar(card, starColors[random.Next(starColors.Length)], slotX[i] + (float)(random.NextDouble() - .5) * 120, 937 + (float)(random.NextDouble() - .5) * 130, 10 + (float)random.NextDouble() * 26);
                    var fx = star.gameObject.AddComponent<NutsFxParticle>(); fx.Delay = (float)random.NextDouble() * .12f; fx.Life = .7f + (float)random.NextDouble() * .1f; fx.FadeIn = .08f; fx.FadeOut = .3f;
                    fx.Velocity = new Vector2((float)(random.NextDouble() - .5) * 40, (float)(random.NextDouble() - .5) * 40);
                }
            }
            yield return Wait(.76f);
            if (session != _screenSession) yield break;
            pills[0].text = streak.ToString(); pills[1].text = best.ToString();
            if (record) UiMotion.Pulse(pills[1].transform.parent);
            yield return Wait(1.02f);
            if (session == _screenSession) overlay();
        }

        // After NO THANKS: the whole word turns coral 0.19 s later; the streak
        // pill drops to 0 1.51 s after that.
        private IEnumerator HangRevealLoss(Text[] letters, string word, Text[] pills, int session)
        {
            if (!MotionInstant) yield return Wait(.19f);
            if (session != _screenSession) yield break;
            for (int i = 0; i < letters.Length; i++) { letters[i].text = word[i].ToString(); letters[i].color = HangCoral; }
            if (!MotionInstant) yield return Wait(1.51f);
            if (session == _screenSession) pills[0].text = "0";
        }

        // Recorded quit dialog look (57_DOTSBOXES.md: plum dim ~80 %, gold "Are
        // you sure?", white three-line body, NO coral / YES purple, 0.13 s fade).
        private void HangQuitDialog(int session, Action yes)
        {
            if (session != _screenSession || _root.Find("Hangman.QuitDialog") != null) return;
            var overlay = Panel(_root, new Color(45 / 255f, 28 / 255f, 46 / 255f, .8f)); overlay.name = "Hangman.QuitDialog";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("Hangman.QuitDialog.Layer", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var title = ReviewText(layer, Loc.T("Are you sure?"), 20, 392 + shift, 680, 100, 82, HangGold); title.alignment = TextAnchor.MiddleCenter;
            var body = ReviewText(layer, Loc.T("If you quit this game now, then\nnext time you play you will\nstart a new game."), 30, 765 + shift, 660, 165, 38, Color.white);
            body.alignment = TextAnchor.MiddleCenter; body.lineSpacing = 1.05f;
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            ShellLipButton(layer, "Hangman.QuitNo", "NO", new Color32(212, 104, 96, 255), new Color32(190, 90, 84, 255), 84, 1068 + shift, 259, 121, close, 46);
            ShellLipButton(layer, "Hangman.QuitYes", "YES", new Color32(145, 88, 155, 255), new Color32(128, 76, 138, 255), 377, 1068 + shift, 258, 121, () => { close(); yes(); }, 46);
            _back = close;
            if (!MotionInstant) UiMotion.Fade(layer, .13f);
        }

        // Round language flag (APK: UK/France/Germany/Italy/Spain/Portugal). Only
        // the English word list exists offline, so it shows a tip instead.
        private void HangLanguageButton(RectTransform page)
        {
            var flag = ReviewButton(page, "Hangman.Language", "", Color.white, () =>
            {
                if (Time.unscaledTime - _hangToastAt < 2.5f) return;
                _hangToastAt = Time.unscaledTime;
                ShellToast(page, "Offline words are in ENGLISH only.", "ENGLISH", 2f);
            }, 605, 113, 95, 95);
            flag.image.sprite = ReviewDisc(); flag.image.type = Image.Type.Simple;
            var mask = Panel(flag.transform, Color.white); mask.name = "FlagMask"; Place(mask, 13, 13, 69, 69);
            mask.GetComponent<Image>().sprite = ReviewDisc(); mask.GetComponent<Image>().raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var uk = Art.ReferenceIcon("Flag_UK");
            if (uk != null)
            {
                var image = new GameObject("Flag_UK", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(mask, false); image.sprite = uk; image.raycastTarget = false;
                Place(image.rectTransform, -17, 0, 103, 69);
            }
        }

        // CURRENT STREAK / MEDIUM MODE + ALL TIME pills; the ALL TIME label is
        // teal like its value in the recordings.
        private Text[] RefScorePills(RectTransform page, string leftLabel, int left, int right, Color fill, Color teal)
        {
            var texts = ShellModeHeader(page, leftLabel, left.ToString(), "ALL TIME", right.ToString(), fill, teal);
            // ShellModeHeader already tints the ALL TIME label like its value; the
            // pill's first child is now the crown, so search the labels by type.
            var box = texts[1].transform.parent;
            if (box != null)
                foreach (var label in box.GetComponentsInChildren<Text>())
                    if (label != texts[1]) { label.color = teal; var outline = label.GetComponent<Outline>(); if (outline != null) outline.effectColor = teal; }
            return texts;
        }

        // Streak-game success overlay (Hangman recording f1298): plum dim at 95 %
        // over everything (0.3 s), gold "YEAH, YOU DID IT", Home / PLAY NEXT / Stats.
        private void RefStreakWinOverlay(string id, Action playNext)
        {
            var existing = _root.Find("Reference.StreakWin"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, new Color(56 / 255f, 41 / 255f, 62 / 255f, .95f)); overlay.name = "Reference.StreakWin";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("Reference.StreakWin.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var title = ReviewText(layer, "YEAH, YOU DID IT", 16, 386 + shift, 688, 104, 78, HangGold); // recorded x 26-693 -> font ~78 (traced Cocogoose)
            title.name = "Reference.StreakWin.Title"; title.alignment = TextAnchor.MiddleCenter;
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            var home = ShellLipButton(layer, "Result.Home", "", new Color32(211, 104, 94, 255), new Color32(183, 88, 80, 255), 22, 1062 + shift, 117, 116, () => { close(); ShowLauncher(); });
            RefIcon(home.transform, "Home", 27, 26, 63, 58);
            var playNextButton = ShellLipButton(layer, "Result.PlayNext", "PLAY NEXT", new Color32(46, 182, 68, 255), new Color32(36, 152, 56, 255), 170, 1062 + shift, 380, 116, () => { close(); playNext(); }, 43);
            var stats = ShellLipButton(layer, "Result.Stats", "", new Color32(144, 89, 153, 255), new Color32(122, 74, 131, 255), 581, 1062 + shift, 117, 116, () => RefStatsCard(id));
            RefIcon(stats.transform, "Stats", 30, 22, 57, 64);
            _back = () => { close(); ShowLauncher(); };
            Play(Sfx.Win);
            if (!MotionInstant)
            {
                UiMotion.Fade(overlay, .3f);
                StartCoroutine(RefSettle(title.rectTransform, 1.012f, .25f));
                // Recorded: the buttons arrive ~1.8 % larger (PLAY NEXT 166-553
                // at 53.68 s) and settle by 53.85 s; each lip settles with it.
                foreach (var button in new[] { home, playNextButton, stats })
                {
                    var rect = (RectTransform)button.transform;
                    int index = rect.GetSiblingIndex();
                    if (index > 0) StartCoroutine(RefSettle((RectTransform)rect.parent.GetChild(index - 1), 1.018f, .17f));
                    StartCoroutine(RefSettle(rect, 1.018f, .17f));
                }
            }
        }

        private void RefIcon(Transform parent, string icon, float x, float y, float w, float h)
        {
            var sprite = Art.ReferenceIcon(icon); if (sprite == null) return;
            var image = new GameObject("Icon." + icon, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            Place(image.rectTransform, x, y, w, h);
        }

        private IEnumerator RefSettle(RectTransform target, float from, float seconds)
        {
            float time = 0;
            while (target != null && time < seconds) { time += Time.unscaledDeltaTime; target.localScale = Vector3.one * Mathf.Lerp(from, 1, time / seconds); yield return null; }
            if (target != null) target.localScale = Vector3.one;
        }

        // Stats button -> the original Statistics popup (APK level1
        // Main/Popups/Statistics, parity pass 2026-11-26) [D]: the How to play
        // card shell (black dim at alpha D0, cream #FFF2E1 card 708 x 1242), the
        // game's icon in a white disc on the card's top edge, "STATISTICS" in
        // #424952, a plum #7D5360 panel with left-aligned #FEE8D7 rows (15 u ->
        // ~39 px, 49.8 u pitch) each underlined in #905F6E, values in a right
        // column, and the purple OK button. The rows a given game fills at
        // runtime are not in the bundle; the labels used here are original
        // strings from the APK string table chosen for our saved counters [I].
        private void RefStatsCard(string id)
        {
            var existing = _root.Find("Reference.Stats"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, new Color(0, 0, 0, 208 / 255f)); overlay.name = "Reference.Stats"; Stretch(overlay);
            overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("Reference.Stats.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float fit = Mathf.Min(1, (ReviewHeight - 80) / 1242f);
            Color cream = new Color32(255, 242, 225, 255), ink = new Color32(66, 73, 82, 255), plum = new Color32(125, 83, 96, 255);
            Color rowInk = new Color32(254, 232, 215, 255), rule = new Color32(144, 95, 110, 255);
            var card = Panel(layer, cream); card.name = "Reference.Stats.Card";
            Place(card, 6 + 708 * (1 - fit) / 2, (ReviewHeight - 1242 * fit) / 2 + 4, 708, 1242); card.localScale = Vector3.one * fit;
            ReviewPlate(card, cream, 60); card.GetComponent<Image>().raycastTarget = true;
            // GameIcon: 105 px white disc centred on the card's top edge.
            var iconDisc = Panel(card, Color.white); iconDisc.name = "Reference.Stats.GameIcon";
            iconDisc.GetComponent<Image>().sprite = ReviewDisc(); iconDisc.GetComponent<Image>().raycastTarget = false;
            Place(iconDisc, 354 - 53, -72, 106, 106);
            var poster = Art.ReferencePoster(id);
            if (poster != null)
            {
                var mask = Panel(iconDisc, Color.white); mask.name = "Mask"; Place(mask, 6, 6, 94, 94);
                mask.GetComponent<Image>().sprite = ReviewDisc(); mask.GetComponent<Image>().raycastTarget = false;
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var art = new GameObject("Poster", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(mask, false); art.texture = poster; art.raycastTarget = false;
                float h = 94f * poster.height / Mathf.Max(1f, poster.width);
                if (h >= 94) Place(art.rectTransform, 0, (94 - h) / 2, 94, h);
                else { float w = 94f * poster.width / Mathf.Max(1f, poster.height); Place(art.rectTransform, (94 - w) / 2, 0, w, 94); }
            }
            var heading = ReviewText(card, Loc.T("Statistics").ToUpperInvariant(), 0, 55, 708, 100, 56, ink); heading.alignment = TextAnchor.MiddleCenter;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 28; heading.resizeTextMaxSize = 56;
            var panel = Panel(card, plum); panel.name = "Reference.Stats.Panel"; Place(panel, 12, 230, 684, 819); ReviewPlate(panel, plum, 38);
            panel.GetComponent<Image>().raycastTarget = false;
            int played = Mathf.Max(0, SaveStore.GetInt("played." + id)), won = Mathf.Clamp(SaveStore.GetInt("won." + id), 0, Mathf.Max(0, SaveStore.GetInt("played." + id)));
            string percent = (played == 0 ? 0 : won * 100 / played) + "%";
            string streak = Streak(id).ToString(), best = Mathf.Max(0, Best(id + ".streak")).ToString();
            bool words = id == "76_HANGMAN" || id == "74_WORDLE";
            string[,] rows = words
                ? new string[,] { { "Words solved", won.ToString() }, { "Percentage success", percent }, { "Current Streak", streak }, { "Best streak", best } }
                : new string[,] { { "Wins", won.ToString() }, { "Losses", (played - won).ToString() }, { "Win percentage", percent }, { "Current streak", streak }, { "Best streak", best } };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float rowCentre = 326 + i * 130.8f - 230;   // panel-relative
                var label = ReviewText(panel, Loc.T(rows[i, 0]), 38, rowCentre - 26, 458, 52, 39, rowInk); label.alignment = TextAnchor.MiddleLeft;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 20; label.resizeTextMaxSize = 39;
                var value = ReviewText(panel, rows[i, 1], 507, rowCentre - 26, 128, 52, 39, Color.white); value.alignment = TextAnchor.MiddleCenter;
                value.name = "Reference.Stats.Value." + i;
                value.resizeTextForBestFit = true; value.resizeTextMinSize = 20; value.resizeTextMaxSize = 39;
                var line = Panel(panel, rule); Place(line, 38, rowCentre + 28, 453, 12); ReviewPlate(line, rule, 6); line.GetComponent<Image>().raycastTarget = false;
                var valueLine = Panel(panel, rule); Place(valueLine, 507, rowCentre + 28, 110, 12); ReviewPlate(valueLine, rule, 6); valueLine.GetComponent<Image>().raycastTarget = false;
            }
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            Image okLip;
            var ok = HowLipButton(card, "Reference.Stats.Close", Loc.T("OK"), HowPurple, HowPurpleLip, close, 198, 1105, 314, 118, out okLip);
            var okText = ok.GetComponentInChildren<Text>(); okText.color = Color.white; okText.fontSize = 44;
            if (Art.ReferenceMenuFont != null) okText.font = Art.ReferenceMenuFont;
            _back = close;
            if (!MotionInstant) { UiMotion.Fade(overlay, .18f); UiMotion.Pop(card, .02f, .26f); }
        }
    }
}
