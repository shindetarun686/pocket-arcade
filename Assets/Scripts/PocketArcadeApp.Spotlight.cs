using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // "Spotlight" home: today's pick, category filters, continue playing,
    // recently played, grid/list and sorting, with Categories, Favourites and
    // Search screens. Presentation and menu navigation only.
    public sealed partial class PocketArcadeApp
    {
        private const int HomeTabHome = 0, HomeTabCategories = 1, HomeTabFavourites = 2, HomeTabSearch = 3, HomeTabVineyard = 4, HomeTabProfile = 5;
        private const string HomeRecentKey = "home.recent", HomeListKey = "home.list", HomeSortKey = "home.sort";

        private int _homeTab, _homeCategory = -1, _homeFilter = -1;
        private string _homeQuery = "";
        private float _homeStripX;

        private static readonly string[] HomeCategoryNames = { "Puzzle", "Logic", "Numbers", "Word", "Cards", "Board", "Arcade" };
        private static readonly int[] HomeCategoryColors = { 0xC2506F, 0x4F86B8, 0xD2804F, 0x4F9A7A, 0xB0475A, 0x8A6A4A, 0xC9A24A };
        private static readonly string[][] HomeCategoryGames = {
            new[] { "60_SLIDINGPUZZLE", "99_WATERSORT", "118_RINGSORT", "141_ARROWS", "125_AMAZE", "92_FLOW", "108_FILL", "108_FILL2", "110_UNBLOCKME", "62_BLOCKPUZZLE", "116_BLOCKBLAST", "64_TAPMATCH" },
            new[] { "154_QUEENS", "158_SHIKAKU", "80_MINESWEEPER", "49_MEMORY", "78_SIMON", "145_GUESS_THE_PERSON" },
            new[] { "111_NUMBERSUMS", "152_MATCHINGNUMBERS", "59_SUDOKU", "73_2048", "115_NUMBERDROP", "83_2248" },
            new[] { "74_WORDLE", "76_HANGMAN", "75_WORDFINDER" },
            new[] { "58_SOLITAIRE", "93_FREECELL", "109_SPIDERSOLITAIRE", "109_SPIDERETTE", "102_CARDPARTY", "98_HEARTS", "134_SPADES" },
            new[] { "4_TRIS", "44_CONNECT4", "117_REVERSI", "57_DOTSBOXES", "67_MANCALA", "107_DOMINO", "87_BACKGAMMON", "70_LUDO", "71_YAZY", "66_CHESS2", "81_CHESSPUZZLE", "23_DAMA", "84_BATTLESHIP" },
            new[] { "79_SNAKE2", "132_SLOPE", "139_TOWER", "1_PINGPONG", "105_DARTS", "3_POOL", "82_SOCCERSTARS", "112_ARCHERY2", "95_WATERMELON", "72_FLAPPYDUNK", "121_SANDFALL", "128_ANIMALTOWER", "136_SNAKES" } };
        private static readonly string[] HomeSortNames = { "Classic", "A-Z", "Most played" };

        private static Color HomeCard { get { return PaperSurface; } }
        private static Color HomeMuted { get { return PaperText2; } }
        private static Color HomeAccent { get { return PaperAccent; } }

        // ---- Play history ------------------------------------------------------

        private static List<string> HomeRecent()
        {
            return PlayerPrefs.GetString(HomeRecentKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private static void HomeRememberPlay(string id)
        {
            var recent = HomeRecent();
            recent.Remove(id); recent.Insert(0, id);
            PlayerPrefs.SetString(HomeRecentKey, string.Join(",", recent.Take(6).ToArray()));
            PlayerPrefs.SetInt("home.plays." + id, PlayerPrefs.GetInt("home.plays." + id, 0) + 1);
            HomeRememberDay(id);
            PlayerPrefs.Save();
        }

        private PlayableGame[] HomeSorted(IEnumerable<PlayableGame> games)
        {
            int sort = PlayerPrefs.GetInt(HomeSortKey, 0);
            if (sort == 1) return games.OrderBy(g => Loc.T(g.Title), StringComparer.CurrentCultureIgnoreCase).ToArray();
            var classic = games.OrderBy(g => IsFavourite(g.Id) ? 0 : 1).ThenBy(g => Array.IndexOf(LauncherOriginalOrder, g.Id));
            if (sort == 2) return classic.OrderByDescending(g => PlayerPrefs.GetInt("home.plays." + g.Id, 0)).ToArray();
            return classic.ToArray();
        }

        private void HomeGo(int tab, int category = -1)
        {
            _homeTab = tab; _homeCategory = category;
            if (tab != HomeTabSearch) _homeQuery = "";
            _launcherPosition = 1; _launcherReturnId = null;
            ShowLauncher();
        }

        private void HomeOpen(PlayableGame game, ScrollRect scroll)
        {
            if (scroll != null) _launcherPosition = scroll.verticalNormalizedPosition;
            _launcherReturnId = game.Id;
            _setupRevealFromWhite = true;
            AnalyticsSelectGame(game.Id);
            if (VideoReviewEnabled && game.Id == "99_WATERSORT") OpenGameWithAnalytics(game); else ShowLobby(game);
        }

        // ---- Screen ------------------------------------------------------------

        private void BuildVideoLauncher()
        {
            EnsureReferenceSettingsPreferences();
            float h = ReviewHeight;
            var page = ReviewPage(ReviewCream, "VideoReview.Launcher");
            int tab = _homeTab, category = _homeCategory;
            bool inCategory = tab == HomeTabCategories && category != -1;
            _back = null;
            if (inCategory) _back = () => HomeGo(HomeTabCategories);
            else if (tab != HomeTabHome) _back = () => HomeGo(HomeTabHome);
            if (tab == HomeTabVineyard) { BuildVineyard(page, h); return; }
            if (tab == HomeTabProfile) { BuildProfile(page, h); return; }

            const float headerH = 190, navH = 128;
            var viewport = Panel(page, new Color(1, 1, 1, 0)); viewport.name = "Launcher.Viewport";
            Place(viewport, 0, headerH, 720, h - headerH - navH);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic; scroll.elasticity = .05f;
            scroll.decelerationRate = .125f; scroll.scrollSensitivity = 65;

            var content = new GameObject("Game shelf", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(viewport, false); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero; scroll.content = content;

            // Everything above the game cards; it follows the list as it scrolls.
            var top = new GameObject("Home.Top", typeof(RectTransform)).GetComponent<RectTransform>();
            top.SetParent(viewport, false); Place(top, 0, 0, 720, 0);

            bool categoryList = tab == HomeTabCategories && !inCategory;
            bool list = PlayerPrefs.GetInt(HomeListKey, 0) != 0;
            var grid = content.GetComponent<GridLayoutGroup>(); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            var navigation = viewport.gameObject.AddComponent<LauncherNavigation>();
            navigation.Columns = list ? 1 : 2;
            navigation.BannerWidth = list ? 656 : 316;
            navigation.CellAspect = list ? 144f / 656f : 408f / 316f;
            grid.spacing = list ? new Vector2(0, 0) : new Vector2(24, 40);

            var all = PlayableGames();
            PlayableGame[] games;
            Text searchCount = null;
            float y = 0;
            if (categoryList)
            {
                games = new PlayableGame[0];
                y = HomeCategoryCards(top, all);
            }
            else
            {
                if (tab == HomeTabHome) y = HomeSpotlight(top, all, scroll);
                IEnumerable<PlayableGame> shown = all;
                string heading = "All games";
                if (inCategory && category >= 0) shown = all.Where(g => HomeCategoryGames[category].Contains(g.Id));
                else if (tab == HomeTabHome && _homeFilter >= 0)
                {
                    shown = all.Where(g => HomeCategoryGames[_homeFilter].Contains(g.Id));
                    heading = HomeCategoryNames[_homeFilter];
                }
                else if (tab == HomeTabFavourites) { shown = all.Where(g => IsFavourite(g.Id)); heading = "Favourites"; }
                games = HomeSorted(shown);
                if (tab == HomeTabSearch)
                {
                    searchCount = ReviewText(top, games.Length + " " + Loc.T(games.Length == 1 ? "result" : "results"), 32, 16, 500, 32, 24, PaperText3, false);
                    searchCount.raycastTarget = false;
                    y = 72;
                }
                else if (tab == HomeTabFavourites && games.Length == 0)
                {
                    // Centred star tile with a short explanation.
                    var edge = Panel(top, PaperHair); edge.name = "Paper.Edge"; Place(edge, 286, 174, 148, 148); ReviewPlate(edge, PaperHair, 41);
                    edge.GetComponent<Image>().raycastTarget = false;
                    var tile = Panel(top, PaperSurface); tile.name = "Paper.Card"; Place(tile, 288, 176, 144, 144); ReviewPlate(tile, PaperSurface, 40);
                    tile.GetComponent<Image>().raycastTarget = false;
                    PaperIcon(tile, "PaperStar", 40, 40, 64, PaperAccent);
                    var emptyTitle = ReviewText(top, Loc.T("No favourites yet"), 40, 360, 640, 56, 40, PaperText);
                    emptyTitle.alignment = TextAnchor.MiddleCenter; emptyTitle.raycastTarget = false;
                    var emptyNote = ReviewText(top, Loc.T("Tap the star on a game to keep it here"), 40, 432, 640, 48, 28, PaperText2, false);
                    emptyNote.alignment = TextAnchor.MiddleCenter; emptyNote.raycastTarget = false;
                    y = 560;
                }
                else
                {
                    float rowY = tab == HomeTabHome ? y + 40 : y;
                    if (inCategory || tab == HomeTabFavourites) HomeToolbar(top, rowY, games.Length + " " + Loc.T("games"), list);
                    else HomeToolbar(top, rowY, Loc.T(heading), list, games.Length.ToString());
                    y = rowY + 96;
                }
            }
            top.sizeDelta = new Vector2(720, y);
            grid.padding = new RectOffset(32, 32, Mathf.RoundToInt(y), 40);
            top.gameObject.AddComponent<HomeFollowScroll>().Content = content;
            navigation.Initialize(scroll, grid);
            for (int i = 0; i < games.Length; i++) HomeGameCell(content, games[i], i, list, scroll, navigation);
            navigation.Refresh();
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = _launcherPosition;
            scroll.onValueChanged.AddListener(v => _launcherPosition = scroll.verticalNormalizedPosition);

            if (tab == HomeTabSearch) HomeSearchHeader(page, content, all, list, scroll, navigation, headerH, searchCount);
            else
            {
                string title = tab == HomeTabFavourites ? "Favourites"
                    : inCategory ? (category >= 0 ? HomeCategoryNames[category] : "All games") : "Categories";
                HomeHeader(page, Loc.T(title), inCategory, navigation, headerH);
            }
            HomeNav(page, tab, h, navH);
            Debug.Log("VideoReview screen=launcher tab=" + tab + " games=" + games.Length);
            if (_launcherRevealFromWhite) { _launcherRevealFromWhite = false; ReferenceWhiteReveal(.12f); }
        }

        // ---- Header, toolbar, bottom bar ---------------------------------------

        private void HomeHeader(RectTransform page, string title, bool back, LauncherNavigation navigation, float height)
        {
            var header = Panel(page, PaperPage);
            header.name = "Reference.Header"; Place(header, 0, 0, 720, height); header.GetComponent<Image>().raycastTarget = true;
            var toTop = header.gameObject.AddComponent<Button>(); toTop.transition = Selectable.Transition.None;
            toTop.onClick.AddListener(navigation.ScrollToTop);
            bool home = _homeTab == HomeTabHome;
            if (home)
            {
                // Round grape with a small pencil badge, the wordmark, trophy and search.
                var open = HomeShape(header, "Home.Profile", null, Color.clear, 32, 88, 80, 80, () => HomeGo(HomeTabProfile));
                ProfileDisc(open.transform, -2, -2, 84, PaperHair);
                ProfileDisc(open.transform, 0, 0, 80, PaperSurface);
                HomeArt(open.transform, "Avatar_" + ProfileGrape, 2, 2, 76, 76);
                ProfileDisc(open.transform, 48, 48, 40, PaperPage);
                ProfileDisc(open.transform, 52, 52, 32, PaperText);
                PaperIcon(open.transform, "PaperPencil", 59, 59, 18, PaperPage);
                // Greeting with the saved profile name ("Hi, Player!" until one is set).
                var mark = ReviewText(header, Loc.T("Hi") + ", " + ProfileName + "!", 136, 100, 380, 56, 36, PaperText);
                mark.name = "Home.Greeting"; mark.supportRichText = false; mark.raycastTarget = false; mark.resizeTextForBestFit = true; mark.resizeTextMinSize = 22; mark.resizeTextMaxSize = 36;
                var trophy = HomeShape(header, "Home.Trophy", null, Color.clear, 524, 88, 80, 80, () => HomeGo(HomeTabVineyard));
                PaperIcon(trophy.transform, "PaperTrophy", 18, 18, 44, PaperText2);
                var homeSearch = HomeShape(header, "Home.Search", null, Color.clear, 608, 88, 80, 80, () => HomeGo(HomeTabSearch));
                PaperIcon(homeSearch.transform, "PaperSearch", 18, 18, 44, PaperText2);
                return;
            }
            float x = 40;
            if (back)
            {
                var arrow = HomeShape(header, "Home.Back", null, Color.clear, 16, 88, 80, 80, () => HomeGo(HomeTabCategories));
                PaperIcon(arrow.transform, "PaperBack", 18, 18, 44, PaperText2);
                x = 112;
            }
            var heading = ReviewText(header, title, x, 88, 500 - x, 80, 40, PaperText); heading.raycastTarget = false;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 24; heading.resizeTextMaxSize = 40;
            if (_homeTab != HomeTabFavourites)
            {
                var search = HomeShape(header, "Home.Search", null, Color.clear, 616, 88, 80, 80, () => HomeGo(HomeTabSearch));
                PaperIcon(search.transform, "PaperSearch", 18, 18, 44, PaperText2);
            }
        }

        private void HomeSearchHeader(RectTransform page, RectTransform content, PlayableGame[] all, bool list,
            ScrollRect scroll, LauncherNavigation navigation, float height, Text resultCount = null)
        {
            var header = Panel(page, PaperPage);
            header.name = "Reference.Header"; Place(header, 0, 0, 720, height);
            var arrow = HomeShape(header, "Home.Back", null, Color.clear, 16, 88, 80, 80, () => HomeGo(HomeTabHome));
            PaperIcon(arrow.transform, "PaperBack", 18, 18, 44, PaperText2);
            var edge = Panel(header, PaperHair2); edge.name = "Home.SearchEdge"; Place(edge, 104, 88, 592, 80); ReviewPlate(edge, PaperHair2, 20);
            edge.GetComponent<Image>().raycastTarget = false;
            var box = Panel(header, PaperSurface); box.name = "Home.SearchBox"; Place(box, 106, 90, 588, 76);
            ReviewPlate(box, PaperSurface, 18);
            var hint = ReviewText(box, Loc.T("Search 60 games").Replace("60", all.Length.ToString()), 24, 8, 540, 60, 30, PaperText3, false);
            var typed = ReviewText(box, "", 24, 8, 540, 60, 30, PaperText, false);
            typed.supportRichText = false;
            var input = box.gameObject.AddComponent<InputField>();
            input.textComponent = typed; input.placeholder = hint; input.targetGraphic = box.GetComponent<Image>();
            input.characterLimit = 30;
            input.customCaretColor = true; input.caretColor = PaperAccent;

            Action<string> apply = query =>
            {
                _homeQuery = query;
                string q = query.Trim();
                for (int i = content.childCount - 1; i >= 0; i--)
                {
                    var old = content.GetChild(i); old.SetParent(null, false); Destroy(old.gameObject);
                }
                var found = HomeSorted(all.Where(g => q.Length == 0 || Loc.T(g.Title).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || g.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0));
                for (int i = 0; i < found.Length; i++) HomeGameCell(content, found[i], i, list, scroll, navigation);
                if (resultCount != null) resultCount.text = found.Length + " " + Loc.T(found.Length == 1 ? "result" : "results");
                navigation.Refresh();
            };
            input.text = _homeQuery;
            if (_homeQuery.Length > 0) apply(_homeQuery);
            input.onValueChanged.AddListener(value => apply(value));
        }

        // Left: the section heading (with a muted count) or just a muted "N games". Right: sort text and the grid/list toggle.
        private void HomeToolbar(RectTransform top, float y, string heading, bool list, string count = null)
        {
            if (count != null)
            {
                var title = ReviewText(top, heading, 32, y + 12, 330, 48, 32, PaperText);
                title.raycastTarget = false; title.horizontalOverflow = HorizontalWrapMode.Overflow;
                float after = 32 + Mathf.Min(330f, Mathf.Ceil(title.preferredWidth)) + 16;
                var number = ReviewText(top, count, after, y + 14, 100, 44, 26, PaperText3, false);
                number.raycastTarget = false;
            }
            else
            {
                var note = ReviewText(top, heading, 32, y + 14, 300, 44, 26, PaperText3, false);
                note.raycastTarget = false;
            }
            for (int i = 0; i < 2; i++)
            {
                bool asList = i == 1, active = asList == list;
                var button = HomeShape(top, asList ? "Home.List" : "Home.Grid", null, Color.clear, 552 + i * 72, y + 4, 64, 64, () =>
                {
                    PlayerPrefs.SetInt(HomeListKey, asList ? 1 : 0); PlayerPrefs.Save(); _launcherPosition = 1; ShowLauncher();
                });
                if (active) ReviewPlate(button.GetComponent<RectTransform>(), PaperHair, 16);
                PaperIcon(button.transform, asList ? "PaperList" : "PaperGrid", 14, 14, 36, active ? PaperText : PaperText2);
            }
            int sort = Mathf.Clamp(PlayerPrefs.GetInt(HomeSortKey, 0), 0, HomeSortNames.Length - 1);
            var sorter = HomeShape(top, "Home.Sort", null, Color.clear, 328, y + 4, 200, 64, () =>
            {
                PlayerPrefs.SetInt(HomeSortKey, (sort + 1) % HomeSortNames.Length); PlayerPrefs.Save(); _launcherPosition = 1; ShowLauncher();
            });
            var label = PaperHomeLabel(sorter.transform, Loc.T(HomeSortNames[sort]), 0, 8, 162, 48, 26, PaperText2, false, 16);
            label.alignment = TextAnchor.MiddleRight;
            PaperIcon(sorter.transform, "PaperDown", 168, 18, 28, PaperText2);
        }

        // activeIndex >= 0 forces that bar item to show as active (Settings has no tab of its own);
        // -1 keeps the usual rule from "tab".
        private void HomeNav(RectTransform page, int tab, float h, float navH, int activeIndex = -1)
        {
            var bar = Panel(page, PaperSurface); bar.name = "Home.Nav"; Place(bar, 0, h - navH, 720, navH);
            PaperLine(bar, 0, 0, 720, 2);
            string[] names = { "Home", "Categories", "Favourites", "Settings" }, icons = { "PaperHome", "PaperCats", "PaperStar", "PaperSettings" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                bool active = activeIndex >= 0 ? i == activeIndex : (i == tab || (tab == HomeTabSearch && i == 0));
                Color ink = active ? PaperAccent : PaperText3;
                var button = HomeShape(bar, i == 3 ? "Launcher.Settings" : "Home.Tab." + names[i], null, Color.clear, i * 180, 0, 180, navH, () =>
                {
                    if (index == 3) { _referenceSettingsReturn = null; ShowSettings(); return; }
                    if (index == HomeTabHome) _homeFilter = -1;
                    HomeGo(index);
                });
                PaperIcon(button.transform, icons[i], 68, 16, 44, ink);
                var text = ReviewText(button.transform, Loc.T(names[i]), 0, 68, 180, 36, 22, ink, false);
                text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            }
        }

        // ---- Home sections -----------------------------------------------------

        private float HomeSpotlight(RectTransform top, PlayableGame[] all, ScrollRect scroll)
        {
            // Today's pick: one game per calendar day.
            var today = DateTime.Now;
            var pick = all[(today.Year * 367 + today.DayOfYear) % all.Length];
            var card = PaperCard(top, 32, 16, 656, 368, 24);
            var inset = Panel(card, PaperHair); inset.name = "Paper.Inset"; Place(inset, 8, 8, 640, 352); ReviewPlate(inset, PaperHair, 16);
            inset.GetComponent<Image>().raycastTarget = false;
            var insetFill = Panel(card, PaperSurface); insetFill.name = "Paper.InsetFill"; Place(insetFill, 10, 10, 636, 348); ReviewPlate(insetFill, PaperSurface, 14);
            insetFill.GetComponent<Image>().raycastTarget = false;
            HomeShape(card, "Home.TodaysPick", null, Color.clear, 0, 0, 656, 368, () => HomeOpen(pick, scroll));
            PaperSeal(card, 40, 48, 16);
            ReviewText(card, Loc.T("Today's pick"), 72, 40, 300, 32, 24, PaperText3, false);
            var name = ReviewText(card, Loc.T(pick.Title), 40, 88, 320, 64, 56, PaperText);
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 28; name.resizeTextMaxSize = 56;
            string sentence = (Loc.Current == "en" ? RewordedDescription(pick.Id) : null) ?? Loc.T(pick.Summary);
            sentence = sentence.TrimEnd('.', '!');
            var about = ReviewText(card, sentence, 40, 160, 320, 84, 26, PaperText2, false);
            about.verticalOverflow = VerticalWrapMode.Truncate; about.lineSpacing = 1.3f;
            var play = PaperPrimaryButton(card, "Home.TodaysPick.Play", Loc.T("Play"), 40, 256, 192, 72, () => HomeOpen(pick, scroll), 28, 16);
            // The caption is the last child; the stock button text is still waiting to be destroyed.
            var playCaption = play.transform.GetChild(play.transform.childCount - 1).GetComponent<Text>();
            if (playCaption != null) { playCaption.alignment = TextAnchor.MiddleLeft; Place(playCaption.rectTransform, 92, 0, 92, 72); }
            PaperIcon(play.transform, "PaperPlay", 48, 24, 24, PaperOnAccent);
            PaperHomeShadow(card, 392, 72, 224, 224, 20);
            PaperHomeThumb(card, pick.Id, 392, 72, 224, 20);

            // Category tabs: plain text, burgundy underline on the active one, fading out at the right edge.
            float y = 432;
            PaperLine(top, 0, y + 62, 720, 2);
            var strip = Panel(top, new Color(1, 1, 1, 0)); strip.name = "Home.Filters"; Place(strip, 0, y, 720, 64);
            strip.gameObject.AddComponent<RectMask2D>();
            var row = new GameObject("Filters", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(strip, false);
            float x = 32;
            for (int i = -1; i < HomeCategoryNames.Length; i++)
            {
                int index = i;
                string tabName = Loc.T(i < 0 ? "All" : HomeCategoryNames[i]);
                bool active = _homeFilter == i;
                var tab = HomeShape(row, "Home.Filter." + (i + 1), null, Color.clear, x, 0, 120, 64, () => { _homeFilter = index; ShowLauncher(); });
                var tabText = ReviewText(tab.transform, tabName, 0, 0, 400, 58, 26, active ? PaperText : PaperText3, false);
                tabText.raycastTarget = false; tabText.horizontalOverflow = HorizontalWrapMode.Overflow;
                float width = Mathf.Ceil(tabText.preferredWidth) + 4;
                Place(tab.GetComponent<RectTransform>(), x, 0, width, 64); Place(tabText.rectTransform, 0, 0, width, 58);
                if (active)
                {
                    var underline = Panel(tab.transform, PaperAccent); underline.name = "Paper.Underline";
                    Place(underline, 0, 58, width, 4); underline.GetComponent<Image>().raycastTarget = false;
                }
                x += width + 40;
            }
            Place(row, 0, 0, x, 64);
            var side = strip.gameObject.AddComponent<HomeSideScroll>();
            side.content = row; side.viewport = strip; side.vertical = false; side.Outer = scroll;
            row.anchoredPosition = new Vector2(_homeStripX, 0);
            side.onValueChanged.AddListener(v => _homeStripX = row.anchoredPosition.x);
            PaperHomeFadeRight(strip, 630, 0, 90, 62);
            y += 64;

            // Continue playing and recently played appear after the first game.
            var recent = HomeRecent().Select(id => all.FirstOrDefault(g => g.Id == id)).Where(g => g != null).ToList();
            if (recent.Count == 0) return y;
            var last = recent[0];
            y += 48;
            var resume = HomeShape(top, "Home.Continue", null, Color.clear, 32, y, 656, 128, () => HomeOpen(last, scroll));
            PaperHomeThumb(resume.transform, last.Id, 0, 8, 112, 28);
            PaperHomeLabel(resume.transform, Loc.T(last.Title), 136, 12, 424, 44, 32, PaperText, true, 20);
            string resumeLine = Loc.T("Continue");
            var setup = SetupInfoFor(last.Id);
            if (setup != null && setup.LevelLine)
            {
                int tier = ReferenceDifficultyFor(last.Id);
                string track = last.Id == "99_WATERSORT" || last.Id == "118_RINGSORT" ? SortTrack(last.Id, tier) : last.Id;
                int level = Level(track);
                resumeLine += " · " + Loc.Numbered("Level", level);
                // The bar shows progress through the current set of ten levels.
                var rail = Panel(resume.transform, PaperHair); Place(rail, 136, 106, 424, 6); ReviewPlate(rail, PaperHair, 3);
                var filled = Panel(resume.transform, PaperAccent); Place(filled, 136, 106, 42.4f * ((level - 1) % 10 + 1), 6);
                ReviewPlate(filled, PaperAccent, 3);
                rail.GetComponent<Image>().raycastTarget = filled.GetComponent<Image>().raycastTarget = false;
            }
            var resumeText = ReviewText(resume.transform, resumeLine, 136, 58, 424, 34, 24, PaperText3, false);
            resumeText.raycastTarget = false;
            PaperDisc(resume.transform, 584, 28, 72, PaperAccent);
            PaperIcon(resume.transform, "PaperPlay", 610, 52, 24, PaperOnAccent);
            y += 128 + 48;

            var recentTitle = ReviewText(top, Loc.T("Recently played"), 32, y, 500, 48, 32, PaperText);
            recentTitle.raycastTarget = false;
            y += 72;
            for (int i = 0; i < Mathf.Min(5, recent.Count); i++)
            {
                var game = recent[i];
                var tile = HomeShape(top, "Home.Recent." + game.Id, null, Color.clear, 32 + i * 136, y, 112, 148, () => HomeOpen(game, scroll));
                PaperHomeThumb(tile.transform, game.Id, 0, 0, 112, 28);
                PaperHomeLabel(tile.transform, Loc.T(game.Title), 0, 118, 112, 30, 22, PaperText2, false, 14);
            }
            return y + 148;
        }

        private float HomeCategoryCards(RectTransform top, PlayableGame[] all)
        {
            for (int i = 0; i <= HomeCategoryNames.Length; i++)
            {
                bool everything = i == HomeCategoryNames.Length;
                int index = everything ? -2 : i;
                float x = 32 + (i % 2) * 340, y = 16 + (i / 2) * 436;
                // -2 means "all games" inside the Categories tab.
                var card = PaperCard(top, x, y, 316, 412, 24);
                HomeShape(card, "Home.Category." + i, null, Color.clear, 0, 0, 316, 412, () => HomeGo(HomeTabCategories, index));
                string[] ids = everything
                    ? new[] { HomeCategoryGames[0][0], HomeCategoryGames[2][3], HomeCategoryGames[4][0], HomeCategoryGames[6][0] }
                    : HomeCategoryGames[i];
                for (int k = 0; k < 4; k++) PaperHomeThumb(card, ids[k % ids.Length], 20 + (k % 2) * 142, 20 + (k / 2) * 142, 134, 16);
                string title = everything ? "All games" : HomeCategoryNames[i];
                int total = everything ? all.Length : ids.Length;
                Color dot = everything ? PaperAccent : Grape.C(HomeCategoryColors[i]);
                PaperHomeLabel(card, Loc.T(title), 20, 316, 276, 40, 30, PaperText, true, 18);
                PaperDisc(card, 20, 370, 12, dot);
                PaperHomeLabel(card, total + " " + Loc.T("games"), 44, 360, 250, 32, 24, PaperText3, false, 16);
            }
            return 16 + 4 * 436;
        }

        // ---- Game cards --------------------------------------------------------

        private void HomeGameCell(RectTransform content, PlayableGame game, int index, bool list, ScrollRect scroll, LauncherNavigation navigation)
        {
            var cell = new GameObject("GameCard_" + game.Id, typeof(RectTransform)).GetComponent<RectTransform>();
            cell.SetParent(content, false);
            var banner = new GameObject("Banner", typeof(RectTransform)).GetComponent<RectTransform>();
            banner.SetParent(cell, false);
            banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(.5f, .5f);
            banner.sizeDelta = list ? new Vector2(656, 144) : new Vector2(316, 408);
            banner.anchoredPosition = Vector2.zero;

            if (!list) PaperHomeShadow(banner, 0, 0, 316, 316, 28);
            var card = ReviewButton(banner, "Launch_" + game.Id, "", PaperSurface, () => HomeOpen(game, scroll), 0, list ? 16 : 0, list ? 112 : 316, list ? 112 : 316);
            ReviewPlate(card.GetComponent<RectTransform>(), PaperSurface, 28);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (!AddPoster(card.transform, game.Id, 1f, .58f))
            {
                var art = new GameObject("Fallback illustration", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork)).GetComponent<LauncherArtwork>();
                art.transform.SetParent(card.transform, false); Stretch(art.rectTransform); art.SetGame(game.Id);
                AddLauncherNumbers(card.transform, game.Id);
            }

            // Genre dot, genre and the saved stat; the seal marks a game that has been played.
            int c = Array.FindIndex(HomeCategoryGames, ids => ids.Contains(game.Id));
            string stat = HomeCardLine(game.Id);
            bool played = stat != null;
            string meta = "";
            if (c >= 0) meta = Loc.T(HomeCategoryNames[c]);
            if (stat != null) meta = meta.Length > 0 ? meta + " · " + stat : stat;
            Color genreColor = Grape.C(c >= 0 ? HomeCategoryColors[c] : 0x8A6A4A);

            if (list)
            {
                // The whole row opens the game.
                HomeShape(banner, "Row", null, Color.clear, 120, 0, 536, 144, () => HomeOpen(game, scroll));
                float textWidth = (played ? 576 : 620) - 24 - 136;
                PaperHomeLabel(banner, Loc.T(game.Title), 136, 34, textWidth, 40, 30, PaperText, true, 18);
                if (c >= 0) PaperDisc(banner, 136, 88, 12, genreColor);
                PaperHomeLabel(banner, meta, c >= 0 ? 160 : 136, 78, textWidth - (c >= 0 ? 24 : 0), 32, 24, PaperText3, false, 16);
                if (played) PaperSeal(banner, 576, 62, 20);
                PaperIcon(banner, "PaperChevron", 620, 54, 36, PaperText3);
                PaperLine(banner, 0, 142, 656, 2);
            }
            else
            {
                // The whole card opens the game, not only the poster.
                HomeShape(banner, "Row", null, Color.clear, 0, 316, 316, 92, () => HomeOpen(game, scroll));
                if (_homeTab == HomeTabFavourites)
                {
                    var badgeColor = PaperSurface; badgeColor.a = .92f;
                    var badge = Panel(banner, badgeColor); badge.name = "Paper.FavBadge";
                    badge.GetComponent<Image>().sprite = ReviewDisc(); badge.GetComponent<Image>().raycastTarget = false;
                    Place(badge, 244, 16, 56, 56);
                    PaperIcon(badge, "PaperStarFill", 12, 12, 32, PaperAccent);
                }
                PaperHomeLabel(banner, Loc.T(game.Title), 0, 332, played ? 262 : 316, 40, 30, PaperText, true, 18);
                if (played) PaperSeal(banner, 290, 342, 20);
                if (c >= 0) PaperDisc(banner, 0, 386, 12, genreColor);
                PaperHomeLabel(banner, meta, c >= 0 ? 24 : 0, 376, c >= 0 ? 292 : 316, 32, 24, PaperText3, false, 16);
            }
            card.gameObject.AddComponent<LauncherCardFocus>().Initialize(navigation, index);
        }

        // ---- Small drawing helpers ---------------------------------------------

        private Button HomeShape(Transform parent, string name, Sprite sprite, Color fill, float x, float y, float w, float h, Action action)
        {
            var button = ReviewButton(parent, name, "", fill, action, x, y, w, h);
            if (sprite != null)
            {
                button.image.sprite = sprite;
                button.image.type = sprite == Grape.Octagon ? Image.Type.Simple : Image.Type.Sliced;
            }
            return button;
        }

        // Poster crop used outside the game list (named "Thumb", never "Poster").
        private void HomeThumb(Transform parent, string id, float x, float y, float w, float h, float radius)
        {
            var texture = Art.Poster(id);
            if (texture == null) return;
            var holder = Panel(parent, Color.white); Place(holder, x, y, w, h); ReviewPlate(holder, Color.white, radius);
            holder.GetComponent<Image>().raycastTarget = false;
            holder.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var image = new GameObject("Thumb", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(holder, false); image.texture = texture; image.raycastTarget = false; Stretch(image.rectTransform);
            float want = w / h, have = texture.width / (float)texture.height;
            image.uvRect = have > want ? new Rect((1 - want / have) / 2, 0, want / have, 1) : new Rect(0, (1 - have / want) / 2, 1, have / want);
        }

        // Icons rendered from the approved drawings (Resources/ReferenceUI/Home_*).
        private void HomeSprite(Transform parent, string kind, Color ink, float cx, float cy)
        {
            var image = new GameObject("Icon." + kind, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = Art.ReferenceIcon("Home_" + kind);
            image.color = ink; image.raycastTarget = false;
            Place(image.rectTransform, cx - 32, cy - 32, 64, 64);
        }

        private static readonly Dictionary<string, Sprite> HomeSprites = new Dictionary<string, Sprite>();

        private static RectTransform HomeGradient(Transform parent, Color from, Color to, float x, float y, float w, float h)
        {
            string key = ColorUtility.ToHtmlStringRGB(from) + ColorUtility.ToHtmlStringRGB(to);
            Sprite sprite;
            if (!HomeSprites.TryGetValue(key, out sprite) || sprite == null)
            {
                var texture = new Texture2D(1, 64, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Clamp;
                for (int i = 0; i < 64; i++) texture.SetPixel(0, i, Color.Lerp(to, from, i / 63f));
                texture.Apply();
                HomeSprites[key] = sprite = Sprite.Create(texture, new Rect(0, 0, 1, 64), new Vector2(.5f, .5f), 100);
            }
            var rect = Panel(parent, Color.white); Place(rect, x, y, w, h);
            var image = rect.GetComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
            return rect;
        }

        private static Sprite HomeGlow()
        {
            Sprite sprite;
            if (HomeSprites.TryGetValue("glow", out sprite) && sprite != null) return sprite;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f)));
            texture.Apply();
            return HomeSprites["glow"] = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100);
        }
    }

    // Keeps the sections above the game cards moving with the list.
    public sealed class HomeFollowScroll : MonoBehaviour
    {
        public RectTransform Content;
        private void LateUpdate()
        {
            if (Content != null) ((RectTransform)transform).anchoredPosition = new Vector2(0, Content.anchoredPosition.y);
        }
    }

    // Sideways filter strip: mostly-vertical drags go to the page behind it.
    public sealed class HomeSideScroll : ScrollRect
    {
        public ScrollRect Outer;
        private bool _outer;
        public override void OnBeginDrag(PointerEventData data)
        {
            _outer = Outer != null && Mathf.Abs(data.delta.y) > Mathf.Abs(data.delta.x);
            if (_outer) Outer.OnBeginDrag(data); else base.OnBeginDrag(data);
        }
        public override void OnDrag(PointerEventData data) { if (_outer) Outer.OnDrag(data); else base.OnDrag(data); }
        public override void OnEndDrag(PointerEventData data) { if (_outer) Outer.OnEndDrag(data); else base.OnEndDrag(data); }
        public override void OnInitializePotentialDrag(PointerEventData data)
        {
            if (Outer != null) Outer.OnInitializePotentialDrag(data);
            base.OnInitializePotentialDrag(data);
        }
    }
}
