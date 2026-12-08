using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Settings in two tabs: "Basics" (control room) and "Play & About".
    // Every existing preference keeps its key and behaviour.
    public sealed partial class PocketArcadeApp
    {
        private int _settingsTab;
        private const string DefaultDifficultyKey = "home.defaultDifficulty";

        private void BuildReferenceSettingsContents(RectTransform page)
        {
            EnsureReferenceSettingsPreferences();
            float h = ReviewHeight;
            HomeGradient(page, Grape.C(ReferenceDarkMode ? 0x150E22 : 0xF6F1FF), Grape.C(ReferenceDarkMode ? 0x150E22 : 0xE8DEFA), 0, 0, 720, h);
            HomeGradient(page, Grape.C(0x4A2380), Grape.C(0x2E1A4F), 0, 0, 720, 190);
            var back = HomeShape(page, "TopBar.Back", Grape.Octagon, Color.white, 32, 90, 76, 76, CloseReferenceSettings);
            Glyph(back.transform, "chevron0", Grape.DayPrimary, 18, 18, 40, 40);
            GrapeDrop(back, 6);
            ReviewText(page, Loc.Current == "en" ? "Settings" : Loc.T("SETTINGS"), 132, 90, 540, 76, 44, Color.white);
            HomeTabs(page, 208, _settingsTab, "Basics", "Play & About", "Settings.Tab.", tab => { _settingsTab = tab; ShowVideoSettings(); });

            const float top = 300;
            var viewport = Panel(page, Color.clear); viewport.name = "Settings.Viewport";
            Place(viewport, 0, top, 720, Mathf.Max(200, h - top));
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Settings.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false); scroll.content = body;

            float end = _settingsTab == 0 ? BuildSettingsBasics(page, body) : BuildSettingsPlayAbout(page, body);
            Place(body, 0, 0, 720, Mathf.Max(end, h - top));
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
            Debug.Log("ReferenceSettings language=" + Loc.Current + " setting=" + Loc.Setting + " dark=" + ReferenceDarkMode);
        }

        // ---- Basics ------------------------------------------------------------

        private float BuildSettingsBasics(RectTransform page, RectTransform body)
        {
            // Volume: the mascot sings while ten bars fill up.
            var volume = HomePlate(body, 32, 16, 656, 250, Grape.C(0x8A4FD6), 12);
            HomeArt(volume, "DifficultyEasy", -19, -5, 250, 250);
            HomeArt(volume, "VolumeNotes", 168, 2, 68, 86);
            ReviewText(volume, Loc.T("VOLUME"), 236, 24, 220, 40, 26, Grape.C(0xFFD25A));
            var percent = ReviewText(volume, Mathf.RoundToInt(_volume * 100) + "%", 420, 20, 200, 52, 44, Color.white);
            percent.alignment = TextAnchor.MiddleRight;
            SettingsBars(volume, "Settings.Volume", new Rect(233, 84, 400, 132), 10, 0, 1, _volume, Grape.C(0xFFC23D), new Color(1, 1, 1, .27f), true, false, value =>
            {
                _volume = value; PlayerPrefs.SetFloat("settings.volume", value); PlayerPrefs.Save();
                percent.text = Mathf.RoundToInt(value * 100) + "%";
            });

            // Music (not part of this build), sound and vibration.
            SettingsTile(body, "Settings.Music", 32, "Music", "Tile_music", 0x2F9BE8, false, "SOON", null);
            SettingsTile(body, "Settings.SoundTile", 256, "Sound", "Tile_sound", 0xF0467C, _sound, _sound ? "ON" : "OFF", () =>
            {
                _sound = !_sound; PlayerPrefs.SetInt("settings.sound", _sound ? 1 : 0); PlayerPrefs.Save(); ShowVideoSettings();
            });
            SettingsTile(body, "Settings.Vibration", 480, "Vibration", "Tile_vibe", 0xFF7A45, _haptics, _haptics ? "ON" : "OFF", () =>
            {
                _haptics = !_haptics; PlayerPrefs.SetInt("settings.haptics", _haptics ? 1 : 0); PlayerPrefs.Save(); Buzz(); ShowVideoSettings();
            });

            // Appearance: two skies.
            ReviewText(body, Loc.T("Appearance"), 36, 546, 500, 44, 32, ReviewInk);
            for (int i = 0; i < 2; i++)
            {
                int dark = i;
                float x = 32 + i * 336;
                if ((i == 1) == ReferenceDarkMode) HomePlate(body, x - 8, 594, 336, 216, Grape.C(0xFFC23D), 0, 38);
                var sky = HomeShape(body, i == 0 ? "Settings.LightMode" : "Settings.DarkMode", Art.ReferenceIcon(i == 0 ? "Sky_day" : "Sky_night"), Color.white, x, 602, 320, 200, () =>
                {
                    PlayerPrefs.SetInt("settings.reference.darkmode", dark); PlayerPrefs.Save(); ShowVideoSettings();
                });
                sky.image.type = Image.Type.Simple;
                HomeArt(sky.transform, i == 0 ? "DifficultyEasy" : "DifficultyUltraHard", 18, 82, 124, 124);
                var word = ReviewText(sky.transform, Loc.T(i == 0 ? "Day" : "Night"), 150, 138, 160, 50, 34, i == 0 ? Grape.C(0x3A2200) : Color.white);
                word.alignment = TextAnchor.MiddleCenter;
            }

            // Display.
            var display = SettingsBox(body, "Settings.Display", 32, 834, 656, 196, HomeCard, 36, 6);
            ReviewText(display, Loc.T("Resolution"), 28, 30, 190, 44, 28, ReviewInk);
            float resolution = Mathf.Clamp(PlayerPrefs.GetFloat("settings.reference.resolution", 1), .5f, 1);
            var scale = ReviewText(display, Mathf.RoundToInt(resolution * 100) + "%", 548, 30, 90, 44, 30, Grape.C(0x2FB67C));
            scale.alignment = TextAnchor.MiddleRight;
            Color off = Grape.C(ReferenceDarkMode ? 0x463663 : 0xE4DBF6);
            var resolutionSlider = SettingsBars(display, "Settings.Resolution", new Rect(209, 22, 336, 60), 8, .5f, 1, resolution, Grape.C(0x2FB67C), off, false, false, value =>
            {
                PlayerPrefs.SetFloat("settings.reference.resolution", value); PlayerPrefs.Save();
                scale.text = Mathf.RoundToInt(value * 100) + "%";
                ApplyReferenceResolution(value);
            });
#if UNITY_EDITOR
            resolutionSlider.interactable = false;
#endif
            ReviewText(display, Loc.T("Max FPS"), 28, 122, 190, 44, 28, ReviewInk);
            int cap = ReferenceFpsPreference();
            var limit = ReviewText(display, cap.ToString(), 548, 122, 90, 44, 30, Grape.C(0x2F9BE8));
            limit.alignment = TextAnchor.MiddleRight;
            SettingsBars(display, "Settings.MaximumFPS", new Rect(209, 114, 336, 60), 8, 30, 120, cap, Grape.C(0x2F9BE8), off, false, true, value =>
            {
                int frames = Mathf.RoundToInt(value); PlayerPrefs.SetInt("settings.reference.fps", frames); PlayerPrefs.Save();
                limit.text = frames.ToString();
                ApplyReferenceFrameLimit(frames);
            });

            // Language, targeted ads (not part of this build) and additional settings.
            SettingsGeneralTile(body, "Settings.Language", 32, "Language", Loc.PickerNames[Loc.PickerIndex], 0x6B2FB3,
                () => ShowReferenceLanguagePicker(body, new Rect(32, 1062, 322, 150)), true);
            SettingsGeneralTile(body, "Settings.TargetedAds", 256, "Targeted Ads", "Off", 0x9A6B3F, null, false);
            SettingsGeneralTile(body, "Settings.Additional", 480, "More", "Settings", 0xE8A600, () => ShowReferenceAdditionalSettings(page), true);

            string disclosure = AdsEnabled ? "ads and usage analytics" : "usage analytics, no ad tracking";
            var footer = SettingsWord(body, "Pocket Arcade · plays offline · " + disclosure, 30, 1244, 660, 44, 22, HomeMuted, TextAnchor.MiddleCenter);
            footer.name = "Settings.Footer";
            return 1310;
        }

        private void SettingsTile(RectTransform body, string name, float x, string title, string icon, int colour, bool on, string state, Action change)
        {
            Color fill = on ? Grape.C(colour) : Grape.C(ReferenceDarkMode ? 0x463663 : 0xE4DBF6);
            Color ink = on ? Color.white : HomeMuted;
            var tile = HomeShape(body, name, GrapeBevel, fill, x, 298, 208, 218, change ?? (() => { }));
            GrapeDrop(tile, 10);
            tile.interactable = change != null;
            HomeArt(tile.transform, icon, 44, 20, 120, 96).color = ink;
            ReviewText(tile.transform, Loc.T(title), 0, 118, 208, 40, 29, ink).alignment = TextAnchor.MiddleCenter;
            Color pillColour = on ? Color.white : new Color(0, 0, 0, .13f);
            var pill = HomePlate(tile.transform, 54, 162, 100, 36, pillColour, 0, 18);
            ReviewText(pill, Loc.T(state), 0, 0, 100, 36, 20, on ? Grape.C(colour) : ink).alignment = TextAnchor.MiddleCenter;
        }

        private void SettingsGeneralTile(RectTransform body, string name, float x, string title, string value, int colour, Action action, bool available)
        {
            var tile = HomeShape(body, name, GrapeBevel, Grape.C(colour), x, 1062, 208, 150, action ?? (() => { }));
            GrapeDrop(tile, 9);
            tile.interactable = available;
            var heading = ReviewText(tile.transform, Loc.T(title), 4, 34, 200, 40, 25, Color.white);
            heading.alignment = TextAnchor.MiddleCenter;
            var pill = HomePlate(tile.transform, 34, 86, 140, 40, Color.white, 0, 20);
            var caption = ReviewText(pill, title == "Language" ? value : Loc.T(value), 6, 0, 128, 40, 21, Grape.C(colour));
            caption.alignment = TextAnchor.MiddleCenter;
            caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 14; caption.resizeTextMaxSize = 21;
        }

        // A slider drawn as a row of bars (rising for volume) that fill with the value.
        private Slider SettingsBars(Transform parent, string name, Rect area, int count, float min, float max, float value,
            Color on, Color off, bool rising, bool whole, Action<float> changed)
        {
            var host = Panel(parent, Color.clear); host.name = name; Place(host, area.x, area.y, area.width, area.height);
            float step = area.width / count;
            var bars = new Image[count];
            for (int i = 0; i < count; i++)
            {
                float width = rising ? step * .75f : step * .81f, height = rising ? 30 + i * 9 : width;
                var bar = Panel(host, off);
                Place(bar, i * step + (step - width) / 2, rising ? area.height - height : (area.height - height) / 2, width, height);
                bars[i] = bar.GetComponent<Image>(); bars[i].raycastTarget = false;
                if (rising) ReviewPlate(bar, off, width / 2); else bars[i].sprite = Grape.Octagon;
            }
            var handles = new GameObject("Handles", typeof(RectTransform)).GetComponent<RectTransform>();
            handles.SetParent(host, false); Stretch(handles);
            var handle = Panel(handles, Color.clear); handle.sizeDelta = new Vector2(48, 0);
            handle.GetComponent<Image>().raycastTarget = false;
            if (rising)
            {
                var ring = Panel(handle, Color.white); ring.anchorMin = ring.anchorMax = new Vector2(.5f, .5f);
                ring.sizeDelta = new Vector2(48, 48); ring.anchoredPosition = Vector2.zero;
                ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
                var core = Panel(ring, Grape.DayPrimary); core.anchorMin = core.anchorMax = new Vector2(.5f, .5f);
                core.sizeDelta = new Vector2(24, 24); core.anchoredPosition = Vector2.zero;
                core.GetComponent<Image>().sprite = ReviewDisc(); core.GetComponent<Image>().raycastTarget = false;
            }
            var slider = host.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.handleRect = handle; slider.minValue = min; slider.maxValue = max; slider.wholeNumbers = whole;
            slider.SetValueWithoutNotify(value);
            Action<float> paint = v =>
            {
                int lit = Mathf.RoundToInt(Mathf.InverseLerp(min, max, v) * count);
                for (int i = 0; i < count; i++) bars[i].color = i < lit ? on : off;
            };
            paint(value);
            slider.onValueChanged.AddListener(v => { paint(v); changed(v); });
            return slider;
        }

        // ---- Play & About ------------------------------------------------------

        private float BuildSettingsPlayAbout(RectTransform page, RectTransform body)
        {
            var play = SettingsCard(body, 12, 313, Loc.T("Gameplay"), "game");
            var box = SettingsBox(play, "Difficulty", 20, 75, 626, 220, SettingsInner, 20, 5);
            ReviewText(box, Loc.T("Default difficulty"), 26, 14, 500, 38, 26, SettingsText);
            ReviewText(box, Loc.T("Used for games you have not set yet"), 26, 48, 560, 30, 19, SettingsMutedText, false);
            int chosen = PlayerPrefs.GetInt(DefaultDifficultyKey, 0);
            string[] art = { "DifficultyEasy", "DifficultyMedium", "DifficultyHard", "DifficultyExtraHard", "DifficultyUltraHard" };
            string[] words = { "Easy", "Medium", "Hard", "Extra", "Ultra" };
            for (int i = 0; i < art.Length; i++)
            {
                int tier = i;
                float centre = 73 + i * 120;
                var pick = HomeShape(box, "Settings.Difficulty." + i, null, i == chosen ? SettingsPillFill : Color.clear, centre - 57, 79, 115, 133, () =>
                {
                    PlayerPrefs.SetInt(DefaultDifficultyKey, tier); PlayerPrefs.Save(); ShowVideoSettings();
                });
                ReviewPlate(pick.GetComponent<RectTransform>(), pick.image.color, 26);
                HomeArt(pick.transform, art[i], -12, -20, 140, 140);
                ReviewText(pick.transform, Loc.T(words[i]), 0, 98, 115, 32, 20, SettingsText).alignment = TextAnchor.MiddleCenter;
            }

            var remind = SettingsCard(body, 345, 253, Loc.T("Reminder"), "calendar");
            var rows = SettingsBox(remind, "ReminderRows", 20, 75, 626, 163, SettingsInner, 20, 5);
            ReviewText(rows, Loc.T("Daily reminder"), 26, 10, 400, 38, 26, SettingsText);
            ReviewText(rows, "\"" + Loc.T("Your grape misses you!") + "\"", 26, 46, 460, 28, 19, SettingsMutedText, false);
            bool reminding = PlayerPrefs.GetInt(ReminderOnKey, 0) != 0;
            int hour = PlayerPrefs.GetInt(ReminderHourKey, 18);
            SettingsSwitch(rows, "Settings.Reminder", 508, 6, reminding, () => { SetDailyReminder(!reminding, hour); ShowVideoSettings(); });
            SettingsBox(rows, "Line", 26, 84, 576, 2, SettingsLine, 1, 0);
            ReviewText(rows, Loc.T("Remind me at"), 26, 100, 280, 46, 23, SettingsText);
            int[] hours = { 9, 18, 21 };
            for (int i = 0; i < hours.Length; i++)
            {
                int at = hours[i];
                bool selected = at == hour;
                var time = ReviewButton(rows, "Settings.Reminder." + at, at.ToString("00") + ":00", selected ? SettingsAccent : SettingsPillFill,
                    () => { SetDailyReminder(reminding, at); ShowVideoSettings(); }, 313 + i * 100, 101, 88, 46);
                ReviewPlate(time.GetComponent<RectTransform>(), time.image.color, 20);
                var label = time.GetComponentInChildren<Text>(); label.fontSize = 20; label.color = selected ? Color.white : SettingsText;
            }

            var about = SettingsCard(body, 612, 257, Loc.T("About"), "shield");
            var list = SettingsBox(about, "AboutRows", 20, 75, 626, 172, SettingsInner, 20, 5);
            // The two links are not supplied yet: shown, but switched off.
            SettingsAboutRow(list, "Settings.Privacy", 0, "Privacy policy", PrivacyPolicyUrl);
            SettingsRowDivider(list, 57);
            SettingsAboutRow(list, "Settings.Terms", 57, "Terms of use", TermsOfUseUrl);
            SettingsRowDivider(list, 114);
            GrapeArtImage(list, "gear", SettingsAccent, 26, 129, 30, 30);
            ReviewText(list, Loc.T("App version"), 76, 115, 300, 57, 23, SettingsText);
            var version = ReviewText(list, Application.version, 420, 115, 180, 57, 21, SettingsMutedText);
            version.alignment = TextAnchor.MiddleRight;

            var reset = HomeShape(body, "Settings.Reset", GrapeBevel, Grape.C(0xE0356C), 47, 899, 626, 87, () => ShowResetCheck(page));
            GrapeDrop(reset, 8);
            GrapeArtImage(reset.transform, "reset", Color.white, 153, 28, 32, 32);
            ReviewText(reset.transform, Loc.T("RESET PROGRESS"), 24, 0, 626, 87, 30, Color.white).alignment = TextAnchor.MiddleCenter;
            return 1030;
        }

        // Fill these in when the pages exist.
        private const string PrivacyPolicyUrl = "", TermsOfUseUrl = "";

        private void SettingsAboutRow(Transform list, string name, float y, string title, string url)
        {
            var row = ReviewButton(list, name, "", Color.clear, () => Application.OpenURL(url), 8, y, 610, 57);
            row.interactable = url.Length > 0;
            ReviewText(row.transform, Loc.T(title), 68, 0, 400, 57, 23, url.Length > 0 ? SettingsText : SettingsMutedText);
            GrapeArtImage(row.transform, name == "Settings.Privacy" ? "shield" : "doc", url.Length > 0 ? SettingsAccent : SettingsMutedText, 18, 14, 30, 30);
            GrapeArtImage(row.transform, "chevron", url.Length > 0 ? SettingsText : SettingsMutedText, 566, 15, 26, 26);
        }

        // ---- Reset -------------------------------------------------------------

        private void ShowResetCheck(RectTransform page)
        {
            float h = ReviewHeight;
            var blocker = ReviewButton(page, "Reset.Blocker", "", Grape.C(0x150E22, 192), () => { }, 0, 0, 720, h);
            blocker.transition = Selectable.Transition.None;
            Action previous = _back;
            Action close = () => { blocker.gameObject.SetActive(false); Destroy(blocker.gameObject); _back = previous; };
            _back = close;
            float top = (h - 700) / 2;
            var card = HomePlate(blocker.transform, 60, top, 600, 700, ReferenceDarkMode ? Grape.NightSurface : Color.white, 0, 48);
            card.GetComponent<Image>().raycastTarget = true;
            HomeArt(card, "DifficultyHard", 120, -130, 360, 360);
            ReviewText(card, Loc.T("Start over?"), 0, 214, 600, 70, 52, ReviewInk).alignment = TextAnchor.MiddleCenter;
            var message = ReviewText(card, Loc.T("Levels, scores, statistics and badges\nwill be erased. Favourites and\nsettings stay.\nThis cannot be undone."),
                20, 294, 560, 180, 26, HomeMuted, false);
            message.alignment = TextAnchor.MiddleCenter;
            var keep = HomeShape(card, "Reset.Keep", GrapeBevel, Grape.C(0x3FB46A), 50, 502, 500, 90, close);
            GrapeDrop(keep, 9);
            ReviewText(keep.transform, Loc.T("KEEP MY PROGRESS"), 0, 0, 500, 90, 32, Color.white).alignment = TextAnchor.MiddleCenter;
            var erase = ReviewButton(card, "Reset.Erase", "", Color.clear, () => { close(); ResetProgress(); ShowVideoSettings(); }, 120, 616, 360, 60);
            ReviewText(erase.transform, Loc.T("Erase everything"), 0, 0, 360, 60, 28, Grape.C(0xC93B68)).alignment = TextAnchor.MiddleCenter;
        }

        // Everything saved is erased except the preferences listed here.
        private void ResetProgress()
        {
            string[] keep = {
                "settings.language", "settings.haptics", "settings.sound", "settings.volume", "settings.reducedmotion",
                "settings.reference.darkmode", "settings.reference.fps", "settings.reference.resolution",
                "review.coloursymbols", "freecell.automove.v2", "ads.launches",
                "snakes.ref.finger", "snakes.ref.lefthanded", "snakes.ref.fixedstick",
                "pref.checkers.forcedCapture", "pref.pointers.sparkleTrail", "pref.sudoku.helpWithNotes", "pref.shikaku.drawOver",
                "pref.pool.guideline", "pref.pool.splitControls", "pref.pool.cueLeft", "pref.spades.pointsToWin",
                "pref.yatzy.previews", "pref.yatzy.multiple", "pref.yatzy.solo",
                "pref.ludo.fourToWin", "pref.ludo.autoRoll", "pref.ludo.offerRerolls", "pref.ludo.bots",
                HomeListKey, HomeSortKey, DefaultDifficultyKey, ReminderOnKey, ReminderHourKey,
                ProfileNameKey, ProfileGrapeKey };
            var games = PlayableGames();
            // Automated tests use their own key prefix and must never wipe real saves.
            if (SaveStore.UsesIsolatedTestStorage) return;
            var kept = new System.Collections.Generic.List<Action>();
            var names = new System.Collections.Generic.List<string>(keep);
            foreach (var game in games) names.Add("fav." + game.Id);
            foreach (var name in names)
            {
                string key = name;
                if (!PlayerPrefs.HasKey(key)) continue;
                if (key == "settings.volume" || key == "settings.reference.resolution")
                {
                    float f = PlayerPrefs.GetFloat(key); kept.Add(() => PlayerPrefs.SetFloat(key, f));
                }
                else if (key == "settings.language" || key == ProfileNameKey)
                {
                    string text = PlayerPrefs.GetString(key); kept.Add(() => PlayerPrefs.SetString(key, text));
                }
                else
                {
                    int number = PlayerPrefs.GetInt(key); kept.Add(() => PlayerPrefs.SetInt(key, number));
                }
            }
            PlayerPrefs.DeleteAll();
            foreach (var restore in kept) restore();
            PlayerPrefs.Save();
            // Drop boards and clocks held in memory so they are not saved back.
            foreach (var game in games) OnReferenceDifficultyChanged(game.Id, 0);
            _clocks.Clear();
        }
    }
}
