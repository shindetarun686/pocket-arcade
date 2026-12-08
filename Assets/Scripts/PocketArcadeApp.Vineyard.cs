using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // "My Vineyard" (statistics and badges) and the details on game cards.
    // Reads saved progress; changes no game rules.
    public sealed partial class PocketArcadeApp
    {
        private const string HomeDaysKey = "home.days", HomeBestStreakKey = "home.bestStreak";
        private int _vineyardTab;

        // ---- Records -----------------------------------------------------------

        private static List<string> HomeDays()
        {
            return PlayerPrefs.GetString(HomeDaysKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private static string HomeDay(DateTime day) { return day.ToString("yyyyMMdd", CultureInfo.InvariantCulture); }

        private static int HomeStreak()
        {
            var days = HomeDays();
            var day = DateTime.Today;
            // The streak is still alive if yesterday was played.
            if (!days.Contains(HomeDay(day))) day = day.AddDays(-1);
            int streak = 0;
            while (days.Contains(HomeDay(day))) { streak++; day = day.AddDays(-1); }
            return streak;
        }

        private static void HomeRememberDay(string id)
        {
            var days = HomeDays();
            string today = HomeDay(DateTime.Today);
            if (!days.Contains(today))
            {
                days.Add(today);
                if (days.Count > 40) days.RemoveRange(0, days.Count - 40);
                PlayerPrefs.SetString(HomeDaysKey, string.Join(",", days.ToArray()));
            }
            PlayerPrefs.SetInt(HomeBestStreakKey, Mathf.Max(PlayerPrefs.GetInt(HomeBestStreakKey, 0), HomeStreak()));
            int tier = ReferenceDifficultyFor(id);
            if (tier >= 2) PlayerPrefs.SetInt("home.playedHard", 1);
            if (tier >= 4) PlayerPrefs.SetInt("home.playedUltra", 1);
        }

        private static int HomePlays(string id) { return PlayerPrefs.GetInt("home.plays." + id, 0); }

        private static int HomeLevel(string id)
        {
            return Level(id == "99_WATERSORT" || id == "118_RINGSORT" ? SortTrack(id, ReferenceDifficultyFor(id)) : id);
        }

        private static bool HomeHasLevels(string id) { var info = SetupInfoFor(id); return info != null && info.LevelLine; }

        // Best score or time saved for the selected difficulty, or null.
        private static string HomeRecord(string id)
        {
            int tier = ReferenceDifficultyFor(id);
            int score = Mathf.Max(Best(id + ".score"), Best(id + ".score." + tier));
            if (score > 0) return "Best " + score.ToString("N0", CultureInfo.InvariantCulture);
            int time = Best(id + ".time." + tier);
            if (time < 0) time = Best(id + ".time");
            if (time > 0) return "Best " + (time / 60).ToString("00") + ":" + (time % 60).ToString("00");
            int rounds = Best(id + ".rounds");
            if (rounds > 0) return "Best " + rounds;
            int wins = SaveStore.GetInt("won." + id, 0);
            return wins > 0 ? wins + (wins == 1 ? " win" : " wins") : null;
        }

        // The line under a card's name; null means the game is untouched.
        private static string HomeCardLine(string id)
        {
            if (HomeHasLevels(id) && HomeLevel(id) > 1) return Loc.Numbered("Level", HomeLevel(id));
            var record = HomeRecord(id);
            if (record != null) return record;
            int plays = HomePlays(id);
            if (plays == 0) return null;
            return HomeHasLevels(id) ? Loc.Numbered("Level", HomeLevel(id)) : plays + (plays == 1 ? " play" : " plays");
        }

        // ---- Screen ------------------------------------------------------------

        private void BuildVineyard(RectTransform page, float h)
        {
            HomeGradient(page, Grape.C(0x4A2380), Grape.C(0x2E1A4F), 0, 0, 720, 190);
            var back = HomeShape(page, "Home.Back", Grape.Octagon, Color.white, 32, 90, 76, 76, () => HomeGo(HomeTabHome));
            Glyph(back.transform, "chevron0", Grape.DayPrimary, 18, 18, 40, 40);
            GrapeDrop(back, 6);
            ReviewText(page, Loc.T("My Vineyard"), 132, 90, 540, 76, 44, Color.white);

            var viewport = Panel(page, Color.clear); viewport.name = "Vineyard.Viewport";
            Place(viewport, 0, 190, 720, h - 190);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Vineyard.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false); scroll.content = body;

            HomeTabs(body, 28, _vineyardTab, "Statistics", "Badges", "Vineyard.Tab.", tab => { _vineyardTab = tab; ShowLauncher(); });
            float end = _vineyardTab == 0 ? BuildStatistics(body) : BuildBadges(body);
            Place(body, 0, 0, 720, Mathf.Max(end, h - 190));
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
        }

        private float BuildStatistics(RectTransform body)
        {
            var all = PlayableGames();
            var hero = HomePlate(body, 32, 140, 656, 260, Grape.C(0x8A4FD6), 12);
            ReviewText(hero, Loc.T("PLAY STREAK"), 36, 28, 300, 40, 25, Grape.C(0xFFD25A));
            var count = ReviewText(hero, HomeStreak().ToString(), 36, 72, 200, 130, 112, Color.white);
            count.horizontalOverflow = HorizontalWrapMode.Overflow;
            ReviewText(hero, Loc.T("days in a row"), 44 + count.text.Length * 66, 138, 260, 40, 28, Grape.C(0xEADFFF), false);
            HomeArt(hero, "DifficultyMedium", 398, -18, 280, 280);
            var days = HomeDays();
            var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            for (int i = 0; i < 7; i++)
            {
                bool played = days.Contains(HomeDay(monday.AddDays(i)));
                var dot = Panel(hero, played ? Grape.C(0xFFC23D) : new Color(1, 1, 1, .2f)); Place(dot, 32 + i * 54, 196, 44, 44);
                dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
                ReviewText(dot, "MTWTFSS".Substring(i, 1), 0, 0, 44, 44, 20, played ? Grape.C(0x3A1E00) : Color.white).alignment = TextAnchor.MiddleCenter;
            }

            int[] numbers = {
                all.Sum(g => HomePlays(g.Id)), all.Count(g => HomePlays(g.Id) > 0),
                all.Where(g => HomeHasLevels(g.Id)).Sum(g => HomeLevel(g.Id) - 1), all.Count(g => IsFavourite(g.Id)) };
            string[] captions = { "games played", "of 60 tried", "levels cleared", "favourites" };
            int[] colours = { 0xF0467C, 0x2F9BE8, 0x2FB67C, 0xFF7A45 };
            for (int i = 0; i < 4; i++)
            {
                var tile = HomePlate(body, 32 + (i % 2) * 336, 436 + (i / 2) * 160, 320, 138, Grape.C(colours[i]), 9);
                ReviewText(tile, numbers[i].ToString(), 0, 14, 320, 76, 62, Color.white).alignment = TextAnchor.MiddleCenter;
                ReviewText(tile, Loc.T(captions[i]), 0, 90, 320, 34, 23, Color.white, false).alignment = TextAnchor.MiddleCenter;
            }

            float y = 770;
            ReviewText(body, Loc.T("Most played"), 36, y, 500, 44, 32, ReviewInk);
            y += 58;
            var most = all.Where(g => HomePlays(g.Id) > 0).OrderByDescending(g => HomePlays(g.Id)).Take(3).ToArray();
            if (most.Length == 0)
            {
                ReviewText(body, Loc.T("Play a game to start your vineyard."), 36, y, 650, 50, 26, HomeMuted, false);
                y += 70;
            }
            foreach (var game in most)
            {
                var row = SettingsBox(body, "Vineyard.Most", 32, y, 656, 104, HomeCard, 30, 4);
                HomeThumb(row, game.Id, 14, 10, 76, 84, 20);
                ReviewText(row, Loc.T(game.Title), 108, 14, 440, 40, 29, ReviewInk);
                Color rail = Grape.C(ReferenceDarkMode ? 0x463663 : 0xE4DBF6);
                HomePlate(row, 108, 66, 420, 18, rail, 0, 9);
                HomePlate(row, 108, 66, 420f * HomePlays(game.Id) / HomePlays(most[0].Id), 18, Grape.C(0x8A4FD6), 0, 9);
                var plays = ReviewText(row, HomePlays(game.Id) + " " + Loc.T("plays"), 536, 60, 104, 30, 21, HomeMuted, false);
                plays.alignment = TextAnchor.MiddleRight;
                y += 118;
            }

            var scored = all.Where(g => HomeRecord(g.Id) != null && HomeRecord(g.Id).StartsWith("Best ", StringComparison.Ordinal))
                .OrderByDescending(g => HomePlays(g.Id)).Take(3).ToArray();
            if (scored.Length > 0)
            {
                y += 14;
                ReviewText(body, Loc.T("Best scores"), 36, y, 500, 44, 32, ReviewInk);
                y += 58;
                for (int i = 0; i < scored.Length; i++)
                {
                    var tile = SettingsBox(body, "Vineyard.Best", 32 + i * 224, y, 208, 120, HomeCard, 30, 4);
                    HomeThumb(tile, scored[i].Id, 12, 12, 76, 96, 18);
                    var value = ReviewText(tile, HomeRecord(scored[i].Id).Substring(5), 94, 36, 108, 48, 30, ReviewInk);
                    value.alignment = TextAnchor.MiddleCenter;
                    value.resizeTextForBestFit = true; value.resizeTextMinSize = 16; value.resizeTextMaxSize = 30;
                }
                y += 120;
            }
            return y + 50;
        }

        private float BuildBadges(RectTransform body)
        {
            var all = PlayableGames();
            int plays = all.Sum(g => HomePlays(g.Id)), tried = all.Count(g => HomePlays(g.Id) > 0);
            int levels = all.Where(g => HomeHasLevels(g.Id)).Sum(g => HomeLevel(g.Id) - 1);
            int streak = PlayerPrefs.GetInt(HomeBestStreakKey, 0);
            var got = new bool[12];
            got[0] = plays >= 1;
            got[1] = tried >= 10;
            got[2] = HomeCategoryGames.All(ids => ids.Any(id => HomePlays(id) > 0));
            got[3] = streak >= 3;
            got[4] = streak >= 7;
            got[5] = levels >= 25;
            got[6] = levels >= 100;
            got[7] = all.Count(g => IsFavourite(g.Id)) >= 5;
            got[8] = PlayerPrefs.GetInt("home.playedHard", 0) != 0;
            got[9] = PlayerPrefs.GetInt("home.playedUltra", 0) != 0;
            got[10] = plays >= 100;
            got[11] = got.Take(11).All(b => b);
            string[] names = { "First sip", "Explorer", "Globetrotter", "On a roll", "Faithful", "Climber", "Summit", "Collector", "Brave", "Fearless", "Marathon", "Grape King" };
            string[] how = { "Play 1 game", "Try 10 games", "Try all 7 categories", "3 day streak", "7 day streak", "Clear 25 levels",
                "Clear 100 levels", "5 favourites", "Play on Hard", "Play on Ultra Hard", "Play 100 games", "Earn all others" };

            ReviewText(body, got.Count(b => b) + " " + Loc.T("of 12 grapes ripened"), 0, 136, 720, 48, 34, ReviewInk).alignment = TextAnchor.MiddleCenter;
            HomeArt(body, "Vine", 20, 188, 680, 60);
            for (int i = 0; i < names.Length; i++)
            {
                float x = 140 + (i % 3) * 220, y = 304 + (i / 3) * 268;
                HomeArt(body, got[i] ? "Badge_" + i : i == 11 ? "Badge_SleepKing" : "Badge_Sleep", x - 90, y - 130, 180, 220);
                ReviewText(body, Loc.T(names[i]), x - 108, y + 92, 216, 40, 27, ReviewInk).alignment = TextAnchor.MiddleCenter;
                ReviewText(body, Loc.T(how[i]), x - 108, y + 130, 216, 32, 20, HomeMuted, false).alignment = TextAnchor.MiddleCenter;
            }
            return 304 + 3 * 268 + 200;
        }

        // ---- Shared pieces -----------------------------------------------------

        // Cut-corner plate with an optional drop; radius > 0 gives a rounded plate instead.
        private RectTransform HomePlate(Transform parent, float x, float y, float w, float h, Color fill, float depth, float radius = 0)
        {
            var rect = Panel(parent, fill); Place(rect, x, y, w, h);
            var image = rect.GetComponent<Image>(); image.raycastTarget = false;
            if (radius > 0) ReviewPlate(rect, fill, radius);
            else { image.sprite = GrapeBevel; image.type = Image.Type.Sliced; }
            if (depth > 0) GrapeDrop(image, depth);
            return rect;
        }

        private Image HomeArt(Transform parent, string asset, float x, float y, float w, float h)
        {
            var image = new GameObject("Art." + asset, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = Art.ReferenceIcon(asset); image.raycastTarget = false;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        private void HomeTabs(Transform parent, float y, int active, string first, string second, string name, Action<int> choose)
        {
            var bar = HomePlate(parent, 32, y, 656, 84, HomeCard, 0, 42);
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                Color fill = i == active ? Grape.DayPrimary : Color.clear;
                var tab = ReviewButton(bar, name + i, "", fill, () => choose(index), 8 + i * 322, 8, 318, 68);
                ReviewPlate(tab.GetComponent<RectTransform>(), fill, 34);
                ReviewText(tab.transform, Loc.T(i == 0 ? first : second), 0, 0, 318, 68, 30, i == active ? Color.white : HomeMuted).alignment = TextAnchor.MiddleCenter;
            }
        }
    }
}
