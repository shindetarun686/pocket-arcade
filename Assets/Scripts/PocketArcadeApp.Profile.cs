using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Player profile: a name and one of 20 grape faces, saved on this phone
    // only. Opened from the grape at the top-left of Home.
    public sealed partial class PocketArcadeApp
    {
        private const string ProfileNameKey = "home.name", ProfileGrapeKey = "home.avatar";
        private const int ProfileGrapes = 20, ProfileNameLength = 12;

        private static string ProfileName
        {
            get
            {
                string name = PlayerPrefs.GetString(ProfileNameKey, "");
                return name.Length > 0 ? name : Loc.T("Player");
            }
        }

        private static int ProfileGrape { get { return Mathf.Clamp(PlayerPrefs.GetInt(ProfileGrapeKey, 0), 0, ProfileGrapes - 1); } }

        // The greeting that takes the place of the title on Home.
        private void HomeGreeting(Transform header)
        {
            var open = HomeShape(header, "Home.Profile", null, Color.clear, 32, 82, 470, 96, () => HomeGo(HomeTabProfile));
            ProfileDisc(open.transform, 5, 0, 94, Grape.C(0xFFC23D));
            ProfileDisc(open.transform, 11, 6, 82, Grape.C(0xF6F1FF));
            HomeArt(open.transform, "Avatar_" + ProfileGrape, 10, 5, 84, 84);
            ProfilePencil(open.transform, 71, 59, 34);
            var hello = ReviewText(open.transform, Loc.T("Hi") + ", " + ProfileName + "!", 118, 8, 350, 54, 42, Color.white);
            hello.supportRichText = false;
            hello.resizeTextForBestFit = true; hello.resizeTextMinSize = 22; hello.resizeTextMaxSize = 42;
            ReviewText(open.transform, Loc.T("Ready to play?"), 118, 62, 350, 34, 25, Grape.C(0xD9C8FF), false);
        }

        private void BuildProfile(RectTransform page, float h)
        {
            HomeGradient(page, Grape.C(0x4A2380), Grape.C(0x2E1A4F), 0, 0, 720, 190);
            var back = HomeShape(page, "Home.Back", Grape.Octagon, Color.white, 32, 90, 76, 76, () => HomeGo(HomeTabHome));
            Glyph(back.transform, "chevron0", Grape.DayPrimary, 18, 18, 40, 40);
            GrapeDrop(back, 6);
            ReviewText(page, Loc.T("My Profile"), 132, 90, 540, 76, 44, Color.white);

            var viewport = Panel(page, Color.clear); viewport.name = "Profile.Viewport";
            Place(viewport, 0, 190, 720, h - 190);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Profile.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false); scroll.content = body;

            // Nothing is saved until SAVE is pressed.
            int chosen = ProfileGrape;
            var glow = Panel(body, Grape.C(0xB58CFF, 140)); Place(glow, 150, -20, 420, 340);
            glow.GetComponent<Image>().sprite = HomeGlow(); glow.GetComponent<Image>().raycastTarget = false;
            ProfileDisc(body, 234, 24, 252, Grape.C(0xFFC23D));
            ProfileDisc(body, 246, 36, 228, Color.white);
            var big = HomeArt(body, "Avatar_" + chosen, 248, 38, 224, 224);

            ReviewText(body, Loc.T("PICK YOUR GRAPE"), 40, 290, 640, 40, 26, HomeAccent);
            var board = HomePlate(body, 32, 336, 656, 512, HomeCard, 0, 36);
            Color picked = Grape.C(ReferenceDarkMode ? 0x4A3A22 : 0xFFF1CC);
            var mark = HomePlate(board, 0, 0, 118, 118, picked, 0, 30);
            System.Action<int> showMark = i => Place(mark, 17 + (i % 5) * 126, 9 + (i / 5) * 124, 118, 118);
            showMark(chosen);
            for (int i = 0; i < ProfileGrapes; i++)
            {
                int index = i;
                var face = HomeShape(board, "Profile.Grape." + i, null, Color.clear, 17 + (i % 5) * 126, 9 + (i / 5) * 124, 118, 118, () =>
                {
                    chosen = index; showMark(index);
                    big.sprite = Art.ReferenceIcon("Avatar_" + index);
                });
                HomeArt(face.transform, "Avatar_" + i, 5, 5, 108, 108);
            }

            ReviewText(body, Loc.T("WHAT SHOULD WE CALL YOU?"), 40, 868, 640, 40, 26, HomeAccent);
            HomePlate(body, 32, 912, 656, 100, Grape.C(0x8A4FD6), 0, 32);
            var box = Panel(body, HomeCard); box.name = "Profile.NameBox"; Place(box, 38, 918, 644, 88);
            ReviewPlate(box, HomeCard, 27);
            var hint = ReviewText(box, Loc.T("Player"), 30, 8, 540, 72, 40, Grape.C(0x9A8CB5));
            var typed = ReviewText(box, "", 30, 8, 540, 72, 40, ReviewInk);
            typed.supportRichText = false;
            var input = box.gameObject.AddComponent<InputField>();
            input.textComponent = typed; input.placeholder = hint; input.targetGraphic = box.GetComponent<Image>();
            input.characterLimit = ProfileNameLength;
            input.text = PlayerPrefs.GetString(ProfileNameKey, "");
            ProfilePencil(box, 575, 17, 54);
            ReviewText(body, Loc.T("Up to 12 letters. Stays on this phone only."), 40, 1024, 640, 36, 23, HomeMuted, false);

            var save = HomeShape(body, "Profile.Save", GrapeBevel, Grape.C(0x3FB46A), 60, 1120, 600, 104, () =>
            {
                PlayerPrefs.SetString(ProfileNameKey, input.text.Trim());
                PlayerPrefs.SetInt(ProfileGrapeKey, chosen);
                PlayerPrefs.Save();
                HomeGo(HomeTabHome);
            });
            GrapeDrop(save, 10);
            ReviewText(save.transform, Loc.T("SAVE"), 0, 0, 600, 104, 40, Color.white).alignment = TextAnchor.MiddleCenter;

            Place(body, 0, 0, 720, Mathf.Max(1280, h - 190));
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
        }

        private void ProfileDisc(Transform parent, float x, float y, float size, Color fill)
        {
            var disc = Panel(parent, fill); Place(disc, x, y, size, size);
            var image = disc.GetComponent<Image>(); image.sprite = ReviewDisc(); image.raycastTarget = false;
        }

        // Gold round badge with the pencil, so the grape reads as editable.
        private void ProfilePencil(Transform parent, float x, float y, float size)
        {
            HomeArt(parent, "Home_pencil", x, y, size, size);
        }
    }
}
