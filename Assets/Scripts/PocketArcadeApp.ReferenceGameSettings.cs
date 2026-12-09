using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Per-game settings popup behind the setup-screen gear, after the ORIGINAL
    // level1 Main "Popups/SettingsMiniGame" (SettingsMiniGamePopupView) and the
    // per-game "<id>_SETTINGS" prefabs [D]. Units are the original canvas units
    // (SettingsUnit = 2.687 px); top-anchored items are shifted like the setup
    // screen so the close X sits exactly where the gear was.
    //   Dim panel #000000D0 over the whole screen; the game band (poster +
    //   colour + title, no description) stays above the dim; close button =
    //   white 36.9-unit disc with two #CD89AB bars at the gear position.
    //   Cream panel #FFF3DF, 263.4 wide, top 66.1; "Settings" 19 units #424952
    //   centred at 98.1; viewport 42 units below the panel top, 12 above its
    //   bottom; cards 16 units apart.
    //   Card (MiniGameSettingsElement): white, 239.6 wide; title 15 units
    //   #935B97 centred 20.6 below the card top; toggle rows 43.8 high from
    //   41.1 (description 13 units #424952 at x 8.1, ButtonToggle pill centre
    //   202.7 from the card's left edge); option tiles 100.7 x 103.5 (#394C65,
    //   card preview, 11.1-unit title, unchecked ring #4E6682 / selected
    //   #76CA3E outline + check disc); Spades pills 100.7 x 24.8 (#374E66).
    //   Dark mode (DarkModeToggler [D]): card #232129, text white.
    // Only rows whose effect is implemented are shown (see
    // UIReview/parity-20261126/game-settings.md for the omitted rows).
    // Transition: 0.3 s fade in / 0.2 s fade out like the other popups [I].
    public sealed partial class PocketArcadeApp
    {
        // Keys of the options this popup introduces (defaults = current behaviour).
        private const string GameSettingPointersSparkle = "pref.pointers.sparkleTrail";   // 1 = sparkles on pointer exit
        private const string GameSettingSudokuNotesHelp = "pref.sudoku.helpWithNotes";    // 1 = placing a digit clears peers' notes
        private const string GameSettingShikakuDrawOver = "pref.shikaku.drawOver";        // 1 = a drag may replace rectangles

        private static readonly Color GameSettingsDim = new Color32(0, 0, 0, 208);            // Panel #000000D0
        private static readonly Color GameSettingsCloseInk = new Color32(205, 137, 171, 255); // CloseButton bars #CD89AB
        private static readonly Color GameSettingsCardTitle = new Color32(147, 91, 151, 255); // Title #935B97
        private static readonly Color GameSettingsTileFill = new Color32(57, 76, 101, 255);   // Option Background #394C65
        private static readonly Color GameSettingsPillFill = new Color32(55, 78, 102, 255);   // Spades Option Background #374E66
        private static readonly Color GameSettingsRing = new Color32(78, 102, 130, 255);      // UncheckedRing #4E6682
        private static readonly Color GameSettingsSelected = new Color32(118, 202, 62, 255);  // Selected #76CA3E
        private static Color GameSettingsPanelFill { get { return ReferenceDarkMode ? ReviewCream : Grape.DaySurface; } } // Content #FFF3DF
        private static Color GameSettingsCardFill { get { return ReferenceDarkMode ? (Color)new Color32(35, 33, 41, 255) : Color.white; } }       // #FFFFFF / #232129
        private static Color GameSettingsInk { get { return ReferenceDarkMode ? Color.white : (Color)new Color32(66, 73, 82, 255); } }            // #424952 / #FFFFFF

        private bool _gameSettingsClosing;

        private static bool GameSettingOn(string key) { return SaveStore.GetInt(key, 1) != 0; }

        // Games whose popup has at least one working option.
        private static bool HasReferenceGameSettings(string id)
        {
            switch (id)
            {
                case "58_SOLITAIRE": case "93_FREECELL": case "134_SPADES":
                case "141_ARROWS": case "59_SUDOKU": case "158_SHIKAKU": case "3_POOL":
                case "70_LUDO": case "71_YAZY": case "23_DAMA": case "136_SNAKES":
                    return true;
                default: return false;
            }
        }

        // "Draw over rectangles" off: a drawn rectangle may not cover an existing one.
        private static bool ShikakuDrawAllowed(ShikakuRefBoard board, int x0, int y0, int x1, int y1)
        {
            if (GameSettingOn(GameSettingShikakuDrawOver)) return true;
            for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
            for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                if (board.RectAt(x, y) >= 0) return false;
            return true;
        }

        private void ShowReferenceGameSettings(PlayableGame game)
        {
            if (game == null) return;
            if (!HasReferenceGameSettings(game.Id)) { _referenceSettingsReturn = () => ShowLobby(game); ShowSettings(); return; }
            var found = _root.Find("Lobby");
            if (found == null) found = _root.GetChild(_root.childCount - 1);
            var page = found as RectTransform;
            if (page == null) return;
            var old = page.Find("GameSettings.Popup");
            if (old != null) Destroy(old.gameObject);
            _gameSettingsClosing = false;
            Action previousBack = _back;
            BuildReferenceGameSettings(page, game, previousBack, !MotionInstant);
        }

        private void BuildReferenceGameSettings(RectTransform page, PlayableGame game, Action previousBack, bool animate)
        {
            string id = game.Id;
            int session = _screenSession;
            float h = ReviewHeight;

            var overlay = new GameObject("GameSettings.Popup", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            overlay.SetParent(page, false); Place(overlay, 0, 0, 720, h);

            Action close = null;
            Action rebuild = () =>
            {
                if (session != _screenSession || overlay == null) return;
                overlay.SetParent(null); Destroy(overlay.gameObject);
                BuildReferenceGameSettings(page, game, previousBack, false);
            };
            close = () =>
            {
                if (_gameSettingsClosing || overlay == null) return;
                _back = previousBack;
                // (the button itself plays the tap sound)
                if (MotionInstant) { Destroy(overlay.gameObject); Debug.Log("ReferenceGameSettings close id=" + id); return; }
                _gameSettingsClosing = true;
                StartCoroutine(GameSettingsFadeOut(overlay, session, () => { _gameSettingsClosing = false; Debug.Log("ReferenceGameSettings close id=" + id); }));
            };
            _back = close;

            // Dim over the whole lobby (a button: tapping outside closes, [I] action).
            var dim = ReviewButton(overlay, "GameSettings.Dim", "", PaperGameDim, close, 0, 0, 720, h);
            dim.GetComponent<PressScale>().enabled = false;
            var dimColors = dim.colors; dimColors.highlightedColor = dimColors.pressedColor = dimColors.selectedColor = Color.white; dim.colors = dimColors;

            // Sections for this game; heights in reference px.
            var cards = new List<Action<RectTransform, float>>();
            var heights = new List<float>();
            var state = new System.Text.StringBuilder();
            const float inner = 544;   // content width inside the dialog card (40 px padding)
            // Small muted section label.
            Func<RectTransform, float, string, Text> section = (parent, y, sectionTitle) =>
            {
                var label = ReviewText(parent, Loc.T(sectionTitle), 40, y, inner, 32, 24, PaperText3, false);
                label.name = "GameSettings.Section"; label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false;
                return label;
            };
            // One switch row: text on the left, paper switch on the right, hairline under it.
            Action<RectTransform, float, string, string, bool, Action> toggleRow = (parent, rowTop, option, text, on, change) =>
            {
                var button = ReviewButton(parent, "GameSettings." + option, "", Color.clear, () =>
                {
                    if (session != _screenSession) return;
                    change(); SaveStore.Flush(); rebuild();
                }, 40, rowTop, inner, 112);
                var defaultLabel = button.GetComponentInChildren<Text>();
                if (defaultLabel != null) Destroy(defaultLabel.gameObject);
                var label = ReviewText(button.transform, Loc.T(text), 0, 0, inner - 112, 112, 28, PaperText, false);
                label.name = "GameSettings." + option + ".Label"; label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false; label.lineSpacing = 1.1f;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 20; label.resizeTextMaxSize = 28;
                PaperSwitchVisual(button.transform, inner - 88, 30, on);
                PaperLine(button.transform, 0, 110, inner);
                state.Append(' ').Append(option).Append('=').Append(on ? "on" : "off");
            };
            // Selectable option card: 2 px hairline ring, or a 4 px accent ring when selected. Returns the inner
            // button surface (children are placed inside it).
            Func<RectTransform, string, bool, float, float, float, float, Action, RectTransform> optionCard = (parent, name, selected, x, y, w, hgt, click) =>
            {
                float ring = selected ? 4 : 2;
                Color ringColor = selected ? PaperAccent : PaperHair2;
                var edge = Panel(parent, ringColor); edge.name = name + ".Ring";
                Place(edge, x, y, w, hgt); ReviewPlate(edge, ringColor, 24); edge.GetComponent<Image>().raycastTarget = false;
                var button = ReviewButton(parent, name, "", PaperSurface, click, x + ring, y + ring, w - 2 * ring, hgt - 2 * ring);
                var rect = button.GetComponent<RectTransform>();
                ReviewPlate(rect, PaperSurface, 24 - ring);
                var defaultLabel = button.GetComponentInChildren<Text>();
                if (defaultLabel != null) Destroy(defaultLabel.gameObject);
                return rect;
            };
            // Two-choice tiles: card style Modern / Classic with card previews.
            Action<RectTransform, float> styleCard = (parent, y) =>
            {
                section(parent, y, "Card style");
                bool classic = CardKitClassic;
                for (int option = 0; option < 2; option++)
                {
                    bool chosenClassic = option == 1, selected = chosenClassic == classic;
                    string name = "GameSettings.CardStyle." + (chosenClassic ? "Classic" : "Modern");
                    var tileRect = optionCard(parent, name, selected, 40 + option * 284, y + 48, 260, 220, () =>
                    {
                        if (session != _screenSession || CardKitClassic == chosenClassic) return;
                        CardKitClassic = chosenClassic; rebuild();
                    });
                    float tileW = tileRect.sizeDelta.x;
                    var previewBox = Panel(tileRect, PaperPage); previewBox.name = name + ".Preview";
                    Place(previewBox, 18, 18, tileW - 36, 128); ReviewPlate(previewBox, PaperPage, 16); previewBox.GetComponent<Image>().raycastTarget = false;
                    // Preview: A of hearts, 9 of spades, Q of hearts.
                    int previous = SaveStore.GetInt("cards.style.v2", 0);
                    SaveStore.SetInt("cards.style.v2", chosenClassic ? 1 : 0);
                    int[] suits = { 2, 3, 2 }, ranks = { 0, 8, 11 };
                    float cw = 52, ch = cw * CardKitAspect;
                    for (int c = 0; c < 3; c++)
                    {
                        var preview = CardKitFace(tileRect, suits[c], ranks[c], true, tileW / 2 + (c - 1) * 62 - cw / 2, 82 - ch / 2, cw);
                        preview.name = name + ".Card" + c;
                        foreach (var graphic in preview.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
                    }
                    SaveStore.SetInt("cards.style.v2", previous);
                    var label = ReviewText(tileRect, Loc.T(chosenClassic ? "Classic" : "Modern"), 0, 162, tileW, 36, 26, selected ? PaperText : PaperText2, false);
                    label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                }
                state.Append(" style=").Append(classic ? "classic" : "modern");
            };
            // Spades "Points to win": two option cards 250 / 500.
            Action<RectTransform, float> pointsCard = (parent, y) =>
            {
                section(parent, y, "Points to win");
                int target = SpadesRefGame.ClampTarget(SaveStore.GetInt(SpadesTargetPref, 250));
                int[] values = { 250, 500 };
                for (int option = 0; option < 2; option++)
                {
                    int value = values[option];
                    bool selected = target == value;
                    var pill = optionCard(parent, "GameSettings.PointsToWin." + value, selected, 40 + option * 284, y + 48, 260, 88, () =>
                    {
                        if (session != _screenSession) return;
                        SetReferenceSpadesPointsToWin(value); SaveStore.Flush(); rebuild();
                    });
                    var label = ReviewText(pill, value.ToString(), 0, 0, pill.sizeDelta.x, pill.sizeDelta.y, 32, selected ? PaperText : PaperText2, false);
                    label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                }
                state.Append(" pointsToWin=").Append(target);
            };

            switch (id)
            {
                case "58_SOLITAIRE":
                    cards.Add(styleCard); heights.Add(268);
                    break;
                case "93_FREECELL":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Behaviour");
                        toggleRow(parent, y + 48, "AutoMove", "Automatically move cards to target pile",
                            SaveStore.GetInt(FreecellAutoMoveKey, 1) != 0,
                            () => SaveStore.SetInt(FreecellAutoMoveKey, SaveStore.GetInt(FreecellAutoMoveKey, 1) != 0 ? 0 : 1));
                    });
                    heights.Add(48 + 112);
                    cards.Add(styleCard); heights.Add(268);
                    break;
                case "134_SPADES":
                    cards.Add(pointsCard); heights.Add(136);
                    break;
                case "141_ARROWS":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Visual effects");
                        toggleRow(parent, y + 48, "SparkleTrail", "Sparkle trail", GameSettingOn(GameSettingPointersSparkle),
                            () => SaveStore.SetInt(GameSettingPointersSparkle, GameSettingOn(GameSettingPointersSparkle) ? 0 : 1));
                    });
                    heights.Add(48 + 112);
                    break;
                case "59_SUDOKU":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Notes settings");
                        toggleRow(parent, y + 48, "HelpWithNotes", "Help with notes", GameSettingOn(GameSettingSudokuNotesHelp),
                            () => SaveStore.SetInt(GameSettingSudokuNotesHelp, GameSettingOn(GameSettingSudokuNotesHelp) ? 0 : 1));
                    });
                    heights.Add(48 + 112);
                    break;
                case "158_SHIKAKU":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Game assistance");
                        toggleRow(parent, y + 48, "DrawOver", "Draw over rectangles", GameSettingOn(GameSettingShikakuDrawOver),
                            () => SaveStore.SetInt(GameSettingShikakuDrawOver, GameSettingOn(GameSettingShikakuDrawOver) ? 0 : 1));
                    });
                    heights.Add(48 + 112);
                    break;
                case "70_LUDO":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Rules");
                        toggleRow(parent, y + 48, "LudoFourToWin", "All 4 pieces must reach home", SaveStore.GetInt(LudoSettingFourToWin, 0) != 0,
                            () => SaveStore.SetInt(LudoSettingFourToWin, SaveStore.GetInt(LudoSettingFourToWin, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 112, "LudoAutoRoll", "Roll the die automatically", SaveStore.GetInt(LudoSettingAutoRoll, 0) != 0,
                            () => SaveStore.SetInt(LudoSettingAutoRoll, SaveStore.GetInt(LudoSettingAutoRoll, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(48 + 2 * 112);
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Help");
                        toggleRow(parent, y + 48, "LudoRerolls", "Offer a free re-roll", SaveStore.GetInt(LudoSettingRerolls, 1) != 0,
                            () => SaveStore.SetInt(LudoSettingRerolls, SaveStore.GetInt(LudoSettingRerolls, 1) != 0 ? 0 : 1));
                    });
                    heights.Add(48 + 112);
                    // Number of bots (1-3): three option cards.
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Bots");
                        int current = Mathf.Clamp(SaveStore.GetInt(LudoSettingBots, 1), 1, 3);
                        for (int option = 0; option < 3; option++)
                        {
                            int value = option + 1; bool selected = current == value;
                            var pill = optionCard(parent, "GameSettings.LudoBots." + value, selected, 40 + option * 189, y + 48, 165, 88,
                                () => { if (session != _screenSession) return; SaveStore.SetInt(LudoSettingBots, value); SaveStore.Flush(); rebuild(); });
                            var label = ReviewText(pill, value.ToString(), 0, 0, pill.sizeDelta.x, pill.sizeDelta.y, 32, selected ? PaperText : PaperText2, false);
                            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                        }
                        state.Append(" ludoBots=").Append(current);
                    });
                    heights.Add(136);
                    break;
                case "71_YAZY":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Game assistance");
                        toggleRow(parent, y + 48, "YatzyPreviews", "Show score previews", SaveStore.GetInt(YatzySettingPreviews, 1) != 0,
                            () => SaveStore.SetInt(YatzySettingPreviews, SaveStore.GetInt(YatzySettingPreviews, 1) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 112, "YatzyMultiple", "Extra Yatzies score 100", SaveStore.GetInt(YatzySettingMultiple, 1) != 0,
                            () => SaveStore.SetInt(YatzySettingMultiple, SaveStore.GetInt(YatzySettingMultiple, 1) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 224, "YatzySolo", "Play solo (no opponent)", SaveStore.GetInt(YatzySettingSolo, 0) != 0,
                            () => SaveStore.SetInt(YatzySettingSolo, SaveStore.GetInt(YatzySettingSolo, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(48 + 3 * 112);
                    break;
                case "136_SNAKES":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Controls");
                        toggleRow(parent, y + 48, "SnakesFinger", "Point with your finger", SaveStore.GetInt(SnakesRefFingerKey, 0) != 0,
                            () => SaveStore.SetInt(SnakesRefFingerKey, SaveStore.GetInt(SnakesRefFingerKey, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 112, "SnakesFixedStick", "Fixed joystick", SaveStore.GetInt(SnakesRefFixedStickKey, 0) != 0,
                            () => SaveStore.SetInt(SnakesRefFixedStickKey, SaveStore.GetInt(SnakesRefFixedStickKey, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 224, "SnakesLeftHanded", "Joystick on the right", SaveStore.GetInt(SnakesRefLeftHandedKey, 0) != 0,
                            () => SaveStore.SetInt(SnakesRefLeftHandedKey, SaveStore.GetInt(SnakesRefLeftHandedKey, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(48 + 3 * 112);
                    break;
                case "23_DAMA":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Capture rule");
                        toggleRow(parent, y + 48, "ForcedCapture", "Captures are compulsory", ReferenceCheckersForced(),
                            () => SaveStore.SetInt(CheckersForcedKey, ReferenceCheckersForced() ? 0 : 1));
                    });
                    heights.Add(48 + 112);
                    break;
                case "3_POOL":
                    cards.Add((parent, y) =>
                    {
                        section(parent, y, "Controls");
                        toggleRow(parent, y + 48, "PoolGuideline", "Aim guide", SaveStore.GetInt(GameSettingPoolGuideline, 1) != 0,
                            () => SaveStore.SetInt(GameSettingPoolGuideline, SaveStore.GetInt(GameSettingPoolGuideline, 1) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 112, "PoolSplit", "Separate power bar", SaveStore.GetInt(GameSettingPoolSplit, 0) != 0,
                            () => SaveStore.SetInt(GameSettingPoolSplit, SaveStore.GetInt(GameSettingPoolSplit, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 48 + 224, "PoolCueLeft", "Power bar on the left", SaveStore.GetInt(GameSettingPoolCueLeft, 0) != 0,
                            () => SaveStore.SetInt(GameSettingPoolCueLeft, SaveStore.GetInt(GameSettingPoolCueLeft, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(48 + 3 * 112);
                    break;
            }

            // Paper card: "Settings" title with a close X, then the sections in a clamped scroll viewport.
            float contentH = 8;
            for (int i = 0; i < heights.Count; i++) contentH += heights[i] + (i > 0 ? 32 : 0);
            float panelY = 168;
            float panelH = Mathf.Min(112 + contentH + 40, h - panelY - 48);
            var panel = PaperCard(overlay, 48, panelY, 624, panelH, 32); panel.name = "GameSettings.Panel";
            var settingsTitle = ReviewText(panel, Loc.T("Settings"), 40, 32, 440, 64, 44, PaperText);
            settingsTitle.name = "GameSettings.Title"; settingsTitle.alignment = TextAnchor.MiddleLeft; settingsTitle.raycastTarget = false;
            PaperGameIconButton(panel, "GameSettings.Close", "PaperClose", 536, 32, 64, 40, PaperText2, close);

            var viewport = Panel(panel, Color.clear); viewport.name = "GameSettings.Viewport";
            float viewH = Mathf.Max(60, panelH - 112 - 32);
            Place(viewport, 0, 112, 624, viewH);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("GameSettings.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false);
            Place(body, 0, 0, 624, Mathf.Max(viewH, contentH)); scroll.content = body;
            float cursor = 8;
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i](body, cursor);
                cursor += heights[i] + 32;
            }

            if (animate)
            {
                var group = overlay.GetComponent<CanvasGroup>();
                group.alpha = 0;
                StartCoroutine(GameSettingsFadeIn(overlay, panel, session));
            }
            Debug.Log("ReferenceGameSettings open id=" + id + state);
        }

        // Unchecked ring #4E6682, or the selected #76CA3E disc with a white check.
        private void GameSettingsChoiceMark(RectTransform parent, bool selected, float cx, float cy, float w, float hgt)
        {
            if (selected)
            {
                var disc = Panel(parent, GameSettingsSelected); disc.name = "Selected.Icon";
                Place(disc, cx - w / 2, cy - hgt / 2, w, hgt);
                disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
                Glyph(disc, "check", Color.white, w * .2f, hgt * .22f, w * .6f, hgt * .6f).Weight = Mathf.Max(3, w * .14f);
                return;
            }
            var ringSprite = Art.ReferenceIcon("BordoCircle");
            var ring = new GameObject("UncheckedRing", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ring.transform.SetParent(parent, false); ring.raycastTarget = false; ring.color = GameSettingsRing;
            if (ringSprite != null) { ring.sprite = ringSprite; ring.preserveAspect = true; }
            else ring.sprite = ReviewDisc();
            Place(ring.rectTransform, cx - w / 2, cy - hgt / 2, w, hgt);
        }

        private IEnumerator GameSettingsFadeIn(RectTransform overlay, RectTransform panel, int session)
        {
            var group = overlay.GetComponent<CanvasGroup>();
            float time = 0, duration = .3f;
            while (time < duration)
            {
                if (overlay == null || session != _screenSession) yield break;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration), eased = 1 - (1 - t) * (1 - t);
                group.alpha = eased;
                yield return null;
            }
            if (overlay != null) group.alpha = 1;
        }

        private IEnumerator GameSettingsFadeOut(RectTransform overlay, int session, Action done)
        {
            var group = overlay.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            float time = 0, duration = .2f;
            while (time < duration)
            {
                if (overlay == null || session != _screenSession) { if (done != null) done(); yield break; }
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                group.alpha = 1 - t * t;
                yield return null;
            }
            if (overlay != null) Destroy(overlay.gameObject);
            if (done != null) done();
        }
    }
}
