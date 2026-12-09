using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Guess The Person (145_GUESS_THE_PERSON) reference screen, pass 2: board,
    // cards, buttons, popups and colours follow the decoded APK prefab
    // (UIReview/apk-ui-analysis-20261130/145_GUESS_THE_PERSON.md); the faces,
    // icons and every graphic are drawn here (no original mesh / sprite data),
    // characters, names and wording are our own.
    // [D] canvas 800 x 600 matched on height; board 5 x 6 cards (visible card
    //   48 x 62.5 u, pitch 52 x 64.3 u at the 0.75 board scale); card = white
    //   rounded tile (11 u corners), dark #34383D name band with white name,
    //   flat bust portrait; turned-down card = #397EA1 / #BA6D4E tile with a
    //   #398CB4 / #C87858 contour; selection = green #4F9D3F ring on #E7FFCB;
    //   page #317595 (blue board) / #AD6449 (red board), 0.4 s colour change;
    //   faint "?" row at the top; category buttons white (shadow #9C9C9C57)
    //   with picture icons (gender, eye colour, hair length, hair colour /
    //   skin tone, accessories, facial hair); one centred action button
    //   (Pass / OK / Guess, green #45AB58 lip #379F4C, white when inactive);
    //   options popup over #00000089 with a red #BD6262 close disc; answer
    //   card white with a green #44AB58 tick or red #FE5E57 cross (question
    //   0.3 s, answer 0.5 s, icon 1.0 s); toast in the player colour
    //   (#D36A60 / #267EC4); message screen #DE8E6E; bot delays 2.0 / 1.5 /
    //   0.5 / 2.0 s, result 1.0 s after the guess, end 2.0 s later.
    // [I] face proportions and parts (redrawn from the APK's flat style with
    //   its skin / eye / hair palettes), option tile layout, the small UNDO /
    //   early GUESS buttons beside the centred action, the own-person mini
    //   card, flip timing, the result layout.
    public sealed partial class PocketArcadeApp
    {
        private GuessPersonRefGame _guessPersonRef;
        private const string GuessPersonRefKey = "guessperson.ref.v1.";
        private static readonly Color[] GuessPersonBoardTint = { new Color32(243, 238, 228, 255), new Color32(243, 238, 228, 255) };   // [D] #AD6449 / #317595
        private static readonly Color[] GuessPersonContour = { new Color32(122, 31, 61, 255), new Color32(47, 101, 144, 255) };     // [D]
        private static readonly Color[] GuessPersonInner = { new Color32(133, 40, 72, 255), new Color32(58, 116, 160, 255) };       // [D]
        private static readonly Color[] GuessPersonToast = { new Color32(122, 31, 61, 255), new Color32(47, 101, 144, 255) };       // [D] toast bodies
        private static readonly Color GuessPersonNameBand = new Color32(251, 247, 238, 255);     // [D] #34383D
        private static readonly Color GuessPersonYes = new Color32(62, 140, 108, 255);         // [D] YesTick #44AB58
        private static readonly Color GuessPersonNo = new Color32(178, 52, 62, 255);          // [D] NoTick #FE5E57
        private static readonly Color GuessPersonGreen = new Color32(122, 31, 61, 255), GuessPersonGreenLip = new Color32(84, 20, 42, 255);   // [D]
        private static readonly Color GuessPersonWhiteLip = new Color32(190, 178, 160, 255);   // [D] #9C9C9C57
        private static readonly Color GuessPersonSelect = new Color32(122, 31, 61, 255), GuessPersonSelectBack = new Color32(246, 232, 236, 255);   // [D]
        private static readonly Color GuessPersonInk = new Color32(36, 26, 38, 255);
        private const float GuessPersonBlend = .4f, GuessPersonResultDelay = 1f, GuessPersonEndDelay = 2f, GuessPersonFlipHalf = .12f;

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceGuessPersonMode(bool vsBot) { SaveStore.SetInt(GuessPersonRefKey + "mode", vsBot ? 1 : 0); }

        private void ShowReferenceGuessPerson()
        {
            const string id = "145_GUESS_THE_PERSON";
            int tier = GuessPersonRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(GuessPersonRefKey + "mode", 1) != 0;
            string key = GuessPersonRefKey + tier;
            var random = new System.Random(MotionInstant ? 145 : Environment.TickCount);
            var save = SaveStore.Load<GuessPersonRefSave>(key);
            if (save == null || save.version != 1) save = new GuessPersonRefSave { version = 1 };
            if (_guessPersonRef == null || _guessPersonRef.Tier != tier || _guessPersonRef.VsBot != vsBot)
            {
                _guessPersonRef = null;
                try { if (save.secret != null && save.vsBot == vsBot && save.tier == tier) _guessPersonRef = GuessPersonRefGame.FromSave(save); }
                catch (ArgumentException) { _guessPersonRef = null; }
            }
            if (_guessPersonRef == null || _guessPersonRef.IsOver)
            {
                _guessPersonRef = new GuessPersonRefGame(tier, vsBot, save.nextStarter, random);
                save.counted = false;
            }
            _guessPersonRef.WriteTo(save); SaveStore.Write(key, save);
            GuessPersonScreen(_guessPersonRef, save, key, random, false);
        }

        private float GuessPersonUnit { get { return ReviewHeight / 600f; } }

        // One board screen. viewer: the chooser, the current player, or the bot while it plays.
        private void GuessPersonScreen(GuessPersonRefGame game, GuessPersonRefSave save, string key, System.Random random, bool passed)
        {
            int session = ++_screenSession;
            const string id = "145_GUESS_THE_PERSON";
            bool vsBot = game.VsBot;
            float H = ReviewHeight, k = GuessPersonUnit, mid = H / 2;
            bool choosing = game.Phase == GuessPersonRefGame.Choose;
            int viewer = choosing ? game.Chooser : game.Current;
            var page = WordKitPage(PaperPage, "Reference.GuessPerson");
            var backdrop = VersusPagePaint(page, "GuessPerson.PageColour", PaperPage);
            Action leave = () => BackToLobby(id);
            _back = leave;

            // Header: back arrow and a plate each for the two sides and the difficulty (paper look).
            Func<int, int, Text[]> header = (leftScore, rightScore) =>
            {
                PaperGameIconButton(page, "GuessPerson.HeaderBack", "PaperBack", 8, 40, 84, 40, PaperText, leave);
                string tierWord = PaperMeSentence(Loc.T(SortDifficultyNames[Mathf.Clamp(game.Tier, 0, SortDifficultyNames.Length - 1)]));
                var figures = WordKitHeader(page, new[] { PaperT(vsBot ? "You" : "Red", vsBot ? "YOU" : "RED"), tierWord, PaperT(vsBot ? "Bot" : "Blue", vsBot ? "BOT" : "BLUE") },
                    new[] { leftScore.ToString(), "VS", rightScore.ToString() }, new[] { PaperAccent, PaperText2, (Color)new Color32(47, 101, 144, 255) },
                    new[] { 130f, 130f, 130f }, null, 40, 80);
                return new[] { figures[0], figures[2] };
            };

            // Friend games hide the board until the right player holds the phone ([D] message screen #DE8E6E).
            if (!vsBot && !passed && !game.IsOver)
            {
                header(save.redWins, save.blueWins);
                string who = viewer == 0 ? "RED" : "BLUE";
                string heading = choosing ? (viewer == 0 ? "RED, pick your secret person" : "Pass the phone to BLUE") : "Pass the phone to " + who;
                string body = choosing ? "Keep the screen hidden from your friend." : "No peeking at the other board!";
                GuessPersonPassCard(session, page, heading, body, () => GuessPersonScreen(game, save, key, random, true));
                Debug.Log("ReferenceGuessPerson pass viewer=" + (viewer == 0 ? "red" : "blue") + " phase=" + game.Phase);
                return;
            }

            // ---- board [D GridLayout 64.51 x 100, spacing 5 / -14.3, scale 0.75] ----
            float cardW = 48.15f * k, cardH = 62.5f * k, pitchX = 52.1f * k, pitchY = 64.3f * k;
            float boardW = pitchX * 4 + cardW, boardX = 360 - boardW / 2, boardY = Mathf.Max(46 * k, 140);
            if (boardW > 700) { float s = 700 / boardW; cardW *= s; cardH *= s; pitchX *= s; pitchY *= s; boardW = 700; boardX = 10; }
            int boardOwner = viewer;
            var tray = Panel(page, new Color32(226, 218, 200, 255)); tray.name = "GuessPerson.Tray"; tray.GetComponent<Image>().raycastTarget = false;
            Place(tray, boardX - 16, boardY - 16, boardW + 32, pitchY * 5 + cardH + 32); ReviewPlate(tray, new Color32(226, 218, 200, 255), 34);
            var trayEdge = Panel(tray, new Color32(190, 178, 160, 255)); trayEdge.GetComponent<Image>().raycastTarget = false; trayEdge.name = "GuessPerson.TrayEdge";
            Place(trayEdge, 0, 0, boardW + 32, pitchY * 5 + cardH + 32); ReviewPlate(trayEdge, new Color32(190, 178, 160, 255), 34);
            var trayFill = Panel(trayEdge, new Color32(226, 218, 200, 255)); trayFill.GetComponent<Image>().raycastTarget = false;
            Place(trayFill, 3, 3, boardW + 26, pitchY * 5 + cardH + 26); ReviewPlate(trayFill, new Color32(226, 218, 200, 255), 31);
            var cards = new RectTransform[GuessPersonRefGame.Cards];
            int picked = -1;     // choosing / guessing selection
            bool guessMode = false, inputOpen = false;
            Action<int> tapCard = null;
            Action refreshButtons = null;
            Func<int, Vector2> cardPos = c => new Vector2(boardX + (c % 5) * pitchX, boardY + (c / 5) * pitchY);
            for (int c = 0; c < GuessPersonRefGame.Cards; c++)
            {
                var at = cardPos(c); int card = c;
                bool down = !choosing && !game.IsOpen(boardOwner, c);
                cards[c] = GuessPersonCard(page, "GuessPerson.Card." + c, c, boardOwner, at.x, at.y, cardW, cardH, down, true);
                var btn = cards[c].GetComponent<Button>(); btn.onClick.AddListener(() => { if (tapCard != null) tapCard(card); });
            }
            Action<int> markPicked = c =>
            {
                for (int i = 0; i < cards.Length; i++) { var ring = cards[i].Find("Selected"); if (ring != null) ring.gameObject.SetActive(i == c); }
            };

            // ---- own secret mini card [I] ----
            int mine = vsBot ? game.Secret(0) : game.Secret(viewer);
            if (mine >= 0 && !choosing)
            {
                float mw = 30 * k, mh = 39 * k;
                GuessPersonCard(page, "GuessPerson.Mine", mine, vsBot ? 0 : viewer, 720 - mw - 12, 6, mw, mh, false, false);
            }

            var scores = header(vsBot ? save.youWins : save.redWins, vsBot ? save.botWins : save.blueWins);

            Func<string> state = () => "phase=" + (game.IsOver ? "over" : choosing ? "choose" : "play") + " mode=" + (vsBot ? "bot" : "friend") + " tier=" + game.Tier
                + " turn=" + (game.IsOver ? "over" : vsBot ? (game.Current == 0 ? "you" : "bot") : (game.Current == 0 ? "red" : "blue"))
                + " viewer=" + viewer + " open=" + game.OpenCount(boardOwner) + " asked=" + (game.Asked ? 1 : 0) + " question=" + game.LastQuestion
                + " answer=" + (game.LastAnswer ? "yes" : "no") + " secretChosen=" + (game.Secret(0) >= 0 ? 1 : 0) + " winner=" + game.Winner + " turns=" + game.Turns;
            Action persist = () => { game.WriteTo(save); SaveStore.Write(key, save); };

            // ---- message / answer card [D SelectPopup 198 x 63 u at -181.7, AnswerPopup 265 x 63 u at -187] ----
            float infoW = Mathf.Min(700, 265 * k), infoH = 63 * k, infoCY = mid + 187 * k;
            var info = Panel(page, PaperSurface); info.name = "GuessPerson.Info"; info.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(info, 360 - infoW / 2, infoCY - infoH / 2, infoW, infoH); ReviewPlate(info, PaperSurface, 14 * k); GrapeDrop(info, 4);
            var infoText = ReviewText(info, "", 16, 6, infoW - 32, infoH * .62f, Mathf.RoundToInt(11.5f * k), PaperText);
            infoText.alignment = TextAnchor.MiddleCenter; infoText.resizeTextForBestFit = true; infoText.resizeTextMinSize = 16; infoText.resizeTextMaxSize = Mathf.RoundToInt(11.5f * k);
            infoText.name = "GuessPerson.BannerText"; infoText.supportRichText = true;
            var answerRow = new GameObject("GuessPerson.AnswerRow", typeof(RectTransform)).GetComponent<RectTransform>();
            answerRow.SetParent(info, false); Place(answerRow, 0, infoH * .55f, infoW, infoH * .42f);
            var tick = new GameObject("Tick", typeof(RectTransform), typeof(CanvasRenderer), typeof(GuessPersonFaceGraphic)).GetComponent<GuessPersonFaceGraphic>();
            tick.transform.SetParent(answerRow, false); tick.raycastTarget = false;
            float tickS = infoH * .36f; Place(tick.rectTransform, infoW / 2 - tickS * 1.6f, infoH * .02f, tickS, tickS);
            var answerWord = ReviewText(answerRow, "", infoW / 2 - tickS * .4f, 0, infoW / 2, infoH * .42f, Mathf.RoundToInt(15 * k), GuessPersonYes);
            answerWord.alignment = TextAnchor.MiddleLeft;
            info.gameObject.SetActive(false);
            Action<string> showInfo = text =>
            {
                info.gameObject.SetActive(!string.IsNullOrEmpty(text)); answerRow.gameObject.SetActive(false);
                Place(infoText.rectTransform, 16, 0, infoW - 32, infoH);
                infoText.text = Loc.T(text ?? "");
            };
            Action<int, bool> showAnswer = (q, yes) =>
            {
                info.gameObject.SetActive(true); answerRow.gameObject.SetActive(true);
                Place(infoText.rectTransform, 16, 4, infoW - 32, infoH * .52f);
                infoText.text = Loc.T(GuessPersonRefGame.QuestionText[q]);
                tick.Person = yes ? GuessPersonFaceGraphic.IconTick : GuessPersonFaceGraphic.IconCross; tick.color = yes ? GuessPersonYes : GuessPersonNo; tick.SetVerticesDirty();
                answerWord.text = Loc.T(yes ? "YES" : "NO"); answerWord.color = yes ? GuessPersonYes : GuessPersonNo;
            };
            Action showLast = () =>
            {
                if (choosing) { showInfo(vsBot ? "Pick the person the bot has to find" : "Pick the person your friend has to find"); return; }
                if (game.Asked && game.LastQuestion >= 0) { showAnswer(game.LastQuestion, game.LastAnswer); return; }
                showInfo(null);
            };

            // ---- toast in the player colour [D ToastNotification at -116 u] ----
            float lastToast = -10;
            Action<string> toast = text =>
            {
                if (!MotionInstant && Time.unscaledTime - lastToast < 1.4f) return;
                lastToast = Time.unscaledTime;
                var old = page.Find("GuessPerson.Toast"); if (old != null) Destroy(old.gameObject);
                var t = new GameObject("GuessPerson.Toast", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                t.SetParent(page, false); float tw = 660, th = 34 * k; Place(t, 30, mid + 116 * k - th / 2, tw, th);
                var body = Panel(t, GuessPersonToast[viewer]); Stretch(body); ReviewPlate(body, GuessPersonToast[viewer], th / 2); body.GetComponent<Image>().raycastTarget = false;
                var label = ReviewText(t, Loc.T(text), 20, 0, tw - 40, th, Mathf.RoundToInt(10 * k), Color.white); label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = Mathf.RoundToInt(10 * k);
                if (MotionInstant) { Destroy(t.gameObject, 1f); return; }
                UiMotion.Pop(t, 0, .2f);
                StartCoroutine(ShellFadeAway(t.GetComponent<CanvasGroup>(), 1.4f, .3f));   // [D] close delay 1.0 s + fade
            };

            Action<int, bool> flipView = (c, down) =>
            {
                var card = cards[c]; if (card == null) return;
                Action swap = () =>
                {
                    var face = card.Find("Front"); var back = card.Find("Back");
                    if (face != null) face.gameObject.SetActive(!down); if (back != null) back.gameObject.SetActive(down);
                };
                if (MotionInstant) { swap(); return; }
                VersusAnimate(session, 0, GuessPersonFlipHalf, t => { if (card != null) card.localScale = new Vector3(1 - t, 1, 1); }, () =>
                {
                    swap();
                    VersusAnimate(session, 0, GuessPersonFlipHalf, t => { if (card != null) card.localScale = new Vector3(t, 1, 1); }, () => { if (card != null) card.localScale = Vector3.one; });
                });
            };

            // ---- buttons [D white category buttons with picture icons, centred action button] ----
            float bw = 54 * k, bh = 38 * k, gap = 8 * k;
            if (bw * 4 + gap * 3 > 660) { float s = 660 / (bw * 4 + gap * 3); bw *= s; bh *= s; gap *= s; }
            float row1Y = mid + 158 * k, row2Y = row1Y + bh + gap * 1.6f, row3Y = Mathf.Min(row2Y + bh + gap * 2.2f, H - 40 - 35 * k);
            var categoryButtons = new List<Button>();
            Action<int> openCategory = null;
            int[] row1 = { GuessPersonRefGame.Gender, GuessPersonRefGame.Eyes, GuessPersonRefGame.HairLength, GuessPersonRefGame.HairColor };
            int[] row2 = { GuessPersonRefGame.Skin, GuessPersonRefGame.Accessories, GuessPersonRefGame.FacialHair };
            for (int row = 0; row < 2; row++)
            {
                int[] items = row == 0 ? row1 : row2;
                float total = items.Length * bw + (items.Length - 1) * gap, x0 = 360 - total / 2;
                for (int i = 0; i < items.Length; i++)
                {
                    int category = items[i];
                    var b = GuessPersonLip(page, "GuessPerson.Category." + category, "", PaperSurface, GuessPersonWhiteLip,
                        x0 + i * (bw + gap), row == 0 ? row1Y : row2Y, bw, bh, () => { if (openCategory != null) openCategory(category); }, 20);
                    var icon = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(GuessPersonFaceGraphic)).GetComponent<GuessPersonFaceGraphic>();
                    icon.transform.SetParent(b.transform, false); icon.raycastTarget = false; icon.Person = GuessPersonFaceGraphic.IconCategory + category; icon.color = Color.white;
                    Place(icon.rectTransform, (bw - bh * .8f) / 2, bh * .1f, bh * .8f, bh * .8f);
                    categoryButtons.Add(b);
                }
            }
            Action pass = null, guess = null, undo = null, confirm = null;
            Button cancelGuess = null;
            float aw = 80 * k, ah = 35 * k, sw = 52 * k, sh = 30 * k;
            var passButton = GuessPersonLip(page, "GuessPerson.Pass", "PASS", GuessPersonGreen, GuessPersonGreenLip, 360 - aw / 2, row3Y, aw, ah, () => { if (pass != null) pass(); }, Mathf.RoundToInt(13 * k));
            var confirmButton = GuessPersonLip(page, "GuessPerson.Confirm", "OK", GuessPersonGreen, GuessPersonGreenLip, 360 - aw / 2, row3Y, aw, ah, () => { if (confirm != null) confirm(); }, Mathf.RoundToInt(13 * k));
            var guessButton = GuessPersonLip(page, "GuessPerson.Guess", "GUESS", PaperSurface, GuessPersonWhiteLip, 360 - aw / 2 - gap * 2 - sw, row3Y + (ah - sh) / 2, sw, sh, () => { if (guess != null) guess(); }, Mathf.RoundToInt(9 * k));
            var undoButton = GuessPersonLip(page, "GuessPerson.Undo", "UNDO", PaperSurface, GuessPersonWhiteLip, 360 + aw / 2 + gap * 2, row3Y + (ah - sh) / 2, sw, sh, () => { if (undo != null) undo(); }, Mathf.RoundToInt(9 * k));
            foreach (var b in new[] { guessButton, undoButton }) { var t = b.GetComponentInChildren<Text>(); if (t != null) t.color = PaperText; }
            cancelGuess = GuessPersonLip(page, "GuessPerson.CancelGuess", "BACK", PaperSurface, GuessPersonWhiteLip, 360 - aw / 2 - gap * 2 - sw, row3Y + (ah - sh) / 2, sw, sh, () =>
            {
                guessMode = false; picked = -1; markPicked(-1); showLast(); refreshButtons();
            }, Mathf.RoundToInt(9 * k));
            var cancelText = cancelGuess.GetComponentInChildren<Text>(); if (cancelText != null) cancelText.color = PaperText;
            Action<Button, bool> enable = (b, on) =>
            {
                b.interactable = on;
                UiMotion.Ensure<CanvasGroup>(b.transform.parent.gameObject).alpha = on ? 1 : .45f;
            };
            // [D] Pass button: white while no question was asked, green once it can be pressed.
            Action<Button, bool> paintPass = (b, ready) =>
            {
                b.image.color = ready ? GuessPersonGreen : PaperSurface;
                var lip = b.transform.parent.GetChild(0).GetComponent<Image>(); if (lip != null) lip.color = ready ? GuessPersonGreenLip : GuessPersonWhiteLip;
                var t = b.GetComponentInChildren<Text>(); if (t != null) t.color = ready ? Color.white : PaperText;
            };
            refreshButtons = () =>
            {
                bool humanTurn = inputOpen && !game.IsOver && !choosing && !game.IsBotTurn;
                bool answerShown = info.gameObject.activeSelf;
                foreach (var b in categoryButtons) { b.transform.parent.gameObject.SetActive(!choosing && !answerShown); enable(b, humanTurn && !game.Asked && !guessMode); }
                passButton.transform.parent.gameObject.SetActive(!choosing && !guessMode); paintPass(passButton, humanTurn && game.CanPass); passButton.interactable = humanTurn && game.CanPass;
                undoButton.transform.parent.gameObject.SetActive(!choosing && !guessMode); enable(undoButton, humanTurn && game.CanUndo);
                guessButton.transform.parent.gameObject.SetActive(!choosing && !guessMode); enable(guessButton, humanTurn);
                confirmButton.transform.parent.gameObject.SetActive(choosing || guessMode); enable(confirmButton, inputOpen && picked >= 0);
                var label = confirmButton.GetComponentInChildren<Text>();
                if (label != null) label.text = Loc.T(guessMode ? "GUESS" : "OK");
                cancelGuess.transform.parent.gameObject.SetActive(guessMode);
            };

            // ---- options popup [D overlay #00000089, 234 x 205 u card, red #BD6262 close disc] ----
            Action<int> ask = null;
            openCategory = category =>
            {
                if (session != _screenSession || !inputOpen || game.Asked || guessMode) return;
                var old = page.Find("GuessPerson.Popup"); if (old != null) Destroy(old.gameObject);
                var popup = Panel(page, new Color(0, 0, 0, 137 / 255f)); popup.name = "GuessPerson.Popup"; Stretch(popup); popup.GetComponent<Image>().raycastTarget = true;
                Action close = () => { var p = page.Find("GuessPerson.Popup"); if (p != null) Destroy(p.gameObject); _back = leave; };
                var dismiss = popup.gameObject.AddComponent<Button>(); dismiss.transition = Selectable.Transition.None; dismiss.onClick.AddListener(() => close());
                var options = new List<int>();
                for (int q = 0; q < GuessPersonRefGame.QuestionCount; q++) if (GuessPersonRefGame.Questions[q, 0] == category) options.Add(q);
                float pw = Mathf.Min(680, 234 * k), ph = 205 * k * (options.Count > 3 ? 1 : .8f);
                var sheet = Panel(popup, PaperSurface); sheet.GetComponent<Image>().raycastTarget = true;
                PlaceCentered(sheet, 360 - pw / 2, mid + 9 * k - ph / 2, pw, ph); ReviewPlate(sheet, PaperSurface, 16 * k);
                var head = ReviewText(sheet, Loc.T(GuessPersonRefGame.CategoryNames[category]), 20, 10 * k, pw - 40, 24 * k, Mathf.RoundToInt(13 * k), PaperText); head.alignment = TextAnchor.MiddleCenter;
                int cols = options.Count == 4 ? 2 : Mathf.Min(3, options.Count), rows = (options.Count + cols - 1) / cols;
                float tile = Mathf.Min((pw - 20 * k) / cols - 8 * k, (ph - 44 * k) / rows - 8 * k);
                for (int i = 0; i < options.Count; i++)
                {
                    int q = options[i]; int col = i % cols, row = i / cols;
                    int inRow = Mathf.Min(cols, options.Count - row * cols);
                    float x = pw / 2 - (inRow * (tile + 8 * k) - 8 * k) / 2 + col * (tile + 8 * k), y = 40 * k + row * (tile + 8 * k);
                    var b = GuessPersonLip(sheet, "GuessPerson.Option." + q, "", new Color32(243, 236, 222, 255), GuessPersonWhiteLip, x, y, tile, tile, () => { close(); if (ask != null) ask(q); }, 10);
                    var icon = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(GuessPersonFaceGraphic)).GetComponent<GuessPersonFaceGraphic>();
                    icon.transform.SetParent(b.transform, false); icon.raycastTarget = false; icon.Person = GuessPersonFaceGraphic.IconOption + q; icon.color = Color.white;
                    Place(icon.rectTransform, tile * .14f, tile * .06f, tile * .72f, tile * .66f);
                    var label = ReviewText(b.transform, Loc.T(GuessPersonRefGame.OptionLabel[q]), 4, tile * .7f, tile - 8, tile * .26f, Mathf.RoundToInt(8 * k), GuessPersonInk);
                    label.alignment = TextAnchor.MiddleCenter; label.resizeTextForBestFit = true; label.resizeTextMinSize = 12; label.resizeTextMaxSize = Mathf.RoundToInt(8 * k);
                }
                // [D] ButtonClose: red disc 37 u (x 0.9) with a white X at (+104.5, +79.9).
                float cd = 33 * k;
                var closeBtn = ReviewButton(sheet, "GuessPerson.PopupClose", "", new Color32(122, 31, 61, 255), close, pw - cd * .7f, -cd * .3f, cd, cd);
                closeBtn.image.sprite = ReviewDisc(); closeBtn.image.type = Image.Type.Simple; closeBtn.transition = Selectable.Transition.None;
                for (int i = 0; i < 2; i++)
                {
                    var bar = Panel(closeBtn.transform, Color.white); bar.GetComponent<Image>().raycastTarget = false;
                    PlaceCentered(bar, cd / 2 - cd * .27f, cd / 2 - cd * .055f, cd * .54f, cd * .11f); ReviewPlate(bar, Color.white, cd * .055f);
                    bar.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
                }
                _back = close;
                Play(Sfx.Pop);
                if (!MotionInstant) { UiMotion.Fade(popup, .15f); UiMotion.Pop(sheet, 0, .22f); }
            };

            Action finish = null, beginTurn = null;
            // Answer reveal [D 0.3 / 0.5 / 1.0 s] on the white card at the bottom.
            Action<int, bool, Action> answerCard = (q, yes, done) =>
            {
                showAnswer(q, yes); refreshButtons();
                if (MotionInstant) { if (done != null) done(); return; }
                infoText.gameObject.SetActive(false); answerWord.gameObject.SetActive(false); tick.gameObject.SetActive(false);
                Play(Sfx.Pop); UiMotion.Pop(info, 0, .22f);
                VersusAfter(session, .3f, () => { if (infoText != null) { infoText.gameObject.SetActive(true); UiMotion.Fade(infoText, .15f); } });
                VersusAfter(session, .5f, () => { if (answerWord != null) { answerWord.gameObject.SetActive(true); UiMotion.Pop(answerWord.rectTransform, 0, .25f); Play(yes ? Sfx.Good : Sfx.Bad); } });
                VersusAfter(session, 1f, () => { if (tick != null) { tick.gameObject.SetActive(true); UiMotion.Pop(tick, 0, .2f); } if (done != null) done(); });
            };
            ask = q =>
            {
                bool answer;
                if (session != _screenSession || !game.Ask(q, out answer)) return;
                persist(); inputOpen = false; refreshButtons();
                Debug.Log("ReferenceGuessPerson ask q=" + q + " answer=" + (answer ? "yes" : "no") + " " + state());
                answerCard(q, answer, () =>
                {
                    if (session != _screenSession) return;
                    inputOpen = true; refreshButtons();
                    toast("Tap the cards that no longer fit to turn them down");
                });
            };

            tapCard = c =>
            {
                if (session != _screenSession || !inputOpen || game.IsOver) return;
                if (choosing || guessMode)
                {
                    if (!choosing && !game.IsOpen(boardOwner, c)) { toast("That card is already turned down"); return; }
                    picked = c; markPicked(c); Play(Sfx.Tap); refreshButtons();
                    if (!MotionInstant) UiMotion.Pop(cards[c], 0, .15f);
                    return;
                }
                if (game.IsBotTurn) return;
                if (!game.Asked) { toast("Ask a question with the buttons below first"); return; }
                if (!game.IsOpen(boardOwner, c)) { toast("Use UNDO to stand a card back up"); return; }
                if (!game.Flip(c))
                {
                    toast("One person is left: press GUESS");
                    if (!MotionInstant) UiMotion.Shake(cards[c]);
                    return;
                }
                persist(); Play(Sfx.Flip); flipView(c, true); refreshButtons();
                Debug.Log("ReferenceGuessPerson flip card=" + c + " " + state());
                if (game.OpenCount(boardOwner) == 1) toast("One person is left: press GUESS");
            };
            undo = () =>
            {
                if (session != _screenSession || !inputOpen) return;
                int c = game.Undo(); if (c < 0) return;
                persist(); Play(Sfx.Flip); flipView(c, false); refreshButtons();
                Debug.Log("ReferenceGuessPerson undo card=" + c + " " + state());
            };
            pass = () =>
            {
                if (session != _screenSession || !inputOpen || !game.Pass()) return;
                persist(); inputOpen = false; VersusDropTurnArc(session, page, .2f); refreshButtons();
                Debug.Log("ReferenceGuessPerson pass " + state());
                Play(Sfx.Tap);
                VersusAfter(session, MotionInstant ? 0 : .3f, () => { if (session == _screenSession) GuessPersonScreen(game, save, key, random, false); });   // [D] board transition 0.3 s
            };
            guess = () =>
            {
                if (session != _screenSession || !inputOpen) return;
                guessMode = true; picked = -1; markPicked(-1);
                if (game.OpenCount(boardOwner) == 1) for (int c = 0; c < GuessPersonRefGame.Cards; c++) if (game.IsOpen(boardOwner, c)) { picked = c; markPicked(c); }
                showInfo("Who is it? Pick a card and press GUESS");
                refreshButtons();
            };
            confirm = () =>
            {
                if (session != _screenSession || !inputOpen || picked < 0) return;
                if (choosing)
                {
                    int chooser = game.Chooser;
                    if (!game.ChooseSecret(chooser, picked)) return;
                    persist(); inputOpen = false; Play(Sfx.Good);
                    Debug.Log("ReferenceGuessPerson chose player=" + chooser + " " + state());
                    VersusAfter(session, MotionInstant ? 0 : .5f, () => { if (session == _screenSession) GuessPersonScreen(game, save, key, random, false); });
                    return;
                }
                inputOpen = false;
                game.Guess(picked); persist(); refreshButtons();
                Debug.Log("ReferenceGuessPerson guess card=" + picked + " " + state());
                VersusAfter(session, MotionInstant ? 0 : GuessPersonResultDelay, finish);
            };

            // ---- result: guessed card and the real card side by side, then the round end ----
            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                inputOpen = false; VersusDropTurnArc(session, page, 0);
                int guesser = game.Current;   // the player who guessed
                bool right = game.Winner == guesser;
                var cover = Panel(page, new Color(0, 0, 0, .7f)); cover.name = "GuessPerson.GuessResult"; Stretch(cover); cover.GetComponent<Image>().raycastTarget = true;
                string guessedLabel = vsBot ? (guesser == 0 ? "Your guess" : "Bot's guess") : (guesser == 0 ? "RED's guess" : "BLUE's guess");
                string answerLabel = vsBot ? (guesser == 0 ? "Bot's person" : "Your person") : (guesser == 0 ? "BLUE's person" : "RED's person");
                float cw = 100 * k * .9f, ch = 130 * k * .9f, cy = mid - ch / 2 - 30;
                if (cw * 2 + 60 > 700) { float s = 640f / (cw * 2); cw *= s; ch *= s; }
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? 360 - cw - 24 : 384;
                    var bg = Panel(cover, GuessPersonToast[side == 0 ? guesser : 1 - guesser]); bg.GetComponent<Image>().raycastTarget = false;
                    Place(bg, x - 14, cy - 70, cw + 28, ch + 90); ReviewPlate(bg, GuessPersonToast[side == 0 ? guesser : 1 - guesser], 24);
                    var l = ReviewText(cover, Loc.T(side == 0 ? guessedLabel : answerLabel), x - 14, cy - 62, cw + 28, 50, Mathf.RoundToInt(11 * k), Color.white); l.alignment = TextAnchor.MiddleCenter;
                    l.resizeTextForBestFit = true; l.resizeTextMinSize = 16; l.resizeTextMaxSize = Mathf.RoundToInt(11 * k);
                    GuessPersonCard(cover, side == 0 ? "GuessPerson.ResultGuess" : "GuessPerson.ResultAnswer", side == 0 ? game.Guessed : game.Secret(1 - guesser), side == 0 ? guesser : 1 - guesser, x, cy, cw, ch, false, false);
                }
                var verdict = Panel(cover, right ? GuessPersonYes : GuessPersonNo); verdict.GetComponent<Image>().raycastTarget = false;
                Place(verdict, 110, cy + ch + 50, 500, 100); ReviewPlate(verdict, right ? GuessPersonYes : GuessPersonNo, 30);
                var vt = ReviewText(verdict, Loc.T(right ? "Correct!" : "Wrong person!"), 0, 0, 500, 100, 56, Color.white); vt.alignment = TextAnchor.MiddleCenter;
                if (!MotionInstant) { UiMotion.Fade(cover, .2f); UiMotion.Pop(verdict, .35f, .3f); }
                Play(right ? Sfx.Good : Sfx.Bad);
                int outcome = game.Winner == 0 ? 1 : 2;
                if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                if (!save.counted)
                {
                    if (vsBot) { if (outcome == 1) save.youWins++; else save.botWins++; }
                    else { if (outcome == 1) save.redWins++; else save.blueWins++; }
                    save.nextStarter = 1 - game.Starter; save.counted = true; persist();
                }
                scores[0].text = (vsBot ? save.youWins : save.redWins).ToString(); scores[1].text = (vsBot ? save.botWins : save.blueWins).ToString();
                Debug.Log("ReferenceGuessPerson end outcome=" + outcome + " right=" + (right ? 1 : 0) + " " + state());
                Action playAgain = () => { _guessPersonRef = null; ShowReferenceGuessPerson(); AnalyticsNextLevel(id); };
                VersusAfter(session, MotionInstant ? 0 : GuessPersonEndDelay, () =>
                {
                    if (session == _screenSession) VersusRoundEnd("GuessPerson", outcome, vsBot, playAgain, () => BackToLobby(id));
                });
            };

            // ---- bot turn (shown on the bot's board) ----
            Action botTurn = () =>
            {
                int g = game.BotGuess(random);
                if (g >= 0)
                {
                    showInfo("The bot is ready to guess...");
                    VersusAfter(session, MotionInstant ? 0 : 1.2f, () =>
                    {
                        if (session != _screenSession) return;
                        game.Guess(g); persist();
                        Debug.Log("ReferenceGuessPerson botGuess card=" + g + " " + state());
                        VersusAfter(session, MotionInstant ? 0 : GuessPersonResultDelay, finish);
                    });
                    return;
                }
                int q = game.BotQuestion(random);
                VersusAfter(session, MotionInstant ? 0 : GuessPersonRefGame.BotQuestionDelay, () =>
                {
                    bool answer;
                    if (session != _screenSession || !game.Ask(q, out answer)) return;
                    persist();
                    Debug.Log("ReferenceGuessPerson botAsk q=" + q + " answer=" + (answer ? "yes" : "no") + " " + state());
                    answerCard(q, answer, null);
                    var flips = game.BotFlips(random);
                    float t0 = MotionInstant ? 0 : GuessPersonRefGame.BotFirstFlipDelay;
                    for (int i = 0; i < flips.Count; i++)
                    {
                        int c = flips[i];
                        VersusAfter(session, MotionInstant ? 0 : t0 + i * GuessPersonRefGame.BotFlipDelay, () =>
                        {
                            if (session != _screenSession || !game.Flip(c)) return;
                            persist(); Play(Sfx.Flip); flipView(c, true);
                        });
                    }
                    float end = MotionInstant ? 0 : t0 + flips.Count * GuessPersonRefGame.BotFlipDelay + GuessPersonRefGame.BotPassDelay;
                    VersusAfter(session, end, () =>
                    {
                        if (session != _screenSession || game.IsOver) return;
                        if (game.OpenCount(1) == 1)
                        {
                            int last = -1; for (int c = 0; c < GuessPersonRefGame.Cards; c++) if (game.IsOpen(1, c)) last = c;
                            game.Guess(last); persist();
                            Debug.Log("ReferenceGuessPerson botGuess card=" + last + " " + state());
                            VersusAfter(session, MotionInstant ? 0 : GuessPersonResultDelay, finish);
                            return;
                        }
                        game.Pass(); persist();
                        Debug.Log("ReferenceGuessPerson botPass " + state());
                        GuessPersonScreen(game, save, key, random, false);
                    });
                });
            };

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) { finish(); return; }
                if (choosing)
                {
                    inputOpen = true; showLast(); refreshButtons();
                    return;
                }
                showLast();
                if (game.IsBotTurn)
                {
                    inputOpen = false; showInfo("The bot is thinking about a question..."); refreshButtons();
                    botTurn();
                    return;
                }
                inputOpen = true; refreshButtons();
                if (!game.Asked) VersusYourTurn(session, page, viewer == 0 ? VersusArcCoral : VersusArcBlue, .2f, false);
            };

            showLast(); refreshButtons();
            VersusBlend(session, backdrop, PaperPage, GuessPersonBlend);
            Debug.Log("ReferenceGuessPerson enter " + state());
            if (game.IsOver) finish();
            else VersusAfter(session, MotionInstant ? 0 : .35f, beginTurn);
        }

        // Rounded button with a lip, inside its own holder so both show / hide together [D Bottone backgrounds].
        private Button GuessPersonLip(RectTransform parent, string name, string text, Color fill, Color lip, float x, float y, float w, float h, Action action, int fontSize)
        {
            var holder = new GameObject(name + ".Holder", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); Place(holder, x, y, w, h + 4);
            var under = Panel(holder, lip); under.GetComponent<Image>().raycastTarget = false; Place(under, 0, 4, w, h); ReviewPlate(under, lip, Mathf.Min(w, h) * .3f);
            var b = ReviewButton(holder, name, "", fill, action, 0, 0, w, h); ReviewPlate(b.GetComponent<RectTransform>(), fill, Mathf.Min(w, h) * .3f);
            var label = b.GetComponentInChildren<Text>(); label.text = Loc.T(text); label.color = Color.white; label.fontSize = fontSize;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 12; label.resizeTextMaxSize = fontSize;
            if (Art.ReferenceMenuFont != null) label.font = Art.ReferenceMenuFont;
            return b;
        }

        // [D] MessageScreen: #DE8E6E full screen, text and a white OK button.
        private void GuessPersonPassCard(int session, RectTransform page, string heading, string body, Action next)
        {
            var cover = Panel(page, new Color32(122, 31, 61, 255)); cover.name = "GuessPerson.PassCard"; Stretch(cover); cover.GetComponent<Image>().raycastTarget = true;
            float H = ReviewHeight, k = GuessPersonUnit;
            var t = ReviewText(cover, Loc.T(heading), 40, H / 2 - 103 * k - 60, 640, 120, 52, Color.white); t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 28; t.resizeTextMaxSize = 52;
            var b = ReviewText(cover, Loc.T(body), 40, H / 2 - 103 * k + 60, 640, 80, 30, new Color(1, 1, 1, .9f), false); b.alignment = TextAnchor.MiddleCenter;
            float w = 120 * k, h = 45 * k;
            var ok = GuessPersonLip(cover, "GuessPerson.Continue", "OK", Color.white, GuessPersonWhiteLip, 360 - w / 2, H / 2 + 189.6f * k - h / 2, w, h, () => { if (session == _screenSession) next(); }, Mathf.RoundToInt(16 * k));
            var label = ok.GetComponentInChildren<Text>(); if (label != null) label.color = new Color32(122, 31, 61, 255);
            if (!MotionInstant) UiMotion.Fade(cover, .2f);
        }

        // Colour chip for a question option (none when the option is not a colour).
        private static Color GuessPersonSwatch(int question)
        {
            int category = GuessPersonRefGame.Questions[question, 0], option = GuessPersonRefGame.Questions[question, 1];
            if (category == GuessPersonRefGame.Skin) return GuessPersonFaceGraphic.SkinColors[option];
            if (category == GuessPersonRefGame.Eyes) return GuessPersonFaceGraphic.EyeColors[option];
            if (category == GuessPersonRefGame.HairColor) return GuessPersonFaceGraphic.HairColors[option];
            return new Color(0, 0, 0, 0);
        }

        // A character card [D]: white rounded tile, portrait, dark name band; turned down = board-coloured tile with a contour.
        private RectTransform GuessPersonCard(Transform parent, string name, int person, int owner, float x, float y, float w, float h, bool down, bool button)
        {
            RectTransform card;
            float radius = w * 11f / 64.2f;
            if (button)
            {
                var b = ReviewButton(parent, name, "", new Color(1, 1, 1, 0), () => { }, x, y, w, h);
                b.transition = Selectable.Transition.None;
                var label = b.GetComponentInChildren<Text>(); if (label != null) Destroy(label.gameObject);
                card = b.GetComponent<RectTransform>();
            }
            else { card = Panel(parent, new Color(1, 1, 1, 0)); card.name = name; Place(card, x, y, w, h); card.GetComponent<Image>().raycastTarget = false; }
            card.pivot = new Vector2(.5f, .5f); card.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            var selected = Panel(card, GuessPersonSelect); selected.name = "Selected"; selected.GetComponent<Image>().raycastTarget = false;
            Place(selected, -w * .07f, -w * .07f, w * 1.14f, h + w * .14f); ReviewPlate(selected, GuessPersonSelect, radius * 1.3f); selected.gameObject.SetActive(false);
            var selBack = Panel(selected, GuessPersonSelectBack); selBack.GetComponent<Image>().raycastTarget = false;
            Place(selBack, w * .035f, w * .035f, w * 1.07f, h + w * .07f); ReviewPlate(selBack, GuessPersonSelectBack, radius * 1.15f);
            var shadow = Panel(card, new Color(0, 0, 0, 18 / 255f)); shadow.GetComponent<Image>().raycastTarget = false;   // [D] Shadow #00000012
            Place(shadow, w * .085f, w * .014f, w, h); ReviewPlate(shadow, new Color(0, 0, 0, 18 / 255f), radius);
            var front = new GameObject("Front", typeof(RectTransform)).GetComponent<RectTransform>(); front.SetParent(card, false); Place(front, 0, 0, w, h);
            var white = Panel(front, new Color32(251, 248, 242, 255)); white.GetComponent<Image>().raycastTarget = false; Place(white, 0, 0, w, h); ReviewPlate(white, new Color32(251, 248, 242, 255), radius);
            var mask = UiMotion.Ensure<Mask>(white.gameObject); mask.showMaskGraphic = true;
            float band = h * .2f;
            var portrait = GrapeArtSprite("People/" + person.ToString("00"));
            if (portrait != null)
            {
                // square picture standing on the name band; its transparent sides may run past the card
                float side = Mathf.Min((h - band) / .94f, w / .76f);
                var art = GrapeImage(white, "Face", portrait, Color.white);
                Place(art.rectTransform, (w - side) / 2, h - band - side, side, side);
            }
            else
            {
                var face = new GameObject("Face", typeof(RectTransform), typeof(CanvasRenderer), typeof(GuessPersonFaceGraphic)).GetComponent<GuessPersonFaceGraphic>();
                face.transform.SetParent(white, false); face.raycastTarget = false; face.Person = person; face.color = Color.white;
                Place(face.rectTransform, w * .02f, h * .02f, w * .96f, h - band - h * .015f);
            }
            var nameBand = Panel(white, GuessPersonNameBand); nameBand.GetComponent<Image>().raycastTarget = false; Place(nameBand, 0, h - band, w, band);
            var nameText = ReviewText(white, GuessPersonRefGame.People[person].Name, 0, h - band, w, band, Mathf.RoundToInt(Mathf.Clamp(band * .62f, 12, 48)), GuessPersonInk);
            nameText.alignment = TextAnchor.MiddleCenter; nameText.raycastTarget = false;
            var back = new GameObject("Back", typeof(RectTransform)).GetComponent<RectTransform>(); back.SetParent(card, false); Place(back, 0, 0, w, h);
            var contour = Panel(back, GuessPersonContour[owner]); contour.GetComponent<Image>().raycastTarget = false; Place(contour, 0, 0, w, h); ReviewPlate(contour, GuessPersonContour[owner], radius);
            float inset = w * 5f / 64.2f;
            var inner = Panel(back, GuessPersonInner[owner]); inner.GetComponent<Image>().raycastTarget = false;
            Place(inner, inset, inset, w - inset * 2, h - inset * 2); ReviewPlate(inner, GuessPersonInner[owner], Mathf.Max(2, radius - inset));
            // Card back: lighter diamond line and a centre dot on the burgundy.
            var diamond = GrapeImage(back, "Diamond", GrapeRing, new Color(1, 1, 1, .28f));
            diamond.type = Image.Type.Sliced; diamond.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, radius * .5f);
            float dm = Mathf.Min(w, h) * .62f; PlaceCentered(diamond.rectTransform, w / 2 - dm / 2, h / 2 - dm / 2, dm, dm);
            diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); diamond.raycastTarget = false;
            var dot = Panel(back, new Color(1, 1, 1, .28f)); dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            PlaceCentered(dot, w / 2 - w * .05f, h / 2 - w * .05f, w * .1f, w * .1f);
            front.gameObject.SetActive(!down); back.gameObject.SetActive(down);
            return card;
        }

        // Independent flat portraits and picture icons in the APK's style (bust, oval head, ears,
        // white eyes with a large iris, rosy nose, hair shapes, thick glasses), using its palettes.
        private sealed class GuessPersonFaceGraphic : MaskableGraphic
        {
            public const int IconTick = 1000, IconCross = 1001, IconCategory = 1100, IconOption = 1200;
            public int Person;
            // [D] palettes from the APK character art: skin index = model Skin (0 tan, 1 light, 2 dark brown).
            public static readonly Color[] SkinColors = { new Color32(255, 169, 113, 255), new Color32(253, 217, 201, 255), new Color32(147, 73, 53, 255) };
            private static readonly Color[] SkinShade = { new Color32(255, 150, 92, 255), new Color32(253, 201, 185, 255), new Color32(130, 66, 48, 255) };
            private static readonly Color[] SkinNose = { new Color32(245, 138, 78, 255), new Color32(255, 164, 149, 255), new Color32(123, 56, 38, 255) };
            public static readonly Color[] EyeColors = { new Color32(80, 144, 200, 255), new Color32(90, 139, 81, 255), new Color32(143, 83, 39, 255), new Color32(30, 30, 30, 255) };
            private static readonly Color[] EyeShade = { new Color32(64, 115, 160, 255), new Color32(72, 111, 65, 255), new Color32(99, 57, 27, 255), new Color32(0, 0, 0, 255) };
            public static readonly Color[] HairColors = { new Color32(106, 60, 10, 255), new Color32(36, 36, 40, 255), new Color32(255, 196, 56, 255), new Color32(204, 204, 226, 255), new Color32(213, 99, 40, 255) };
            private static readonly Color[] Shirts = { new Color32(61, 191, 253, 255), new Color32(80, 144, 200, 255), new Color32(115, 101, 137, 255), new Color32(239, 117, 5, 255),
                new Color32(141, 196, 76, 255), new Color32(187, 68, 67, 255), new Color32(255, 196, 56, 255), new Color32(64, 51, 71, 255), new Color32(222, 105, 158, 255), new Color32(82, 160, 140, 255) };
            private static readonly Color Ink = new Color32(64, 51, 71, 255);          // [D] glasses / outline ink #403347

            private Rect _r;
            private Vector2 M(float x, float y) { return new Vector2(_r.xMin + x * _r.width, _r.yMin + y * _r.height); }
            private void Poly(VertexHelper vh, Vector2[] unit, Color c)
            {
                int start = vh.currentVertCount; Vector2 centre = Vector2.zero;
                foreach (var p in unit) centre += p; centre /= unit.Length;
                vh.AddVert(M(centre.x, centre.y), c, Vector2.zero);
                for (int i = 0; i < unit.Length; i++) vh.AddVert(M(unit[i].x, unit[i].y), c, Vector2.zero);
                for (int i = 0; i < unit.Length; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % unit.Length);
            }
            private void Ellipse(VertexHelper vh, float cx, float cy, float rx, float ry, Color c, float a0 = 0, float a1 = 360)
            {
                int seg = 28; var pts = new List<Vector2>();
                bool full = a1 - a0 >= 359.9f;
                for (int i = 0; i <= seg; i++) { float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad; pts.Add(new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry)); }
                if (full) pts.RemoveAt(pts.Count - 1);
                Poly(vh, pts.ToArray(), c);
            }
            private void RoundBox(VertexHelper vh, float x0, float y0, float x1, float y1, float rx, float ry, Color c)
            {
                rx = Mathf.Min(rx, (x1 - x0) / 2); ry = Mathf.Min(ry, (y1 - y0) / 2);
                var pts = new List<Vector2>();
                float[,] cs = { { x1 - rx, y1 - ry }, { x0 + rx, y1 - ry }, { x0 + rx, y0 + ry }, { x1 - rx, y0 + ry } };
                for (int q = 0; q < 4; q++) for (int i = 0; i <= 6; i++) { float a = (q * 90 + i * 15) * Mathf.Deg2Rad; pts.Add(new Vector2(cs[q, 0] + Mathf.Cos(a) * rx, cs[q, 1] + Mathf.Sin(a) * ry)); }
                Poly(vh, pts.ToArray(), c);
            }
            private void Bar(VertexHelper vh, Vector2 a, Vector2 b, float t, Color c)
            {
                Vector2 pa = M(a.x, a.y), pb = M(b.x, b.y), d = (pb - pa).normalized, n = new Vector2(-d.y, d.x) * t * _r.width * .5f;
                int s = vh.currentVertCount;
                vh.AddVert(pa - n, c, Vector2.zero); vh.AddVert(pa + n, c, Vector2.zero); vh.AddVert(pb + n, c, Vector2.zero); vh.AddVert(pb - n, c, Vector2.zero);
                vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s, s + 2, s + 3);
            }
            private void Ring(VertexHelper vh, float cx, float cy, float rx, float ry, float t, Color c)
            {
                int start = vh.currentVertCount, seg = 28;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2 / seg;
                    vh.AddVert(M(cx + Mathf.Cos(a) * (rx - t), cy + Mathf.Sin(a) * (ry - t)), c, Vector2.zero);
                    vh.AddVert(M(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry), c, Vector2.zero);
                    if (i > 0) { int k = start + i * 2; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
                }
            }
            private void GlassRim(VertexHelper vh, float cx, float cy, float w, float h, float t, Color c)
            {
                RoundBox(vh, cx - w / 2, cy - h / 2, cx + w / 2, cy - h / 2 + t, t, t * .6f, c);
                RoundBox(vh, cx - w / 2, cy + h / 2 - t, cx + w / 2, cy + h / 2, t, t * .6f, c);
                RoundBox(vh, cx - w / 2, cy - h / 2, cx - w / 2 + t * .8f, cy + h / 2, t * .5f, t, c);
                RoundBox(vh, cx + w / 2 - t * .8f, cy - h / 2, cx + w / 2, cy + h / 2, t * .5f, t, c);
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                _r = rectTransform.rect;
                if (Person == IconTick)
                {
                    Bar(vh, new Vector2(.12f, .5f), new Vector2(.4f, .2f), .2f, color); Bar(vh, new Vector2(.36f, .2f), new Vector2(.9f, .82f), .2f, color);
                    return;
                }
                if (Person == IconCross)
                {
                    Bar(vh, new Vector2(.18f, .18f), new Vector2(.82f, .82f), .2f, color); Bar(vh, new Vector2(.18f, .82f), new Vector2(.82f, .18f), .2f, color);
                    return;
                }
                if (Person >= IconOption) { Option(vh, Person - IconOption); return; }
                if (Person >= IconCategory) { Category(vh, Person - IconCategory); return; }
                var p = GuessPersonRefGame.People[Mathf.Clamp(Person, 0, GuessPersonRefGame.People.Length - 1)];
                Portrait(vh, p.Gender, p.Skin, p.Eyes, p.HairLength, p.HairColor, p.Accessories, p.FacialHair, Shirts[(Person * 7 + 3) % Shirts.Length], Person);
            }

            private void Portrait(VertexHelper vh, int gender, int skinIndex, int eyes, int hairLength, int hairColor, int acc, int facial, Color shirt, int seed)
            {
                Color skin = SkinColors[skinIndex], shade = SkinShade[skinIndex], nose = SkinNose[skinIndex];
                Color hair = hairColor >= 0 ? HairColors[hairColor] : HairColors[0];
                Color hairDark = Color.Lerp(hair, Color.black, .18f);
                bool woman = gender == 1;
                float hx = .5f, hy = .58f, hw = .21f, hh = .27f;          // head: tall rounded box
                // long hair behind the shoulders
                if (hairLength == 2) RoundBox(vh, hx - hw - .07f, woman ? .1f : .26f, hx + hw + .07f, hy + hh + .03f, .2f, .2f, hairDark);
                // bust and collar
                Ellipse(vh, .5f, .0f, .44f, .3f, shirt, 0, 180);
                RoundBox(vh, .41f, .18f, .59f, .36f, .04f, .04f, shade);
                Ellipse(vh, .5f, .27f, .1f, .07f, Color.Lerp(shirt, Color.white, .55f), 180, 360);
                // ears
                Ellipse(vh, hx - hw, hy - .02f, .05f, .065f, nose); Ellipse(vh, hx + hw, hy - .02f, .05f, .065f, nose);
                // head
                RoundBox(vh, hx - hw, hy - hh, hx + hw, hy + hh, hw * .95f, hh * .55f, skin);
                // beard
                if (facial == 2)
                {
                    Color b = hairColor == 3 ? HairColors[3] : hairDark;
                    RoundBox(vh, hx - hw, hy - hh - .02f, hx + hw, hy - .06f, hw * .9f, .12f, b);
                    Ellipse(vh, hx, hy - .13f, .06f, .035f, skin);
                }
                // hair on top
                if (hairLength >= 1)
                {
                    Ellipse(vh, hx, hy + hh * .35f, hw + .03f, hh * .72f, hair, -8, 188);
                    Ellipse(vh, hx + ((seed % 2 == 0) ? -.07f : .07f), hy + hh * .62f, hw * .75f, hh * .25f, hair);
                    if (hairLength == 2)
                    {
                        RoundBox(vh, hx - hw - .05f, hy - hh * .8f, hx - hw + .045f, hy + hh * .55f, .05f, .05f, hair);
                        RoundBox(vh, hx + hw - .045f, hy - hh * .8f, hx + hw + .05f, hy + hh * .55f, .05f, .05f, hair);
                    }
                }
                // eyes: white almond with a large iris and a highlight
                float ey = hy + .02f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float ex = hx + side * .085f;
                    Ellipse(vh, ex, ey, .058f, .042f, Color.white);
                    Ellipse(vh, ex - side * .012f, ey - .004f, .034f, .036f, EyeColors[eyes]);
                    Ellipse(vh, ex - side * .012f, ey - .004f, .018f, .02f, EyeShade[eyes]);
                    Ellipse(vh, ex - side * .002f, ey + .012f, .009f, .009f, Color.white);
                    Color brow = hairLength == 0 ? Color.Lerp(skin, Color.black, .45f) : hairDark;
                    Bar(vh, new Vector2(ex - .04f, ey + .068f), new Vector2(ex + .04f, ey + .072f), woman ? .016f : .026f, brow);
                    if (woman) Bar(vh, new Vector2(ex + side * .05f, ey + .018f), new Vector2(ex + side * .068f, ey + .035f), .012f, Ink);
                }
                // nose and cheeks
                Ellipse(vh, hx, hy - .055f, .03f, .025f, nose);
                if (woman) { Ellipse(vh, hx - .13f, hy - .07f, .028f, .018f, new Color(nose.r, nose.g, nose.b, .6f)); Ellipse(vh, hx + .13f, hy - .07f, .028f, .018f, new Color(nose.r, nose.g, nose.b, .6f)); }
                // moustache
                if (facial >= 1)
                {
                    Color mo = hairColor == 3 ? HairColors[3] : (hairColor < 0 ? new Color32(36, 36, 40, 255) : hairDark);
                    RoundBox(vh, hx - .085f, hy - .12f, hx + .085f, hy - .08f, .03f, .02f, mo);
                }
                // mouth
                Ellipse(vh, hx, hy - .13f, .045f, .022f, woman ? (Color)new Color32(219, 74, 92, 255) : (Color)new Color32(120, 40, 40, 255), 180, 360);
                // glasses [D thick dark frames]
                if ((acc & 1) != 0)
                {
                    GlassRim(vh, hx - .088f, ey, .145f, .1f, .022f, Ink); GlassRim(vh, hx + .088f, ey, .145f, .1f, .022f, Ink);
                    Bar(vh, new Vector2(hx - .02f, ey + .01f), new Vector2(hx + .02f, ey + .01f), .02f, Ink);
                }
                // hat
                if ((acc & 2) != 0)
                {
                    Color hat = Shirts[(seed + 5) % Shirts.Length], band = Color.Lerp(hat, Color.black, .25f);
                    RoundBox(vh, hx - hw * .82f, hy + hh * .55f, hx + hw * .82f, hy + hh + .1f, .08f, .06f, hat);
                    RoundBox(vh, hx - hw * .82f, hy + hh * .55f, hx + hw * .82f, hy + hh * .72f, .01f, .01f, band);
                    Ellipse(vh, hx, hy + hh * .55f, hw + .1f, .035f, hat);
                }
                // jewellery: earrings and a necklace
                if ((acc & 4) != 0)
                {
                    Color gold = new Color32(254, 193, 62, 255);
                    Ellipse(vh, hx - hw - .005f, hy - .09f, .02f, .02f, gold); Ellipse(vh, hx + hw + .005f, hy - .09f, .02f, .02f, gold);
                    for (int i = 0; i < 7; i++) { float a = Mathf.PI * (1.12f + .76f * i / 6f); Ellipse(vh, .5f + Mathf.Cos(a) * .11f, .3f + Mathf.Sin(a) * .07f, .014f, .014f, gold); }
                }
            }

            // [D] category icons: gender figures, eye outline, hair cap, hair-colour stripes, split face, glasses, moustache.
            private void Category(VertexHelper vh, int category)
            {
                switch (category)
                {
                    case GuessPersonRefGame.Gender:
                        Ellipse(vh, .3f, .78f, .1f, .1f, new Color32(213, 98, 39, 255)); Poly(vh, new[] { new Vector2(.3f, .66f), new Vector2(.44f, .18f), new Vector2(.16f, .18f) }, new Color32(213, 98, 39, 255));
                        Ellipse(vh, .7f, .78f, .1f, .1f, new Color32(66, 135, 194, 255)); Poly(vh, new[] { new Vector2(.56f, .64f), new Vector2(.84f, .64f), new Vector2(.7f, .16f) }, new Color32(66, 135, 194, 255));
                        break;
                    case GuessPersonRefGame.Eyes:
                        Ring(vh, .5f, .5f, .42f, .26f, .05f, new Color32(187, 187, 187, 255)); Ellipse(vh, .5f, .5f, .17f, .17f, new Color32(80, 144, 200, 255)); Ellipse(vh, .5f, .5f, .08f, .08f, new Color32(64, 115, 160, 255));
                        break;
                    case GuessPersonRefGame.HairLength:
                        Ellipse(vh, .5f, .45f, .38f, .42f, new Color32(241, 156, 99, 255), 0, 180);
                        RoundBox(vh, .12f, .1f, .24f, .5f, .05f, .05f, new Color32(241, 156, 99, 255)); RoundBox(vh, .76f, .1f, .88f, .5f, .05f, .05f, new Color32(241, 156, 99, 255));
                        break;
                    case GuessPersonRefGame.HairColor:
                        for (int i = 0; i < 5; i++) RoundBox(vh, .12f + i * .155f, .2f, .26f + i * .155f, .8f, .04f, .04f, HairColors[(i + 2) % 5]);
                        break;
                    case GuessPersonRefGame.Skin:
                        Ellipse(vh, .5f, .5f, .38f, .42f, SkinColors[0]);
                        Ellipse(vh, .5f, .5f, .38f, .42f, SkinColors[1], 110, 250);
                        Ellipse(vh, .5f, .5f, .38f, .42f, SkinColors[2], -70, 70);
                        break;
                    case GuessPersonRefGame.Accessories:
                        GlassRim(vh, .3f, .52f, .34f, .26f, .07f, new Color32(45, 42, 64, 255)); GlassRim(vh, .7f, .52f, .34f, .26f, .07f, new Color32(45, 42, 64, 255));
                        Bar(vh, new Vector2(.45f, .56f), new Vector2(.55f, .56f), .06f, new Color32(45, 42, 64, 255));
                        break;
                    default:
                        RoundBox(vh, .14f, .38f, .5f, .62f, .1f, .1f, Color.black); RoundBox(vh, .5f, .38f, .86f, .62f, .1f, .1f, Color.black);
                        Ellipse(vh, .1f, .56f, .08f, .1f, Color.black); Ellipse(vh, .9f, .56f, .08f, .1f, Color.black);
                        break;
                }
            }

            // Option tiles: a small portrait (or chip) showing the asked trait [I].
            private void Option(VertexHelper vh, int question)
            {
                int category = GuessPersonRefGame.Questions[question, 0], option = GuessPersonRefGame.Questions[question, 1];
                Color shirt = new Color32(130, 150, 170, 255);
                switch (category)
                {
                    case GuessPersonRefGame.Gender: Portrait(vh, option, 0, 2, option == 1 ? 2 : 1, 0, 0, 0, shirt, 1); break;
                    case GuessPersonRefGame.Skin: Portrait(vh, 1, option, 2, 0, -1, 0, 0, shirt, 2); break;
                    case GuessPersonRefGame.Eyes:
                        Ring(vh, .5f, .5f, .44f, .3f, .05f, new Color32(187, 187, 187, 255)); Ellipse(vh, .5f, .5f, .2f, .2f, EyeColors[option]); Ellipse(vh, .5f, .5f, .1f, .1f, EyeShade[option]);
                        Ellipse(vh, .56f, .58f, .05f, .05f, Color.white);
                        break;
                    case GuessPersonRefGame.HairLength: Portrait(vh, option == 2 ? 1 : 0, 0, 2, option, 0, 0, 0, shirt, 3); break;
                    case GuessPersonRefGame.HairColor: Portrait(vh, 1, 1, 2, 2, option, 0, 0, shirt, 4); break;
                    case GuessPersonRefGame.Accessories: Portrait(vh, 1, 0, 2, 1, 0, option == 0 ? 7 : option, 0, shirt, 6); break;
                    default: Portrait(vh, 0, 0, 2, 1, 1, 0, option, shirt, 5); break;
                }
            }
        }
    }
}
