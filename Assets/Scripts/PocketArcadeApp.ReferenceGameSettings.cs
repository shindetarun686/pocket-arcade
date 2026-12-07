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
        private static Color GameSettingsPanelFill { get { return ReferenceDarkMode ? ReviewCream : (Color)new Color32(255, 243, 223, 255); } } // Content #FFF3DF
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
            const float U = SettingsUnit;
            float h = ReviewHeight, f = h / 1612f, s = Mathf.Clamp(f, .72f, 1.12f), upper = 595 * f;
            float top = 160 * f - 29.6f * U; // original TitleBar y 29.6 lands on the gear centre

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

            // Dim (a JButton in the original: tapping outside closes, [I] action).
            var dim = ReviewButton(overlay, "GameSettings.Dim", "", GameSettingsDim, close, 0, 0, 720, h);
            dim.GetComponent<PressScale>().enabled = false;
            var dimColors = dim.colors; dimColors.highlightedColor = dimColors.pressedColor = dimColors.selectedColor = Color.white; dim.colors = dimColors;

            // Game band above the dim: same layers as the setup screen header.
            var info = SetupInfoFor(id);
            Color band = info != null ? info.Band : (Color)ReviewPlum;
            var bar = Panel(overlay, band); bar.name = "GameSettings.Band";
            Place(bar, 0, 0, 720, upper); bar.GetComponent<Image>().raycastTarget = true;
            bar.gameObject.AddComponent<RectMask2D>();
            var poster = Art.ReferencePoster(id);
            if (poster != null)
            {
                var art = new GameObject("Original poster", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(bar, false); art.texture = poster; art.raycastTarget = false;
                Place(art.rectTransform, 0, 283 * f - 461.5f, 720, 923);
            }
            var tint = Panel(bar, new Color(band.r, band.g, band.b, .70f)); Stretch(tint); tint.GetComponent<Image>().raycastTarget = false;
            var cover = Panel(bar, new Color(0, 0, 0, ReferenceDarkMode ? .55f : .235f)); Stretch(cover); cover.GetComponent<Image>().raycastTarget = false;
            string title = Loc.T(id == "118_RINGSORT" ? "Nuts and Bolts" : game.Title).ToUpperInvariant();
            int titleSize = Mathf.RoundToInt(61 * s);
            var heading = SetupCapText(overlay, title, 130, 164 * f, 460, titleSize, Color.white, TextAnchor.MiddleCenter);
            heading.name = "GameSettings.GameTitle"; heading.horizontalOverflow = HorizontalWrapMode.Wrap; heading.verticalOverflow = VerticalWrapMode.Truncate;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = Mathf.RoundToInt(31 * s); heading.resizeTextMaxSize = titleSize;

            // Close: white disc at the gear position with two #CD89AB bars.
            float circle = 96 * s;
            var closeButton = ReviewCircle(overlay, "GameSettings.Close", "cross", null, 654.5f - circle / 2, 160 * f - circle / 2, circle, Color.white, GameSettingsCloseInk, close);
            var glyph = closeButton.transform.Find("Visual.cross");
            if (glyph != null) Destroy(glyph.gameObject); // replaced by the original's two capsule bars
            for (int i = 0; i < 2; i++)
            {
                var stroke = Panel(closeButton.transform, GameSettingsCloseInk); stroke.name = "GameSettings.Close.Bar" + i;
                float length = circle * 21.3f / 36.9f, thick = circle * 3.8f / 36.9f;
                stroke.anchorMin = stroke.anchorMax = stroke.pivot = new Vector2(.5f, .5f);
                stroke.anchoredPosition = Vector2.zero; stroke.sizeDelta = new Vector2(length, thick);
                stroke.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
                ReviewPlate(stroke, GameSettingsCloseInk, thick / 2); stroke.GetComponent<Image>().raycastTarget = false;
            }

            // Cards (heights in units) for this game.
            var cards = new List<Action<RectTransform, float>>();
            var heights = new List<float>();
            var state = new System.Text.StringBuilder();
            float cardW = 239.6f * U, cardX = 360 - cardW / 2;
            Func<RectTransform, float, float, string, RectTransform> card = (parent, y, units, cardTitle) =>
            {
                var plate = Panel(parent, GameSettingsCardFill); plate.name = "GameSettings.Card";
                Place(plate, cardX, y, cardW, units * U); ReviewPlate(plate, GameSettingsCardFill, 12 * U);
                plate.GetComponent<Image>().raycastTarget = false;
                var label = ReviewText(parent, Loc.T(cardTitle), cardX + (239.6f - 211.5f) / 2 * U, y + 5.6f * U, 211.5f * U, 30 * U, Mathf.RoundToInt(15 * U), GameSettingsCardTitle);
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 26; label.resizeTextMaxSize = Mathf.RoundToInt(15 * U);
                return plate;
            };
            // One ButtonToggle row (the app Settings toggle, moved to the card layout).
            Action<RectTransform, float, string, string, bool, int, Action> toggleRow = (parent, rowTop, option, text, on, fontUnits, change) =>
            {
                var button = ReferenceSettingsToggle(parent, "GameSettings." + option, Loc.T(text), rowTop + 25.1f * U, 3.9f, 0, on, () =>
                {
                    if (session != _screenSession) return;
                    change(); SaveStore.Flush(); rebuild();
                });
                var rect = button.GetComponent<RectTransform>();
                rect.anchoredPosition += new Vector2(cardX + 202.7f * U - (360 + 90.5f * U), 0);
                int index = rect.GetSiblingIndex() - 1;
                var label = index >= 0 ? parent.GetChild(index).GetComponent<Text>() : null;
                if (label != null)
                {
                    label.name = "GameSettings." + option + ".Label";
                    Place(label.rectTransform, cardX + 8.1f * U, rowTop + (21.2f - 25.3f / 2) * U, 159.5f * U, 25.3f * U);
                    int size = Mathf.RoundToInt(fontUnits * U);
                    label.fontSize = size; label.resizeTextMaxSize = size; label.resizeTextMinSize = Mathf.Min(size, 22);
                    label.alignment = TextAnchor.MiddleLeft; label.color = GameSettingsInk; label.lineSpacing = .85f;
                }
                state.Append(' ').Append(option).Append('=').Append(on ? "on" : "off");
            };
            // Two-choice tiles: "Choose your style" Modern / Classic with card previews.
            Action<RectTransform, float> styleCard = (parent, y) =>
            {
                card(parent, y, 158.4f, "Choose your style");
                bool classic = CardKitClassic;
                for (int option = 0; option < 2; option++)
                {
                    bool chosenClassic = option == 1, selected = chosenClassic == classic;
                    float tileW = 100.7f * U, tileH = 103.5f * U;
                    float tx = 360 + (option == 0 ? -58.2f : 58.2f) * U - tileW / 2, ty = y + 43.75f * U;
                    string name = "GameSettings.CardStyle." + (chosenClassic ? "Classic" : "Modern");
                    if (selected)
                    {
                        var outline = Panel(parent, GameSettingsSelected); outline.name = name + ".Selected";
                        Place(outline, tx - 3.35f * U, ty - 3.35f * U, tileW + 6.7f * U, tileH + 6.7f * U);
                        ReviewPlate(outline, GameSettingsSelected, 13.35f * U); outline.GetComponent<Image>().raycastTarget = false;
                    }
                    var tile = ReviewButton(parent, name, "", GameSettingsTileFill, () =>
                    {
                        if (session != _screenSession || CardKitClassic == chosenClassic) return;
                        CardKitClassic = chosenClassic; rebuild();
                    }, tx, ty, tileW, tileH);
                    ReviewPlate(tile.GetComponent<RectTransform>(), GameSettingsTileFill, 10 * U);
                    var tileRect = tile.GetComponent<RectTransform>();
                    // Preview: A of hearts, 9 of spades, Q of hearts (26.3 x 36.6 at scale 1.4).
                    int previous = SaveStore.GetInt("cards.style.v2", 0);
                    SaveStore.SetInt("cards.style.v2", chosenClassic ? 1 : 0);
                    int[] suits = { 2, 3, 2 }, ranks = { 0, 8, 11 };
                    float[] centres = { 24.35f, 50.35f, 75.55f };
                    float cw = 36.8f * U, ch = cw * CardKitAspect;
                    for (int c = 0; c < 3; c++)
                    {
                        var preview = CardKitFace(tileRect, suits[c], ranks[c], true, centres[c] * U - cw / 2, 33.45f * U - ch / 2, cw);
                        preview.name = name + ".Card" + c;
                        foreach (var graphic in preview.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
                    }
                    SaveStore.SetInt("cards.style.v2", previous);
                    var label = ReviewText(tileRect, Loc.T(chosenClassic ? "Classic" : "Modern"), (39.8f - 32.6f) * U, (68.7f - 7.1f) * U, 65.2f * U, 14.2f * U, Mathf.RoundToInt(11.1f * U), Color.white);
                    label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false;
                    label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = Mathf.RoundToInt(11.1f * U);
                    GameSettingsChoiceMark(tileRect, selected, (50.35f + 34.3f) * U, (51.75f + 35.6f) * U, 24 * U, 24.7f * U);
                }
                state.Append(" style=").Append(classic ? "classic" : "modern");
            };
            // Spades "Points to win": two pills 250 / 500.
            Action<RectTransform, float> pointsCard = (parent, y) =>
            {
                card(parent, y, 85.9f, "Points to win");
                int target = SpadesRefGame.ClampTarget(SaveStore.GetInt(SpadesTargetPref, 250));
                int[] values = { 250, 500 };
                float[] centres = { -58.2f, 57.6f }, widths = { 100.7f, 99.4f };
                for (int option = 0; option < 2; option++)
                {
                    int value = values[option];
                    bool selected = target == value;
                    float pw = widths[option] * U, ph = 24.8f * U;
                    float px = 360 + centres[option] * U - pw / 2, py = y + (41.1f + 22f) * U - ph / 2;
                    string name = "GameSettings.PointsToWin." + value;
                    if (selected)
                    {
                        var outline = Panel(parent, GameSettingsSelected); outline.name = name + ".Selected";
                        Place(outline, px - 2 * U, py - 2 * U, pw + 4 * U, ph + 4 * U);
                        ReviewPlate(outline, GameSettingsSelected, ph / 2 + 2 * U); outline.GetComponent<Image>().raycastTarget = false;
                    }
                    var pill = ReviewButton(parent, name, "", GameSettingsPillFill, () =>
                    {
                        if (session != _screenSession) return;
                        SetReferenceSpadesPointsToWin(value); SaveStore.Flush(); rebuild();
                    }, px, py, pw, ph);
                    var pillRect = pill.GetComponent<RectTransform>();
                    ReviewPlate(pillRect, GameSettingsPillFill, ph / 2);
                    var label = ReviewText(pillRect, value.ToString(), (18.65f - 10.7f) * U, 1.9f * U, (widths[option] - 37.3f) * U, 21 * U, Mathf.RoundToInt(11 * U), Color.white);
                    label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false;
                    float markX = pw - (selected ? 14.3f : 12.3f) * U;
                    GameSettingsChoiceMark(pillRect, selected, markX, ph / 2, 20.4f * U, 20.9f * U);
                }
                state.Append(" pointsToWin=").Append(target);
            };

            switch (id)
            {
                case "58_SOLITAIRE":
                    cards.Add(styleCard); heights.Add(158.4f);
                    break;
                case "93_FREECELL":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 84.9f, "Behaviour");
                        toggleRow(parent, y + 41.1f * U, "AutoMove", "Automatically move cards to target pile",
                            SaveStore.GetInt(FreecellAutoMoveKey, 1) != 0, 11,
                            () => SaveStore.SetInt(FreecellAutoMoveKey, SaveStore.GetInt(FreecellAutoMoveKey, 1) != 0 ? 0 : 1));
                    });
                    heights.Add(84.9f);
                    cards.Add(styleCard); heights.Add(158.4f);
                    break;
                case "134_SPADES":
                    cards.Add(pointsCard); heights.Add(85.9f);
                    break;
                case "141_ARROWS":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 84.9f, "Visual Effects");
                        toggleRow(parent, y + 41.1f * U, "SparkleTrail", "Sparkle trail", GameSettingOn(GameSettingPointersSparkle), 13,
                            () => SaveStore.SetInt(GameSettingPointersSparkle, GameSettingOn(GameSettingPointersSparkle) ? 0 : 1));
                    });
                    heights.Add(84.9f);
                    break;
                case "59_SUDOKU":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 84.9f, "Notes settings");
                        toggleRow(parent, y + 41.1f * U, "HelpWithNotes", "Help with notes", GameSettingOn(GameSettingSudokuNotesHelp), 13,
                            () => SaveStore.SetInt(GameSettingSudokuNotesHelp, GameSettingOn(GameSettingSudokuNotesHelp) ? 0 : 1));
                    });
                    heights.Add(84.9f);
                    break;
                case "158_SHIKAKU":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 84.9f, "Game Assistance");
                        toggleRow(parent, y + 41.1f * U, "DrawOver", "Draw over rectangles", GameSettingOn(GameSettingShikakuDrawOver), 13,
                            () => SaveStore.SetInt(GameSettingShikakuDrawOver, GameSettingOn(GameSettingShikakuDrawOver) ? 0 : 1));
                    });
                    heights.Add(84.9f);
                    break;
                case "70_LUDO":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 128.7f, "Rules");
                        toggleRow(parent, y + 41.1f * U, "LudoFourToWin", "All 4 pieces must reach home", SaveStore.GetInt(LudoSettingFourToWin, 0) != 0, 11,
                            () => SaveStore.SetInt(LudoSettingFourToWin, SaveStore.GetInt(LudoSettingFourToWin, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 84.9f * U, "LudoAutoRoll", "Roll the die automatically", SaveStore.GetInt(LudoSettingAutoRoll, 0) != 0, 11,
                            () => SaveStore.SetInt(LudoSettingAutoRoll, SaveStore.GetInt(LudoSettingAutoRoll, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(128.7f);
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 84.9f, "Help");
                        toggleRow(parent, y + 41.1f * U, "LudoRerolls", "Offer a free re-roll", SaveStore.GetInt(LudoSettingRerolls, 1) != 0, 11,
                            () => SaveStore.SetInt(LudoSettingRerolls, SaveStore.GetInt(LudoSettingRerolls, 1) != 0 ? 0 : 1));
                    });
                    heights.Add(84.9f);
                    // Number of bots (1-3): pill row like the Spades points card.
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 85.9f, "Bots");
                        int current = Mathf.Clamp(SaveStore.GetInt(LudoSettingBots, 1), 1, 3);
                        for (int option = 0; option < 3; option++)
                        {
                            int value = option + 1; bool selected = current == value;
                            float pw = 66 * U, ph = 24.8f * U, px = 360 + (option - 1) * 76 * U - pw / 2, py = y + (41.1f + 22f) * U - ph / 2;
                            string name = "GameSettings.LudoBots." + value;
                            if (selected)
                            {
                                var outline = Panel(parent, GameSettingsSelected); outline.name = name + ".Selected";
                                Place(outline, px - 2 * U, py - 2 * U, pw + 4 * U, ph + 4 * U); ReviewPlate(outline, GameSettingsSelected, ph / 2 + 2 * U);
                                outline.GetComponent<Image>().raycastTarget = false;
                            }
                            var pill = ReviewButton(parent, name, "", GameSettingsPillFill, () => { if (session != _screenSession) return; SaveStore.SetInt(LudoSettingBots, value); SaveStore.Flush(); rebuild(); }, px, py, pw, ph);
                            ReviewPlate(pill.GetComponent<RectTransform>(), GameSettingsPillFill, ph / 2);
                            var label = ReviewText(pill.transform, value.ToString(), 0, 0, pw, ph, Mathf.RoundToInt(11 * U), Color.white);
                            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                        }
                        state.Append(" ludoBots=").Append(current);
                    });
                    heights.Add(85.9f);
                    break;
                case "71_YAZY":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 172.5f, "Game Assistance");
                        toggleRow(parent, y + 41.1f * U, "YatzyPreviews", "Show score previews", SaveStore.GetInt(YatzySettingPreviews, 1) != 0, 11,
                            () => SaveStore.SetInt(YatzySettingPreviews, SaveStore.GetInt(YatzySettingPreviews, 1) != 0 ? 0 : 1));
                        toggleRow(parent, y + 84.9f * U, "YatzyMultiple", "Extra Yatzies score 100", SaveStore.GetInt(YatzySettingMultiple, 1) != 0, 11,
                            () => SaveStore.SetInt(YatzySettingMultiple, SaveStore.GetInt(YatzySettingMultiple, 1) != 0 ? 0 : 1));
                        toggleRow(parent, y + 128.7f * U, "YatzySolo", "Play solo (no opponent)", SaveStore.GetInt(YatzySettingSolo, 0) != 0, 11,
                            () => SaveStore.SetInt(YatzySettingSolo, SaveStore.GetInt(YatzySettingSolo, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(172.5f);
                    break;
                case "136_SNAKES":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 172.5f, "Controls");
                        toggleRow(parent, y + 41.1f * U, "SnakesFinger", "Point with your finger", SaveStore.GetInt(SnakesRefFingerKey, 0) != 0, 13,
                            () => SaveStore.SetInt(SnakesRefFingerKey, SaveStore.GetInt(SnakesRefFingerKey, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 84.9f * U, "SnakesFixedStick", "Fixed joystick", SaveStore.GetInt(SnakesRefFixedStickKey, 0) != 0, 13,
                            () => SaveStore.SetInt(SnakesRefFixedStickKey, SaveStore.GetInt(SnakesRefFixedStickKey, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 128.7f * U, "SnakesLeftHanded", "Joystick on the right", SaveStore.GetInt(SnakesRefLeftHandedKey, 0) != 0, 13,
                            () => SaveStore.SetInt(SnakesRefLeftHandedKey, SaveStore.GetInt(SnakesRefLeftHandedKey, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(172.5f);
                    break;
                case "23_DAMA":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 84.9f, "Capture rule");
                        toggleRow(parent, y + 41.1f * U, "ForcedCapture", "Captures are compulsory", ReferenceCheckersForced(), 13,
                            () => SaveStore.SetInt(CheckersForcedKey, ReferenceCheckersForced() ? 0 : 1));
                    });
                    heights.Add(84.9f);
                    break;
                case "3_POOL":
                    cards.Add((parent, y) =>
                    {
                        card(parent, y, 172.5f, "Controls");
                        toggleRow(parent, y + 41.1f * U, "PoolGuideline", "Aim guide", SaveStore.GetInt(GameSettingPoolGuideline, 1) != 0, 13,
                            () => SaveStore.SetInt(GameSettingPoolGuideline, SaveStore.GetInt(GameSettingPoolGuideline, 1) != 0 ? 0 : 1));
                        toggleRow(parent, y + 84.9f * U, "PoolSplit", "Separate power bar", SaveStore.GetInt(GameSettingPoolSplit, 0) != 0, 13,
                            () => SaveStore.SetInt(GameSettingPoolSplit, SaveStore.GetInt(GameSettingPoolSplit, 0) != 0 ? 0 : 1));
                        toggleRow(parent, y + 128.7f * U, "PoolCueLeft", "Power bar on the left", SaveStore.GetInt(GameSettingPoolCueLeft, 0) != 0, 13,
                            () => SaveStore.SetInt(GameSettingPoolCueLeft, SaveStore.GetInt(GameSettingPoolCueLeft, 0) != 0 ? 0 : 1));
                    });
                    heights.Add(172.5f);
                    break;
            }

            // Cream panel: title, then the cards in a clamped scroll viewport.
            float contentUnits = 17; // 1-unit placement spacer + 16-unit spacing
            for (int i = 0; i < heights.Count; i++) contentUnits += heights[i] + (i > 0 ? 16 : 0);
            float panelY = top + 66.1f * U, panelW = 263.4f * U;
            float panelH = Mathf.Min((42 + contentUnits + 12) * U, h - 10 * U - panelY);
            var panel = Panel(overlay, GameSettingsPanelFill); panel.name = "GameSettings.Panel";
            Place(panel, 360 - panelW / 2, panelY, panelW, panelH); ReviewPlate(panel, GameSettingsPanelFill, 14 * U);
            var settingsTitle = ReviewText(overlay, Loc.T("Settings"), 360 - 227.3f * U / 2, top + (98.1f - 19.1f) * U, 227.3f * U, 38.2f * U, Mathf.RoundToInt(19 * U), GameSettingsInk);
            settingsTitle.name = "GameSettings.Title"; settingsTitle.alignment = TextAnchor.MiddleCenter; settingsTitle.raycastTarget = false;

            var viewport = Panel(overlay, Color.clear); viewport.name = "GameSettings.Viewport";
            float viewY = panelY + 42 * U, viewH = Mathf.Max(60, panelH - 54 * U);
            Place(viewport, 0, viewY, 720, viewH);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("GameSettings.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false);
            Place(body, 0, 0, 720, Mathf.Max(viewH, contentUnits * U)); scroll.content = body;
            float cursor = 17 * U;
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i](body, cursor);
                cursor += (heights[i] + 16) * U;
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
