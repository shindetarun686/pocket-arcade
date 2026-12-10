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

        // Tier names under the slider (paper design): the five stops of the mock-ups.
        private static readonly string[] PaperLobbyTierNames = { "Easy", "Medium", "Hard", "Extra", "Ultra" };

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

            var page = ReviewPage(PaperPage, "Lobby");
            _back = LeaveSetupToLauncher;

            // Header: back arrow, game title in the slab font, favourite star, game-settings gear.
            PaperGameIconButton(page, "Lobby.Back", "PaperBack", 16, 88, 80, 44, PaperText2, LeaveSetupToLauncher);
            string title = Loc.T(id == "118_RINGSORT" ? "Nuts and Bolts" : game.Title);
            var heading = ReviewText(page, title, 112, 88, gearShown ? 408 : 520, 80, 40, PaperText);
            heading.name = "Lobby.Title"; heading.alignment = TextAnchor.MiddleLeft; heading.raycastTarget = false;
            heading.horizontalOverflow = HorizontalWrapMode.Wrap; heading.verticalOverflow = VerticalWrapMode.Truncate;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 26; heading.resizeTextMaxSize = 40;

            bool favourite = IsFavourite(id);
            PaperGameIconButton(page, "Lobby.Favourite", favourite ? "PaperStarFill" : "PaperStar", 528, 88, 80, 44,
                favourite ? PaperAccent : PaperText2, () =>
            {
                SaveStore.SetInt("fav." + id, IsFavourite(id) ? 0 : 1); SaveStore.Flush();
                Play(Sfx.Pop); ShowLobby(game);
                Toast(IsFavourite(id) ? "Added to favourites" : "Removed from favourites", ReferenceDarkMode ? Grape.C(0x3A2D3C) : PaperText);
            });
            if (gearShown)
            {
                PaperGameIconButton(page, "Lobby.Settings", "PaperGear", 616, 88, 80, 44, PaperText2, () =>
                {
                    if (id == "145_GUESS_THE_PERSON") SaveStore.SetInt("setup.gearhint.guessperson", 1);
                    // Original: the gear opens the game's own SettingsMiniGame popup.
                    if (HasReferenceGameSettings(id)) { ShowReferenceGameSettings(game); return; }
                    _referenceSettingsReturn = () => ShowLobby(game);
                    ShowSettings();
                });
            }

            // Description in muted text, as tall as it needs; everything below follows it.
            string original = info != null ? info.Description : ReferenceLobbyInstructions(game);
            // English gets the reworded text; other languages keep their translations.
            string instructions = Loc.Current == "en" ? RewordedDescription(id) ?? original : Loc.T(original);
            var rules = ReviewText(page, instructions, 32, 184, 656, 40, 28, PaperText2, false);
            rules.name = "Lobby.Instructions"; rules.alignment = TextAnchor.UpperLeft; rules.lineSpacing = 1.1f;
            rules.horizontalOverflow = HorizontalWrapMode.Wrap; rules.verticalOverflow = VerticalWrapMode.Overflow; rules.raycastTarget = false;
            float descH = Mathf.Clamp(rules.preferredHeight, 40, 200);
            rules.rectTransform.sizeDelta = new Vector2(656, descH);

            // Game picture: rounded square, 300 px (smaller on short screens so Play stays on screen).
            float picY = 184 + descH + 32;
            float picSize = Mathf.Clamp(ReviewHeight - picY - 340 - 104 - 32, 200, 300);
            var picture = PaperCard(page, (720 - picSize) / 2, picY, picSize, picSize, 40);
            picture.name = "Lobby.ReferenceArtwork";
            picture.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            PaperGamePicture(picture, id, picSize);
            float picBottom = picY + picSize;

            // Small muted "Difficulty" caption above the face and name.
            var difficultyCaption = ReviewText(page, PaperT("Difficulty", "Difficulty"), 160, picBottom + 38, 400, 34, 24, PaperText2, false);
            difficultyCaption.name = "Lobby.DifficultyCaption"; difficultyCaption.alignment = TextAnchor.MiddleCenter; difficultyCaption.raycastTarget = false;

            Action help = () => ShowHelp("How to play", HelpFor(id) ?? game.Summary, id);
            int selected = ReferenceDifficultyFor(id);

            // Grape mascot: 88 px, sitting just left of the difficulty name; the face swaps at every step.
            float nameY = picBottom + 92, faceSize = 88, faceGap = 14, faceY = nameY + 32 - faceSize / 2;
            var faceHost = new GameObject("Lobby.DifficultyFace", typeof(RectTransform)).GetComponent<RectTransform>();
            faceHost.SetParent(page, false); Place(faceHost, (720 - faceSize) / 2, faceY, faceSize, faceSize);
            var faceSlots = new ReferenceDifficultyFaceSlot[2];
            for (int i = 0; i < faceSlots.Length; i++)
            {
                var slot = new GameObject("Reaction." + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(ReferenceDifficultyFaceSlot));
                slot.transform.SetParent(faceHost, false); Stretch(slot.GetComponent<RectTransform>());
                slot.GetComponent<Image>().raycastTarget = false; faceSlots[i] = slot.GetComponent<ReferenceDifficultyFaceSlot>();
                faceSlots[i].Tiers = tiers;   // 3 / 4 / 5 stops use the matching original face rig
            }

            // Difficulty name under the face (56 px slab). Labels sit on a drum: the outgoing word
            // rises and flattens while the next one rises from below.
            int labelSize = 60;
            float viewportHeight = 96;
            var labelViewport = Panel(page, Color.clear); labelViewport.name = "Lobby.DifficultyLabel";
            Place(labelViewport, 30, nameY + 32 - viewportHeight / 2, 660, viewportHeight); labelViewport.gameObject.AddComponent<RectMask2D>();
            labelViewport.GetComponent<Image>().raycastTarget = false;
            var difficultyLabels = new Text[tiers]; var difficultyGroups = new CanvasGroup[tiers];
            float labelCentre = viewportHeight / 2 - .06f * labelSize;
            for (int i = 0; i < tiers; i++)
            {
                difficultyLabels[i] = ReviewText(labelViewport, PaperT(PaperLobbyTierNames[Mathf.Min(i, PaperLobbyTierNames.Length - 1)], SortDifficultyNames[Mathf.Min(i, SortDifficultyNames.Length - 1)]), 0, 0, 660, labelSize * 1.4f, labelSize, PaperText);
                difficultyLabels[i].name = "Lobby.DifficultyLabel." + i; difficultyLabels[i].alignment = TextAnchor.MiddleCenter;
                difficultyLabels[i].horizontalOverflow = HorizontalWrapMode.Overflow; difficultyLabels[i].raycastTarget = false;
                SetupCentre(difficultyLabels[i].rectTransform, 330, labelCentre, 660, labelSize * 1.4f);
                difficultyGroups[i] = difficultyLabels[i].gameObject.AddComponent<CanvasGroup>();
            }

            // Slider: thin line, accent fill up to the ring handle, one dot per stop (x 64 to 656).
            float sliderTop = picBottom + 198, sliderHeight = 96, sliderCentre = sliderTop + 24;
            float railLeft = 64, railWidth = 592;
            float knobStart = railLeft, knobStep = railWidth / Mathf.Max(1, tiers - 1);
            var sliderRect = Panel(page, Color.clear); sliderRect.name = "Lobby.DifficultySlider";
            Place(sliderRect, 0, sliderCentre - sliderHeight / 2, 720, sliderHeight);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0; slider.maxValue = tiers - 1; slider.wholeNumbers = false; slider.direction = Slider.Direction.LeftToRight;
            var rail = Panel(sliderRect, PaperHair2); rail.name = "Difficulty.Rail";
            Place(rail, railLeft, sliderHeight / 2 - 2, railWidth, 4); ReviewPlate(rail, PaperHair2, 2); rail.GetComponent<Image>().raycastTarget = false;
            var fill = Panel(sliderRect, PaperAccent); fill.name = "Difficulty.Fill";
            Place(fill, railLeft, sliderHeight / 2 - 4, 8, 8); ReviewPlate(fill, PaperAccent, 4); fill.GetComponent<Image>().raycastTarget = false;
            var dots = new Image[tiers];
            for (int i = 0; i < tiers; i++)
            {
                var dot = PaperDisc(sliderRect, knobStart + i * knobStep - 6, sliderHeight / 2 - 6, 12, PaperHair2); dot.name = "Difficulty.Dot." + i;
                dots[i] = dot.GetComponent<Image>();
            }
            var area = new GameObject("Difficulty.HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(sliderRect, false); Place(area, knobStart, 0, knobStep * (tiers - 1), sliderHeight);
            // Unity's Slider stretches its handle rect to the full slider height,
            // so the round knob lives inside an unstretched holder.
            var holder = new GameObject("Difficulty.HandleHolder", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(area, false); holder.anchorMin = new Vector2(0, 0); holder.anchorMax = new Vector2(0, 1);
            holder.pivot = new Vector2(.5f, .5f); holder.sizeDelta = new Vector2(48, 0); holder.anchoredPosition = Vector2.zero;
            var knob = Panel(holder, PaperAccent); knob.name = "Difficulty.SelectedHandle";
            knob.anchorMin = knob.anchorMax = new Vector2(.5f, .5f); knob.pivot = new Vector2(.5f, .5f);
            knob.sizeDelta = new Vector2(48, 48); knob.anchoredPosition = Vector2.zero;
            knob.GetComponent<Image>().sprite = ReviewDisc(); knob.GetComponent<Image>().raycastTarget = false;
            var center = Panel(knob, PaperSurface); center.name = "Difficulty.HandleCentre";
            center.GetComponent<Image>().sprite = ReviewDisc(); center.GetComponent<Image>().raycastTarget = false;
            Stretch(center); center.offsetMin = new Vector2(4, 4); center.offsetMax = new Vector2(-4, -4);
            slider.handleRect = holder; slider.targetGraphic = knob.GetComponent<Image>();
            // Original Slider: m_Transition 0 (none) - the knob never greys on press [D].
            slider.transition = Selectable.Transition.None;
            slider.SetValueWithoutNotify(selected);
            // Original knob breathing (Scala on SliderHandleBackground): 1 -> 1.1 -> 1 every second.
            var knobPulse = UiMotion.Ensure<ReferenceKnobPulse>(knob.gameObject);
            knobPulse.enabled = !MotionInstant;

            // Step names under the slider: first and last at the line ends, the others under their dots.
            float tickY = sliderTop + 48 + 8;
            var tickLabels = new Text[tiers];
            for (int i = 0; i < tiers; i++)
            {
                float cx = knobStart + i * knobStep;
                float tx = i == 0 ? railLeft : i == tiers - 1 ? railLeft + railWidth - 140 : cx - 70;
                tickLabels[i] = ReviewText(page, PaperT(PaperLobbyTierNames[Mathf.Min(i, PaperLobbyTierNames.Length - 1)], SortDifficultyNames[Mathf.Min(i, SortDifficultyNames.Length - 1)]), tx, tickY, 140, 30, 22, PaperText3, false);
                tickLabels[i].name = "Lobby.Tick." + i; tickLabels[i].raycastTarget = false;
                tickLabels[i].alignment = i == 0 ? TextAnchor.MiddleLeft : i == tiers - 1 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
                tickLabels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // Primary action: Play with "Level N" under it and the square help button, or in the
            // two-player layout the outlined Play vs Bot and the filled Play vs Friend (no Play button).
            float buttonsY = tickY + 30 + 56;
            Text progress = null;
            if (versus)
            {
                float bw = 316;
                var bot = PaperSecondaryButton(page, "Lobby.PlayBot", "", 32, buttonsY, bw, 88, PaperPage,
                    () => { SetupVersusMode(id, true); AnalyticsChooseMode(AnalyticsModes.VsBot); OpenGameFromSetup(game); }, 32, 20);
                PaperGameButtonContent(bot.transform, bw - 4, 84, "PaperBot", PaperT("Play vs Bot", "Play vs. Bot"), 32, PaperText);
                var friend = PaperPrimaryButton(page, "Lobby.PlayFriend", "", 372, buttonsY, bw, 88, () =>
                {
                    SetupVersusMode(id, false); AnalyticsChooseMode(AnalyticsModes.VsFriend); OpenGameFromSetup(game);
                }, 32, 20);
                PaperGameButtonContent(friend.transform, bw, 88, "PaperUser", PaperT("Play vs Friend", "Play vs. Friend"), 32, PaperOnAccent);
                if (helpShown)
                {
                    var helpButton = PaperSecondaryButton(page, "Lobby.Help", "", 316, buttonsY + 88 + 32, 88, 88, PaperPage, help, 32, 20);
                    PaperIcon(helpButton.transform, "PaperHelp", 22, 20, 40, PaperText);
                }
            }
            else
            {
                float playWidth = helpShown ? 528 : 656;
                var primary = PaperPrimaryButton(page, "Lobby.Play", "", 32, buttonsY, playWidth, 104, () => OpenGameFromSetup(game), 32, 20);
                var playLabel = ReviewText(primary.transform, Loc.T("Play"), 8, levelLine ? 10 : 0, playWidth - 16, levelLine ? 48 : 104, 36, PaperOnAccent);
                playLabel.alignment = TextAnchor.MiddleCenter; playLabel.raycastTarget = false;
                playLabel.resizeTextForBestFit = true; playLabel.resizeTextMinSize = 20; playLabel.resizeTextMaxSize = 36;
                if (levelLine)
                {
                    var onAccent = PaperOnAccent; onAccent.a = .85f;
                    progress = ReviewText(primary.transform, "", 8, 58, playWidth - 16, 32, 24, onAccent, false);
                    progress.name = "Lobby.Progress"; progress.alignment = TextAnchor.MiddleCenter; progress.raycastTarget = false;
                }
                if (helpShown)
                {
                    var helpButton = PaperSecondaryButton(page, "Lobby.Help", "", 584, buttonsY, 104, 104, PaperPage, help, 32, 20);
                    PaperIcon(helpButton.transform, "PaperHelp", 28, 28, 44, PaperText);
                }
            }

            Action<float> updateVisual = value =>
            {
                value = Mathf.Clamp(value, 0, tiers - 1);
                if (UiMotion.Reduced) value = Mathf.Round(value);
                int lower = Mathf.FloorToInt(value), upperTier = Mathf.CeilToInt(value);
                // Tint easing measured on the drag in Screen_Recording_20261122_123528
                // (face fill vs knob position): fraction u gives colour weight ~u^2 in both directions [O].
                float blend = value - lower; blend = blend * blend;
                Color tint = Color.Lerp(ReferenceDifficultyColors[lower], ReferenceDifficultyColors[upperTier], blend);
                // The original face only scrubs its clip: no bounce or tilt [O].
                faceSlots[0].Show(value, tint, 1, 1, 0);
                faceSlots[1].Show(value, tint, 0, 1, 0);
                for (int i = 0; i < difficultyLabels.Length; i++)
                {
                    float distance = Mathf.Clamp(i - value, -1, 1), away = Mathf.Abs(distance);
                    var rect = difficultyLabels[i].rectTransform;
                    rect.anchoredPosition = new Vector2(330 + (faceSize + faceGap) / 2, -(labelCentre + Mathf.Sin(distance * Mathf.PI / 2) * 40));
                    rect.localScale = new Vector3(1, Mathf.Max(.05f, Mathf.Cos(distance * Mathf.PI / 2)), 1);
                    difficultyGroups[i].alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(away / .8f));
                }
                // Face follows the width of the shown name so face + name stay centred as one group.
                float nameW = Mathf.Lerp(difficultyLabels[lower].preferredWidth, difficultyLabels[upperTier].preferredWidth, value - lower);
                Place(faceHost, 360 - (faceSize + faceGap + nameW) / 2, faceY, faceSize, faceSize);
                int active = Mathf.RoundToInt(value);
                for (int i = 0; i < dots.Length; i++) dots[i].color = i <= value + .001f ? PaperAccent : PaperHair2;
                for (int i = 0; i < tickLabels.Length; i++) tickLabels[i].color = i == active ? PaperText : PaperText3;
                fill.sizeDelta = new Vector2(Mathf.Max(8, value * knobStep), 8);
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
                var focus = Panel(option.transform, PaperHair); Stretch(focus); ReviewPlate(focus, PaperHair, 18); focus.GetComponent<Image>().raycastTarget = false;
                forward.Focus = focus.GetComponent<Image>(); forward.Focus.enabled = false;
            }

            updateVisual(selected); refreshProgress();
            // First-use pointer observed on Guess The Person in the original
            // runtime. It disappears after the settings gear is opened.
            if (id == "145_GUESS_THE_PERSON" && gearShown && SaveStore.GetInt("setup.gearhint.guessperson", 0) == 0)
            {
                var hintFill = ReferenceDarkMode ? Grape.C(0x3A2D3C) : PaperText;
                var pointer = Panel(page, hintFill); pointer.name = "Lobby.SettingsHint.Pointer";
                Place(pointer, 640, 164, 28, 28); pointer.localRotation = Quaternion.Euler(0, 0, 45);
                pointer.GetComponent<Image>().raycastTarget = false;
                var hint = Panel(page, hintFill); hint.name = "Lobby.SettingsHint";
                Place(hint, 300, 176, 388, 112); ReviewPlate(hint, hintFill, 20);
                hint.GetComponent<Image>().raycastTarget = false;
                var hintText = ReviewText(hint, PaperT("Tap here to change the\ngame settings", "Tap here to change the\ngame settings!"), 18, 8, 352, 96, 30, PaperPage, false);
                hintText.alignment = TextAnchor.MiddleCenter; hintText.raycastTarget = false;
                hintText.resizeTextForBestFit = true; hintText.resizeTextMinSize = 20; hintText.resizeTextMaxSize = 30;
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
