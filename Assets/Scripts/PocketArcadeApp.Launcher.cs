using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private float _launcherPosition = 1f;
        private string _launcherReturnId;
        private static Sprite _launcherRounded;

        private static Sprite LauncherRounded()
        {
            if (_launcherRounded != null) return _launcherRounded;
            // Independently generated UI primitive; no original APK texture is used.
            const int size = 128, radius = 40;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Launcher rounded panel";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius));
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius));
                float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(radius + 0.5f - distance)));
            }
            texture.SetPixels32(pixels); texture.Apply();
            _launcherRounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _launcherRounded;
        }

        private void BuildIllustratedLauncher()
        {
            float savedPosition = _launcherPosition;
            if (_launcherReturnId != null) ScreenEnter(-1);
            var shell = Panel(_root, LauncherTheme.Background);
            shell.name = "Launcher";
            Stretch(shell);

            var header = Panel(shell, LauncherTheme.Background);
            Place(header, 0, 56, -.01f, 132);
            var settings = Button(header, "", LauncherTheme.Background, ShowSettings);
            settings.name = "Launcher.Settings";
            Place(settings.GetComponent<RectTransform>(), 28, 0, 140, 132);
            var gear = new GameObject("Settings icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork));
            gear.transform.SetParent(settings.transform, false);
            var gearRect = gear.GetComponent<RectTransform>();
            Place(gearRect, 39, 5, 62, 62);
            gear.GetComponent<LauncherArtwork>().SetGame("SETTINGS");
            var settingsLabel = Text(settings.transform, "SETTINGS", 24, FontStyle.Bold, LauncherTheme.Text);
            settingsLabel.alignment = TextAnchor.MiddleCenter;
            Place(settingsLabel.rectTransform, 0, 78, 140, 36);
            var heading = Text(header, "POCKET ARCADE", 56, FontStyle.Bold, LauncherTheme.Text);
            heading.alignment = TextAnchor.MiddleCenter;
            Place(heading.rectTransform, 180, 12, -180, 82);

            var viewport = Panel(shell, LauncherTheme.Background);
            viewport.name = "Launcher.Viewport";
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(36, 168); viewport.offsetMax = new Vector2(-92, -194);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 70;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.decelerationRate = .08f;
            scroll.viewport = viewport;
            var content = new GameObject("Game shelf", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1); content.anchoredPosition = Vector2.zero;
            scroll.content = content;
            var grid = content.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.spacing = new Vector2(28, 28);
            grid.padding = new RectOffset(8, 8, 10, 20);
            grid.childAlignment = TextAnchor.UpperLeft;

            var track = Panel(shell, LauncherTheme.Track);
            track.name = "Launcher.Scrollbar";
            track.anchorMin = new Vector2(1, 0); track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(-74, 178); track.offsetMax = new Vector2(-26, -204);
            var handle = Panel(track, LauncherTheme.Thumb);
            handle.name = "Handle";
            Stretch(handle);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle; scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;

            var navigation = viewport.gameObject.AddComponent<LauncherNavigation>();
            navigation.Initialize(scroll, grid);
            // Favourites first; otherwise catalogue order.
            var games = PlayableGames().OrderBy(g => IsFavourite(g.Id) ? 0 : 1).ToArray();
            for (int index = 0; index < games.Length; index++)
            {
                var game = games[index];
                var wrapper = new GameObject("GameCard_" + game.Id, typeof(RectTransform)).GetComponent<RectTransform>();
                wrapper.SetParent(content, false);
                var card = Button(wrapper, "", LauncherArtwork.BackgroundFor(game.Id), () =>
                {
                    _launcherReturnId = game.Id;
                    _launcherPosition = scroll.verticalNormalizedPosition;
#if POCKET_ARCADE_DEVELOPMENT_PREVIEW
                    Debug.Log("PocketArcade menu open: " + game.Id);
#endif
                    AnalyticsSelectGame(game.Id);
                    ShowLobby(game);
                });
                card.name = "Launch_" + game.Id;
                Stretch(card.GetComponent<RectTransform>());
                var image = card.GetComponent<Image>();
                image.sprite = LauncherRounded(); image.type = Image.Type.Sliced;
                card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var art = new GameObject("Independent illustration", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork));
                art.transform.SetParent(card.transform, false);
                Stretch(art.GetComponent<RectTransform>());
                art.GetComponent<LauncherArtwork>().SetGame(game.Id);
                bool poster = AddPoster(card.transform, game.Id);
                var title = Text(card.transform, game.Title, 48, FontStyle.Bold, LauncherArtwork.TitleFor(game.Id));
                title.alignment = TextAnchor.MiddleCenter;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 38; title.resizeTextMaxSize = 48;
                title.verticalOverflow = VerticalWrapMode.Truncate;
                title.rectTransform.anchorMin = new Vector2(.06f, .79f); title.rectTransform.anchorMax = new Vector2(.94f, .97f);
                title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;
                StyleTitle(title);
                if (!poster) AddLauncherNumbers(card.transform, game.Id);
                if (IsFavourite(game.Id))
                {
                    var favBadge = Panel(card.transform, Ui.Gold); favBadge.name = "Favourite"; favBadge.GetComponent<Image>().raycastTarget = false;
                    favBadge.GetComponent<Image>().sprite = DuelDisc();
                    favBadge.anchorMin = favBadge.anchorMax = new Vector2(1, 1); favBadge.pivot = new Vector2(1, 1); favBadge.anchoredPosition = new Vector2(-14, -14); favBadge.sizeDelta = new Vector2(64, 64);
                    var starGlyph = Glyph(favBadge, "star", Ui.OnPrimary, 12, 12, 40, 40);
                }
                string progress = LauncherProgress(game.Id);
                if (progress != null)
                {
                    var pill = Panel(card.transform, new Color(0, 0, 0, .55f)); pill.name = "Progress";
                    pill.GetComponent<Image>().raycastTarget = false; pill.GetComponent<Image>().sprite = LauncherRounded(); pill.GetComponent<Image>().type = Image.Type.Sliced;
                    pill.anchorMin = new Vector2(.08f, .03f); pill.anchorMax = new Vector2(.92f, .14f); pill.offsetMin = pill.offsetMax = Vector2.zero;
                    var label = Text(pill, progress, 30, FontStyle.Bold, Color.white); label.color = Color.white;
                    label.alignment = TextAnchor.MiddleCenter; label.resizeTextForBestFit = true; label.resizeTextMinSize = 20; label.resizeTextMaxSize = 30; Stretch(label.rectTransform);
                }
                var focus = card.gameObject.AddComponent<LauncherCardFocus>();
                focus.Initialize(navigation, index);
                if (_launcherReturnId == null) UiMotion.Pop(card, .04f + index * .03f, .3f);
            }
            var footer = Panel(shell, LauncherTheme.Background);
            footer.anchorMin = Vector2.zero; footer.anchorMax = new Vector2(1, 0);
            footer.pivot = Vector2.zero; footer.sizeDelta = new Vector2(0, 152);
            var count = Text(footer, "20 GAMES", 34, FontStyle.Bold, LauncherTheme.Text);
            Place(count.rectTransform, 40, 45, 245, 50);
            var up = Button(footer, "UP", LauncherTheme.Surface, () => navigation.Page(1));
            up.name = "Launcher.PageUp";
            Place(up.GetComponent<RectTransform>(), 385, 12, 280, 132);
            var down = Button(footer, "DOWN", LauncherTheme.Surface, () => navigation.Page(-1));
            down.name = "Launcher.PageDown";
            Place(down.GetComponent<RectTransform>(), 700, 12, 280, 132);
            navigation.PageUp = up; navigation.PageDown = down;
            RoundSurface(up.GetComponent<RectTransform>(), LauncherTheme.Surface); RoundSurface(down.GetComponent<RectTransform>(), LauncherTheme.Surface);
            navigation.Refresh();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = savedPosition;
            scroll.onValueChanged.AddListener(value => _launcherPosition = scroll.verticalNormalizedPosition);
            navigation.UpdatePaging();
            // Retain the selected card on return without moving focus on a fresh launch.
            if (_launcherReturnId != null && EventSystem.current != null)
            {
                var target = content.Find("GameCard_" + _launcherReturnId + "/Launch_" + _launcherReturnId);
                if (target != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
            }
        }

        // Full-bleed HD poster over the code-drawn artwork, when one is bundled.
        private static bool AddPoster(Transform card, string id)
        {
            var texture = Art.Poster(id);
            if (texture == null) return false;
            var poster = new GameObject("Poster", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            poster.transform.SetParent(card, false); poster.texture = texture; poster.raycastTarget = false;
            var rect = poster.rectTransform; Stretch(rect);
            // Cover-fit: crop the poster to the card's aspect.
            float cardAspect = 624f / 800f, imageAspect = texture.width / (float)texture.height;
            poster.uvRect = imageAspect > cardAspect ? new Rect((1 - cardAspect / imageAspect) / 2, 0, cardAspect / imageAspect, 1) : new Rect(0, (1 - imageAspect / cardAspect) / 2, 1, imageAspect / cardAspect);
            // Reference art already has the recorded palette; no dark title scrim.
            if (Art.ReferencePoster(id) != null) return true;
            var fade = new GameObject("Poster.Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fade.transform.SetParent(card, false); fade.raycastTarget = false; fade.sprite = Art.FadeDown; fade.color = new Color(0, 0, 0, .28f);
            fade.rectTransform.anchorMin = new Vector2(0, .58f); fade.rectTransform.anchorMax = Vector2.one; fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;
            return true;
        }

        private static void StyleTitle(Text title)
        {
            var outline = title.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0, 0, 0, .55f); outline.effectDistance = new Vector2(2, -2);
            var shadow = title.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, .45f); shadow.effectDistance = new Vector2(0, -5);
        }

        // Short progress line for a game card, or null before first play.
        private static string LauncherProgress(string id)
        {
            switch (id)
            {
                case "99_WATERSORT": case "118_RINGSORT": case "141_ARROWS": case "125_AMAZE": case "92_FLOW":
                    return SaveStore.GetInt("level." + id, 0) > 0 ? "LEVEL " + Level(id) : null;
                case "154_QUEENS": case "158_SHIKAKU": case "111_NUMBERSUMS":
                    return SaveStore.GetInt("level." + id, 0) > 1 ? "PUZZLE " + Level(id) : null;
                case "73_2048": case "152_MATCHINGNUMBERS":
                    return Best(id + ".score") > 0 ? "BEST " + Best(id + ".score") : null;
                case "60_SLIDINGPUZZLE": return Best(id + ".moves") > 0 ? "BEST " + Best(id + ".moves") + " MOVES" : null;
                case "49_MEMORY": return Best(id + ".turns") > 0 ? "BEST " + Best(id + ".turns") + " TURNS" : null;
                case "78_SIMON": return Best(id + ".rounds") > 0 ? "BEST ROUND " + Best(id + ".rounds") : null;
                case "74_WORDLE": case "76_HANGMAN": case "57_DOTSBOXES":
                    return SaveStore.GetInt("played." + id) > 0 ? "STREAK " + Streak(id) : null;
                case "59_SUDOKU": case "80_MINESWEEPER":
                    for (int d = 0; d < 3; d++) if (Best(id + ".time." + d) > 0) return "BEST " + FormatTime(Best(id + ".time." + d));
                    return null;
                default: return null;
            }
        }

        private static void AddLauncherNumbers(Transform card, string id)
        {
            int size = id == "59_SUDOKU" ? 4 : id == "60_SLIDINGPUZZLE" ? 4 : 3;
            if (!(id == "111_NUMBERSUMS" || id == "152_MATCHINGNUMBERS" || id == "59_SUDOKU" ||
                  id == "60_SLIDINGPUZZLE" || id == "73_2048")) return;
            for (int row = 0; row < size; row++)
            for (int col = 0; col < size; col++)
            {
                string value = id == "60_SLIDINGPUZZLE" ? (row * size + col + 1).ToString() :
                    id == "73_2048" ? (1 << (1 + (row + col) % 4)).ToString() : ((row * 7 + col * 3 + 2) % 9 + 1).ToString();
                if (id == "60_SLIDINGPUZZLE" && row == size - 1 && col == size - 1) value = "";
                var label = Text(card, value, size == 4 ? 46 : 62, FontStyle.Bold, new Color32(45, 52, 62, 255));
                label.alignment = TextAnchor.MiddleCenter;
                float x = .07f + col * .86f / size, y = .08f + (size - 1 - row) * .62f / size;
                label.rectTransform.anchorMin = new Vector2(x, y);
                label.rectTransform.anchorMax = new Vector2(x + .86f / size - .01f, y + .62f / size - .01f);
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            }
        }
    }
}
