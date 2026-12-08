using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared setup screen, rebuilt to match the original GameDifficultyPopupView
    // (single player) and GameModeAndDifficultyPopupView (PLAY VS. BOT / FRIEND).
    // Geometry: measured on the 720 x 1612 recording frames in
    // UIReview/specs-20261124/frames/<id>/*setup*.png, cross-checked with the
    // decoded APK RectTransforms (canvas 600 units high = 2.687 px per unit).
    // Per-game data (tiers, gear, help, level line, band colour, original
    // description) lives in PocketArcadeApp.SetupScreenData.cs.
    public sealed partial class PocketArcadeApp
    {
        // APK GameDifficultySlider _colorEasy.._colorUltraHard.
        private static readonly Color[] ReferenceDifficultyColors = {
            Grape.C(0x3FB46A), Grape.C(0xFFB81F), Grape.C(0xFF7A45), Grape.C(0xF0467C), Grape.C(0x8A3CF0) };
        private static readonly Color SetupHelpPurple = Grape.C(0x8A4FD6);
        private static readonly Color SetupCardHelpPurple = Grape.C(0x8A4FD6);
        private static readonly Color SetupFriendPurple = Grape.C(0x3A74C4);
        private static Color SetupVersusCard { get { return ReferenceDarkMode ? Grape.C(0x251A3A) : Grape.C(0xFFFFFF); } }
        private static readonly Color SetupFriendCaption = Grape.C(0xE3EEFF);

        // Stored selection before the per-game tier limit is applied. Saves for
        // tiers above the limit are never deleted; only the selection is clamped.
        private static int RawReferenceDifficulty(string id)
        {
            // Older in-game difficulty pickers did not always update their
            // lobby preference. The actual saved board is authoritative during
            // the one-time migration, so an old Hard save is not replaced.
            int explicitTier = SaveStore.GetInt("pref.difficulty." + id, -1);
            if (explicitTier < 0 && SaveStore.GetInt("pref.difficulty.legacy." + id, -1) < 0)
            {
                int inferred = -1;
                if (id == "59_SUDOKU")
                {
                    var saved = SaveStore.Load<SudokuSave>("sudoku.v1");
                    if (saved != null && saved.version == 1) inferred = Mathf.Clamp(saved.difficulty, 0, 3);
                }
                else if (id == "80_MINESWEEPER")
                {
                    var saved = SaveStore.Load<MinesweeperSave>("minesweeper.v1");
                    if (saved != null && saved.version == 1) inferred = saved.width >= 20 ? 3 : saved.width >= 16 ? 2 : saved.width >= 12 ? 1 : 0;
                }
                if (inferred >= 0)
                {
                    SaveStore.SetInt("pref.difficulty.legacy." + id, inferred);
                    SaveStore.SetInt(id == "59_SUDOKU" ? "pref.sudoku" : "pref.mines", inferred);
                }
            }
            int fallback = id == "99_WATERSORT" || id == "118_RINGSORT" ? SaveStore.GetInt("sortdiff." + id, 0) :
                id == "59_SUDOKU" ? SaveStore.GetInt("pref.sudoku", 0) : id == "80_MINESWEEPER" ? SaveStore.GetInt("pref.mines", 0) : SaveStore.DefaultDifficultyFor(id);
            int anchor = SaveStore.GetInt("pref.difficulty.legacy." + id, -1);
            if (anchor < 0)
            {
                // Anchor even a brand-new Easy profile before its first save;
                // otherwise writing that save could look like a legacy board.
                anchor = fallback; SaveStore.SetInt("pref.difficulty.legacy." + id, anchor);
            }
            fallback = anchor;
            return Mathf.Clamp(SaveStore.GetInt("pref.difficulty." + id, fallback), 0, 4);
        }

        // Selected tier, limited to the stops the original slider shows for this game.
        private static int ReferenceDifficultyFor(string id)
        {
            return Mathf.Min(RawReferenceDifficulty(id), ReferenceTierCount(id) - 1);
        }

        private void SetReferenceDifficulty(string id, int difficulty)
        {
            difficulty = Mathf.Clamp(difficulty, 0, ReferenceTierCount(id) - 1);
            int previous = RawReferenceDifficulty(id);
            if (difficulty == previous) return;
            // Persist the outgoing track before selecting a new save profile.
            PersistClocks();
            if (SaveStore.GetInt("pref.difficulty.legacy." + id, -1) < 0)
                SaveStore.SetInt("pref.difficulty.legacy." + id, previous);
            SaveStore.SetInt("pref.difficulty." + id, difficulty);
            if (id == "99_WATERSORT" || id == "118_RINGSORT") SaveStore.SetInt("sortdiff." + id, difficulty);
            if (id == "59_SUDOKU") SaveStore.SetInt("pref.sudoku", difficulty);
            if (id == "80_MINESWEEPER") SaveStore.SetInt("pref.mines", difficulty);
            OnReferenceDifficultyChanged(id, difficulty);
            SaveStore.Flush();
        }

        // The module/profile adapter clears caches without deleting another
        // difficulty's progress. No rules or board generation live in this view.
        partial void OnReferenceDifficultyChanged(string id, int difficulty);

        // Text placed by the centre of its capital letters (as measured on the
        // recordings). Unity centres the line box, whose middle sits ~0.06 em
        // above the cap centre for the reference menu font.
        private Text SetupCapText(Transform parent, string value, float x, float capCentre, float width, int size, Color tint, TextAnchor alignment)
        {
            float height = size * 1.5f;
            var text = ReviewText(parent, value, x, capCentre - .06f * size - height / 2, width, height, size, tint);
            text.alignment = alignment; text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void SetupCentre(RectTransform rect, float cx, float cy, float width, float height)
        {
            Place(rect, cx - width / 2, cy - height / 2, width, height);
            rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = new Vector2(cx, -cy);
        }

        private Image SetupIcon(Transform parent, string name, string source, float cx, float cy, float width, float height, Color tint)
        {
            var sprite = Art.ReferenceIcon(source);
            if (sprite == null) return null;
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = sprite; image.preserveAspect = true;
            image.color = tint; image.raycastTarget = false;
            SetupCentre(image.rectTransform, cx, cy, width, height);
            return image;
        }

        // PLAY VS. BOT / PLAY VS. FRIEND reuse each duel screen's existing mode switch.
        private void SetupVersusMode(string id, bool vsBot)
        {
            switch (id)
            {
                case "117_REVERSI": SetReferenceReversiMode(vsBot); break;
                case "57_DOTSBOXES": SetReferenceDotsBoxesMode(vsBot); break;
                case "49_MEMORY": SetReferenceMemoryMode(vsBot); break;
                case "67_MANCALA": SetReferenceMancalaMode(vsBot); break;
                case "1_PINGPONG": SetReferencePingPongMode(vsBot); break;
                case "105_DARTS": SetReferenceDartsMode(vsBot); break;
                case "3_POOL": SetReferencePoolMode(vsBot); break;
                case "128_ANIMALTOWER": SetReferenceAnimalStackMode(vsBot); break;
                case "84_BATTLESHIP": SetReferenceSeaBattleMode(vsBot); break;
                case "145_GUESS_THE_PERSON": SetReferenceGuessPersonMode(vsBot); break;
                case "82_SOCCERSTARS": SetReferenceSoccerMode(vsBot); break;
                case "112_ARCHERY2": SetReferenceArcheryMode(vsBot); break;
                case "87_BACKGAMMON": SetReferenceBackgammonMode(vsBot); break;
                case "70_LUDO": SetReferenceLudoMode(vsBot); break;
                case "71_YAZY": SetReferenceYatzyMode(vsBot); break;
                case "66_CHESS2": SetReferenceChess2Mode(vsBot); break;
                case "23_DAMA": SetReferenceCheckersMode(vsBot); break;
                case "4_TRIS": case "44_CONNECT4":
                {
                    string[] modes; int current; Action<int> choose;
                    LobbyOptions(id, out modes, out current, out choose);
                    if (choose != null) choose(vsBot ? Mathf.Min(ReferenceDifficultyFor(id), 2) : 3);
                    break;
                }
            }
            SaveStore.Flush();
        }

        private void ShowReferenceLobby(PlayableGame game)
        {
            ++_screenSession;
            _lastScreenId = null;
            PersistClocks();
            int direction = _lobbyDirection; _lobbyDirection = 1;
            string id = game.Id;
            var info = SetupInfoFor(id);
            int tiers = ReferenceTierCount(id);
            ApplyDefaultDifficulty(id);
            bool versus = info != null && info.Versus, gearShown = info == null || info.Gear;
            bool helpShown = info == null || info.Help, levelLine = info == null || info.LevelLine;
            // A selection stored above this game's visible stops (e.g. the former
            // fifth tier) is clamped to the highest stop; its save stays on disk.
            if (RawReferenceDifficulty(id) > tiers - 1) SetReferenceDifficulty(id, tiers - 1);

            var page = ReviewPage(ReferenceDarkMode ? Grape.NightPage : Grape.DayPage, "Lobby");
            _back = LeaveSetupToLauncher;
            // f maps recorded y positions to this page height; s scales sizes.
            float h = ReviewHeight, f = h / 1612f, s = Mathf.Clamp(f, .72f, 1.12f), upper = 595 * f;

            // Original scenic lower panel, when recovered. Geometry fallback is
            // decorative, never a fake gameplay board or an input interceptor.
            var scenic = Art.ReferenceIcon("SetupBackground");
            if (!versus) { }   // the single-player layout has a plain page, as drawn
            else if (scenic != null)
            {
                var background = new GameObject("Lobby.ReferenceScenery", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                background.transform.SetParent(page, false); background.sprite = scenic; background.raycastTarget = false;
                Place(background.rectTransform, 0, upper, 720, h - upper);
            }
            else
            {
                var background = new GameObject("Lobby.SceneryFallback", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferenceSetupScenery)).GetComponent<ReferenceSetupScenery>();
                background.transform.SetParent(page, false); background.raycastTarget = false;
                background.color = ReferenceDarkMode ? Grape.NightSurface : Grape.C(0xDDD2F2);
                Place(background.rectTransform, 0, upper, 720, h - upper);
            }
            var crownSprite = Art.ReferenceIcon("BackgroundCrown");
            if (crownSprite != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    var crown = new GameObject("Original.BackgroundCrown." + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    crown.transform.SetParent(page, false); crown.sprite = crownSprite; crown.raycastTarget = false;
                    crown.sprite = Grape.Octagon; crown.color = ReferenceDarkMode ? Grape.NightSurfaceHi : Grape.C(0xC9B8EC);
                    Place(crown.rectTransform, 52 + i * 94, h - (h - upper) * .078f - 25, 38, 26);
                }
            }

            // Header band: poster (720 x 923, centred at y 283) under the game
            // colour at 70 % and a 23.5 % black cover (GrayCover_Default). The
            // 70 % is fitted to the recordings (poster weight ~0.23-0.30, colour
            // weight ~0.54); geometry from GameGraphicMask/GameGraphicIcon.
            Color band = info != null ? info.Band : (Color)ReviewPlum;
            var panel = Panel(page, band); panel.name = "Lobby.ReferenceArtwork";
            Place(panel, 0, 0, 720, upper); panel.GetComponent<Image>().raycastTarget = false;
            panel.gameObject.AddComponent<RectMask2D>();
            var poster = Art.ReferencePoster(id);
            if (poster != null)
            {
                var art = new GameObject("Original poster", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(panel, false); art.texture = poster; art.raycastTarget = false;
                Place(art.rectTransform, 0, 283 * f - 461.5f, 720, 923);
                if (!MotionInstant) UiMotion.Fade(art, .7f);   // JTransition opacity 0.7 s [D]
            }
            else
            {
                // The 17 later reconstructed games have no distributable poster
                // bitmap. Their existing code-native launcher illustration is a
                // closer fallback than the former flat colour and keeps every
                // setup recognisably tied to its game without copying APK pixels.
                var art = new GameObject("Lobby.CodeNativeArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork)).GetComponent<LauncherArtwork>();
                art.transform.SetParent(panel, false); art.SetGame(id); art.raycastTarget = false;
                Place(art.rectTransform, 0, -upper * .42f, 720, upper * 1.84f);
                if (!MotionInstant) UiMotion.Fade(art, .7f);
            }
            var tintLayer = Panel(panel, new Color(band.r, band.g, band.b, .70f)); tintLayer.name = "Lobby.BandTint";
            Stretch(tintLayer); tintLayer.GetComponent<Image>().raycastTarget = false;
            var cover = Panel(panel, new Color(0, 0, 0, ReferenceDarkMode ? .55f : .235f)); cover.name = "Lobby.BandCover";
            Stretch(cover); cover.GetComponent<Image>().raycastTarget = false;

            // Back (centre 66,160) and optional mini-game gear (centre 654.5,159.5), 96 px.
            float circle = 96 * s, headerCentre = 160 * f;
            ReviewCircle(page, "Lobby.Back", "chevron0", null, 66 - circle / 2, headerCentre - circle / 2, circle, Color.white, ReviewPink, LeaveSetupToLauncher);
            if (gearShown)
            {
                var settings = ReviewCircle(page, "Lobby.Settings", "gear", null, 654.5f - circle / 2, headerCentre - circle / 2, circle, Color.white, ReviewPink, () =>
                {
                    if (id == "145_GUESS_THE_PERSON") SaveStore.SetInt("setup.gearhint.guessperson", 1);
                    // Original: the gear opens the game's own SettingsMiniGame popup.
                    if (HasReferenceGameSettings(id)) { ShowReferenceGameSettings(game); return; }
                    _referenceSettingsReturn = () => ShowLobby(game);
                    ShowSettings();
                });
                var gear = new GameObject("Lobby.SettingsGear", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferenceSetupGear)).GetComponent<ReferenceSetupGear>();
                gear.transform.SetParent(settings.transform, false); gear.color = ReviewPink; gear.raycastTarget = false;
                Place(gear.rectTransform, circle * .18f, circle * .18f, circle * .64f, circle * .64f);
            }

            // Title: caps centred at y 164, box x 130-590 (GameTitle, autosize).
            string title = Loc.T(id == "118_RINGSORT" ? "Nuts and Bolts" : game.Title).ToUpperInvariant();
            int titleSize = Mathf.RoundToInt(61 * s);
            var heading = SetupCapText(page, title, 130, 164 * f, 460, titleSize, Color.white, TextAnchor.MiddleCenter);
            heading.name = "Lobby.Title"; heading.horizontalOverflow = HorizontalWrapMode.Wrap; heading.verticalOverflow = VerticalWrapMode.Truncate;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = Mathf.RoundToInt(31 * s); heading.resizeTextMaxSize = titleSize;

            // Description: original GameInfo text, first cap line at y 249, line
            // pitch 43 px, box x 27-693 (GameDescription: autosize 12.84 -> 10.1 units).
            string original = info != null ? info.Description : ReferenceLobbyInstructions(game);
            // English gets the reworded text; other languages keep their translations.
            string instructions = Loc.Current == "en" ? RewordedDescription(id) ?? original : Loc.T(original);
            int bodySize = Mathf.RoundToInt(40 * s);
            var rules = ReviewText(page, instructions, 27, 233 * f, 666, 255 * s, bodySize, Color.white);
            rules.name = "Lobby.Instructions"; rules.alignment = TextAnchor.UpperCenter; rules.lineSpacing = .757f;
            rules.resizeTextForBestFit = true; rules.resizeTextMinSize = Mathf.RoundToInt(31 * s); rules.resizeTextMaxSize = bodySize;
            rules.verticalOverflow = VerticalWrapMode.Truncate; rules.raycastTarget = false;

            // Favourite star: 92 px circle centred at (654.5, 525.5).
            float starSize = 92 * s;
            ReviewCircle(page, "Lobby.Favourite", "star", null, 654.5f - starSize / 2, 525.5f * f - starSize / 2, starSize, Color.white,
                IsFavourite(id) ? ReviewGold : new Color32(205, 205, 205, 255), () =>
            {
                SaveStore.SetInt("fav." + id, IsFavourite(id) ? 0 : 1); SaveStore.Flush();
                Play(Sfx.Pop); ShowLobby(game);
            });

            Action help = () => ShowHelp("How to play", HelpFor(id) ?? game.Summary, id);
            int selected = ReferenceDifficultyFor(id);

            // Versus card (#FCDDCA, x 80-639, y 612 to below PLAY VS. BOT, radius 40).
            float botY = 1180 * f, botHeight = 142 * s;
            if (versus)
            {
                var card = Panel(page, SetupVersusCard); card.name = "Lobby.VersusCard";
                Place(card, 80, 612 * f, 560, botY + botHeight + 35 * s - 612 * f);
                ReviewPlate(card, SetupVersusCard, 40 * s); card.GetComponent<Image>().raycastTarget = false;
            }
            Image accent = null;
            if (!versus)
            {
                // Line under the header in the selected difficulty colour.
                var line = Panel(page, Color.white); line.name = "Lobby.DifficultyAccent";
                Place(line, 0, upper, 720, 12 * s); accent = line.GetComponent<Image>(); accent.raycastTarget = false;
            }

            // Grape mascot: 480 px image (body 256 px) centred at y 690 (versus 606.5, smaller).
            float faceSize = (versus ? 330 : 480) * s, faceCentre = (versus ? 606.5f : 690f) * f;
            var faceHost = new GameObject("Lobby.DifficultyFace", typeof(RectTransform)).GetComponent<RectTransform>();
            faceHost.SetParent(page, false); Place(faceHost, (720 - faceSize) / 2, faceCentre - faceSize / 2, faceSize, faceSize);
            var faceSlots = new ReferenceDifficultyFaceSlot[2];
            for (int i = 0; i < faceSlots.Length; i++)
            {
                var slot = new GameObject("Reaction." + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(ReferenceDifficultyFaceSlot));
                slot.transform.SetParent(faceHost, false); Stretch(slot.GetComponent<RectTransform>());
                slot.GetComponent<Image>().raycastTarget = false; faceSlots[i] = slot.GetComponent<ReferenceDifficultyFaceSlot>();
                faceSlots[i].Tiers = tiers;   // 3 / 4 / 5 stops use the matching original face rig
            }

            if (helpShown)
            {
                // Single: x 600-706, y 1264-1364. Versus: on the card, x 543-650, y 600-702.
                var helpButton = versus
                    ? ReviewButton(page, "Lobby.Help", "?", SetupCardHelpPurple, help, 543, 600 * f, 107, 102 * s)
                    : ReviewButton(page, "Lobby.Help", "?", SetupHelpPurple, help, 600, 1264 * f, 107, 101 * s);
                ReviewPlate(helpButton.GetComponent<RectTransform>(), versus ? SetupCardHelpPurple : SetupHelpPurple, 16 * s);
                var helpLabel = helpButton.GetComponentInChildren<Text>(); helpLabel.font = Art.ReferenceMenuFont ?? helpLabel.font;
                helpLabel.fontSize = Mathf.RoundToInt(72 * s); helpLabel.color = Color.white;
            }

            // Difficulty word: caps centred at y 862 (versus 830.5); 86 px (versus 77).
            // Labels sit on a drum: the outgoing word rises and flattens while
            // the next one rises from below (recorded anim_2.844-4.217s).
            int labelSize = Mathf.RoundToInt((versus ? 77 : 86) * s);
            float labelCap = (versus ? 830.5f : 912f) * f, viewportHeight = 160 * s;
            var labelViewport = Panel(page, Color.clear); labelViewport.name = "Lobby.DifficultyLabel";
            Place(labelViewport, 30, labelCap - viewportHeight / 2, 660, viewportHeight); labelViewport.gameObject.AddComponent<RectMask2D>();
            labelViewport.GetComponent<Image>().raycastTarget = false;
            var difficultyLabels = new Text[tiers]; var difficultyGroups = new CanvasGroup[tiers];
            float labelCentre = viewportHeight / 2 - .06f * labelSize;
            for (int i = 0; i < tiers; i++)
            {
                difficultyLabels[i] = ReviewText(labelViewport, Loc.T(SortDifficultyNames[i]), 0, 0, 660, labelSize * 1.4f, labelSize, ReferenceDarkMode ? Color.Lerp(ReferenceDifficultyColors[i], Color.white, .35f) : i == 1 ? Grape.C(0x9A6200) : ReferenceDifficultyColors[i]);
                difficultyLabels[i].name = "Lobby.DifficultyLabel." + i; difficultyLabels[i].alignment = TextAnchor.MiddleCenter;
                difficultyLabels[i].horizontalOverflow = HorizontalWrapMode.Overflow; difficultyLabels[i].raycastTarget = false;
                SetupCentre(difficultyLabels[i].rectTransform, 330, labelCentre, 660, labelSize * 1.4f);
                difficultyGroups[i] = difficultyLabels[i].gameObject.AddComponent<CanvasGroup>();
            }

            // Slider: white pill 104 px high centred at y 1009.5 (versus 1001.5);
            // widths 426 / 520 / 612 for 3 / 4 / 5 stops; knob 123 px white
            // ring with a 66 px darker centre; knob stops measured per length.
            float sliderCentre = (versus ? 1001.5f : 1048f) * f, sliderHeight = 124 * s;
            float frameWidth = tiers >= 5 ? 612 : tiers == 4 ? 520 : 426;
            float knobStart = tiers >= 5 ? 90 : tiers == 4 ? 118.8f : 173.5f;
            float knobStep = tiers >= 5 ? 135 : tiers == 4 ? 160.8f : 186.5f;
            float frameLeft = 360 - frameWidth / 2;
            var sliderRect = Panel(page, Color.clear); sliderRect.name = "Lobby.DifficultySlider";
            Place(sliderRect, 0, sliderCentre - sliderHeight / 2, 720, sliderHeight);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0; slider.maxValue = tiers - 1; slider.wholeNumbers = false; slider.direction = Slider.Direction.LeftToRight;
            var railFill = Color.white;
            var rail = Panel(sliderRect, railFill); rail.name = "Difficulty.WhiteFrame";
            Place(rail, frameLeft, sliderHeight / 2 - 52 * s, frameWidth, 104 * s); ReviewPlate(rail, railFill, 52 * s); rail.GetComponent<Image>().raycastTarget = false;
            var track = new GameObject("Difficulty.ColourTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferenceSetupTrack)).GetComponent<ReferenceSetupTrack>();
            track.transform.SetParent(rail, false); track.Tiers = tiers; track.raycastTarget = false;
            Place(track.rectTransform, 17, 16 * s, frameWidth - 34, 72 * s);
            var dots = new Image[tiers];
            for (int i = 0; i < tiers; i++)
            {
                var dot = Panel(sliderRect, Color.white); dot.name = "Difficulty.Dot." + i;
                Place(dot, knobStart + i * knobStep - 10 * s, sliderHeight / 2 - 10 * s, 20 * s, 20 * s);
                dots[i] = dot.GetComponent<Image>(); dots[i].sprite = ReviewDisc(); dots[i].raycastTarget = false;
            }
            var area = new GameObject("Difficulty.HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(sliderRect, false); Place(area, knobStart, 0, knobStep * (tiers - 1), sliderHeight);
            // Unity's Slider stretches its handle rect to the full slider height,
            // so the round knob lives inside an unstretched holder (keeps it 123 x 123).
            var holder = new GameObject("Difficulty.HandleHolder", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(area, false); holder.anchorMin = new Vector2(0, 0); holder.anchorMax = new Vector2(0, 1);
            holder.pivot = new Vector2(.5f, .5f); holder.sizeDelta = new Vector2(123 * s, 0); holder.anchoredPosition = Vector2.zero;
            var knob = Panel(holder, Color.white); knob.name = "Difficulty.SelectedHandle";
            knob.anchorMin = knob.anchorMax = new Vector2(.5f, .5f); knob.pivot = new Vector2(.5f, .5f);
            knob.sizeDelta = new Vector2(123 * s, 123 * s); knob.anchoredPosition = Vector2.zero;
            knob.GetComponent<Image>().sprite = Grape.Octagon; knob.GetComponent<Image>().raycastTarget = false;
            var center = Panel(knob, ReferenceDifficultyColors[selected] * .8f); center.name = "Difficulty.HandleCentre";
            center.GetComponent<Image>().sprite = Grape.Octagon; center.GetComponent<Image>().raycastTarget = false;
            Stretch(center); center.offsetMin = new Vector2(28.5f * s, 28.5f * s); center.offsetMax = new Vector2(-28.5f * s, -28.5f * s);
            slider.handleRect = holder; slider.targetGraphic = knob.GetComponent<Image>();
            // Original Slider: m_Transition 0 (none) - the knob never greys on press [D].
            slider.transition = Selectable.Transition.None;
            slider.SetValueWithoutNotify(selected);
            // Original knob breathing (Scala on SliderHandleBackground): 1 -> 1.1 -> 1 every second.
            var knobPulse = UiMotion.Ensure<ReferenceKnobPulse>(knob.gameObject);
            knobPulse.enabled = !MotionInstant;

            if (!versus)
            {
                var swipe = ReviewText(page, Loc.T("Swipe to change difficulty"), 30, 1124 * f, 660, 44 * s, Mathf.RoundToInt(27 * s), ReferenceDarkMode ? Grape.C(0xBCAED6) : Grape.C(0x5C4C75));
                swipe.name = "Lobby.DifficultyHint"; swipe.alignment = TextAnchor.MiddleCenter; swipe.raycastTarget = false;
            }

            // Primary action: PLAY (x 177-544, y 1247-1382, "Level N" on level games)
            // or, in the versus layout, PLAY VS. BOT (x 128-592, y 1180-1322) and
            // PLAY VS. FRIEND (x 128-592, y 1382-1522).
            Button primary;
            Text progress = null;
            if (versus)
            {
                primary = ReviewButton(page, "Lobby.PlayBot", "", ReferenceDifficultyColors[selected], () => { SetupVersusMode(id, true); AnalyticsChooseMode(AnalyticsModes.VsBot); OpenGameFromSetup(game); }, 128, botY, 465, botHeight);
                ReviewPlate(primary.GetComponent<RectTransform>(), ReferenceDifficultyColors[selected], 22 * s);
                SetupIcon(primary.transform, "Lobby.PlayBot.Icon", "Setup_IconaCPU", 85, 71 * s, 79 * s, 102 * s, Color.white);
                SetupCapText(primary.transform, Loc.T("PLAY VS."), 172, 31.5f * s, 285, Mathf.RoundToInt(30 * s), new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft);
                SetupCapText(primary.transform, Loc.T("BOT"), 172, 94.5f * s, 285, Mathf.RoundToInt(72 * s), Color.white, TextAnchor.MiddleLeft);

                var friend = ReviewButton(page, "Lobby.PlayFriend", "", SetupFriendPurple, () =>
                {
                    SetupVersusMode(id, false); AnalyticsChooseMode(AnalyticsModes.VsFriend); OpenGameFromSetup(game);
                }, 128, 1382 * f, 465, 140 * s);
                ReviewPlate(friend.GetComponent<RectTransform>(), SetupFriendPurple, 22 * s);
                SetupIcon(friend.transform, "Lobby.PlayFriend.IconBack", "Setup_IconaPersona", 101.5f, 67 * s, 59 * s, 88 * s, new Color(1, 1, 1, .55f));
                SetupIcon(friend.transform, "Lobby.PlayFriend.Icon", "Setup_IconaPersona", 80.5f, 71 * s, 61 * s, 90 * s, Color.white);
                SetupCapText(friend.transform, Loc.T("PLAY VS."), 173, 30 * s, 285, Mathf.RoundToInt(30 * s), SetupFriendCaption, TextAnchor.MiddleLeft);
                SetupCapText(friend.transform, Loc.T("FRIEND"), 172, 88 * s, 285, Mathf.RoundToInt(72 * s), Color.white, TextAnchor.MiddleLeft);
            }
            else
            {
                primary = ReviewButton(page, "Lobby.Play", "", ReferenceDifficultyColors[selected], () => OpenGameFromSetup(game), 140, 1247 * f, 440, 136 * s);
                ReviewPlate(primary.GetComponent<RectTransform>(), ReferenceDifficultyColors[selected], 22 * s);
                SetupCapText(primary.transform, Loc.T("PLAY"), 0, (levelLine ? 48.5f : 65.5f) * s, 440, Mathf.RoundToInt(69 * s), Color.white, TextAnchor.MiddleCenter);
                if (levelLine)
                {
                    progress = SetupCapText(primary.transform, "", 0, 105 * s, 440, Mathf.RoundToInt(32 * s), Color.white, TextAnchor.MiddleCenter);
                    progress.name = "Lobby.Progress";
                }
            }

            Action<float> updateVisual = value =>
            {
                value = Mathf.Clamp(value, 0, tiers - 1);
                if (UiMotion.Reduced) value = Mathf.Round(value);
                int lower = Mathf.FloorToInt(value), upperTier = Mathf.CeilToInt(value);
                // Tint easing measured on the drag in Screen_Recording_20261122_123528
                // (face fill and knob centre vs knob position): fraction u gives
                // colour weight ~u^2 in both directions, e.g. u .50 -> .27, .66 -> .48, .87 -> .81 [O].
                float blend = value - lower; blend = blend * blend;
                Color tint = Color.Lerp(ReferenceDifficultyColors[lower], ReferenceDifficultyColors[upperTier], blend);
                // The original face only scrubs its clip: no bounce or tilt [O].
                faceSlots[0].Show(value, tint, 1, 1, 0);
                faceSlots[1].Show(value, tint, 0, 1, 0);
                for (int i = 0; i < difficultyLabels.Length; i++)
                {
                    float distance = Mathf.Clamp(i - value, -1, 1), away = Mathf.Abs(distance);
                    var rect = difficultyLabels[i].rectTransform;
                    rect.anchoredPosition = new Vector2(330, -(labelCentre + Mathf.Sin(distance * Mathf.PI / 2) * 62 * s));
                    rect.localScale = new Vector3(1, Mathf.Max(.05f, Mathf.Cos(distance * Mathf.PI / 2)), 1);
                    difficultyGroups[i].alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(away / .8f));
                }
                center.GetComponent<Image>().color = tint;
                for (int i = 0; i < dots.Length; i++) dots[i].color = i < value ? Color.white : Grape.C(0xBCAED6);
                float knobX = knobStart + value * knobStep - frameLeft - 17;
                track.FillEnd = Mathf.Clamp01(knobX / (frameWidth - 34)); track.SelectedColor = tint; track.SetVerticesDirty();
                primary.image.color = tint;
                if (accent != null) accent.color = tint;
            };
            var settle = UiMotion.Ensure<ReferenceSetupSettle>(sliderRect.gameObject);
            settle.Slider = slider; settle.Apply = value => updateVisual(value);
            knobPulse.Settle = settle;
            Action refreshProgress = () =>
            {
                if (progress != null) progress.text = Loc.Numbered("Level", Level(id == "99_WATERSORT" || id == "118_RINGSORT" ? SortTrack(id, selected) : id));
            };
            Action<int, bool> select = (tier, animate) =>
            {
                tier = Mathf.Clamp(tier, 0, tiers - 1);
                if (tier != selected) { selected = tier; SetReferenceDifficulty(id, tier); Play(Sfx.Tap); }
                refreshProgress();
                if (animate && !MotionInstant && Mathf.Abs(slider.value - tier) > .003f) settle.Begin(tier);
                else { slider.SetValueWithoutNotify(tier); updateVisual(tier); }
            };
            Action commit = () => select(Mathf.RoundToInt(slider.value), true);
            slider.onValueChanged.AddListener(value => updateVisual(value));
            // One full-height click/keyboard target per visible stop keeps the
            // automation IDs; drag forwarding keeps the whole rail draggable.
            for (int i = 0; i < tiers; i++)
            {
                int index = i;
                float left = i == 0 ? 0 : knobStart + (i - .5f) * knobStep;
                float right = i == tiers - 1 ? 720 : knobStart + (i + .5f) * knobStep;
                var option = ReviewButton(sliderRect, "Lobby.Option." + i, "", Color.clear, () => select(index, true), left, 0, right - left, sliderHeight);
                var forward = option.gameObject.AddComponent<ReferenceDifficultyHitArea>(); forward.Slider = slider;
                forward.Released = commit; forward.Pulse = knobPulse;
                var focus = Panel(option.transform, new Color(1, 1, 1, .22f)); Stretch(focus); ReviewPlate(focus, focus.GetComponent<Image>().color, 18); focus.GetComponent<Image>().raycastTarget = false;
                forward.Focus = focus.GetComponent<Image>(); forward.Focus.enabled = false;
            }

            updateVisual(selected); refreshProgress();
            // First-use pointer observed on Guess The Person in the original
            // runtime. It disappears after the settings gear is opened.
            if (id == "145_GUESS_THE_PERSON" && gearShown && SaveStore.GetInt("setup.gearhint.guessperson", 0) == 0)
            {
                var pointer = Panel(page, Color.white); pointer.name = "Lobby.SettingsHint.Pointer";
                Place(pointer, 628, 126 * f, 34, 34); pointer.localRotation = Quaternion.Euler(0, 0, 45);
                pointer.GetComponent<Image>().raycastTarget = false;
                var hint = Panel(page, Color.white); hint.name = "Lobby.SettingsHint";
                Place(hint, 260, 174 * f, 441, 178 * s); ReviewPlate(hint, Color.white, 18 * s);
                hint.GetComponent<Image>().raycastTarget = false;
                var hintText = ReviewText(hint, Loc.T("Tap here to change the\ngame settings!"), 18, 16 * s, 405, 146 * s, Mathf.RoundToInt(39 * s), Color.black);
                hintText.alignment = TextAnchor.MiddleCenter; hintText.lineSpacing = .9f; hintText.raycastTarget = false;
                hintText.resizeTextForBestFit = true; hintText.resizeTextMinSize = Mathf.RoundToInt(24 * s); hintText.resizeTextMaxSize = Mathf.RoundToInt(39 * s);
            }
            Debug.Log("ReferenceLobby id=" + id + " layout=" + (versus ? "versus" : "single") + " tiers=" + tiers + " selected=" + selected
                + " gear=" + gearShown + " help=" + helpShown + " level=" + (progress != null ? progress.text : "none"));
            // Original: no slide; the setup fades in from white (launcher-parity 2026-11-26).
            RevealSetupIfEntering(direction);
        }

        // Settings > Default difficulty, only for games never set or played.
        private void ApplyDefaultDifficulty(string id)
        {
            int wanted = PlayerPrefs.GetInt(DefaultDifficultyKey, 0);
            if (wanted == 0 || SaveStore.GetInt("pref.difficulty." + id, -1) >= 0 || HomePlays(id) > 0) return;
            if (SaveStore.DefaultDifficultyFor(id) != 0 || HomeLevel(id) > 1) return;
            SetReferenceDifficulty(id, wanted);
        }

        private static string ReferenceLobbyInstructions(PlayableGame game)
        {
            string help = HelpFor(game.Id) ?? game.Summary;
            string[] paragraphs = help.Split(new[] { "\n\n" }, StringSplitOptions.None);
            // Fallback only for games without an original description.
            return paragraphs[0];
        }
    }
}
