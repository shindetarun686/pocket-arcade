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
            PaperMeHeader(page, Loc.T("My Profile"), "Home.Back", () => HomeGo(HomeTabHome));

            var viewport = Panel(page, Color.clear); viewport.name = "Profile.Viewport";
            Place(viewport, 0, 190, 720, h - 190);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 70;
            var body = new GameObject("Profile.Content", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(viewport, false); scroll.content = body;

            // Nothing is saved until Save is pressed.
            int chosen = ProfileGrape;
            PaperDisc(body, 250, 6, 220, PaperHair2);
            PaperDisc(body, 252, 8, 216, PaperPage);
            PaperDisc(body, 260, 16, 200, PaperAccent);
            PaperDisc(body, 264, 20, 192, PaperSurface);
            var big = HomeArt(body, "Avatar_" + chosen, 264, 20, 192, 192);

            PaperMeLabel(body, PaperMeSentence(Loc.T("PICK YOUR GRAPE")), 32, 264, 640, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            var board = PaperCard(body, 32, 312, 656, 528);
            var mark = PaperMeRingHolder(board, 108, 108, 24, 4, PaperPage);
            System.Action<int> showMark = i => Place(mark, 24 + (i % 5) * 125, 24 + (i / 5) * 124, 108, 108);
            showMark(chosen);
            for (int i = 0; i < ProfileGrapes; i++)
            {
                int index = i;
                var face = HomeShape(board, "Profile.Grape." + i, null, Color.clear, 24 + (i % 5) * 125, 24 + (i / 5) * 124, 108, 108, () =>
                {
                    chosen = index; showMark(index);
                    big.sprite = Art.ReferenceIcon("Avatar_" + index);
                });
                HomeArt(face.transform, "Avatar_" + i, 14, 14, 80, 80);
            }

            PaperMeLabel(body, PaperMeSentence(Loc.T("WHAT SHOULD WE CALL YOU?")), 32, 880, 640, 32, 24, PaperText3, TextAnchor.MiddleLeft);
            var edge = Panel(body, PaperHair2); edge.name = "Profile.NameEdge"; Place(edge, 32, 928, 656, 96);
            ReviewPlate(edge, PaperHair2, 20); edge.GetComponent<Image>().raycastTarget = false;
            var box = Panel(body, PaperSurface); box.name = "Profile.NameBox"; Place(box, 34, 930, 652, 92);
            ReviewPlate(box, PaperSurface, 18);
            var hint = ReviewText(box, Loc.T("Player"), 26, 6, 540, 80, 32, PaperText3, false);
            hint.raycastTarget = false;
            var typed = ReviewText(box, "", 26, 6, 540, 80, 32, PaperText, false);
            typed.supportRichText = false;
            var input = box.gameObject.AddComponent<InputField>();
            input.textComponent = typed; input.placeholder = hint; input.targetGraphic = box.GetComponent<Image>();
            input.characterLimit = ProfileNameLength;
            input.text = PlayerPrefs.GetString(ProfileNameKey, "");
            PaperIcon(box, "PaperPencil", 586, 28, 36, PaperText3);
            PaperMeLabel(body, Loc.T("Up to 12 letters. Stays on this phone only."), 32, 1040, 656, 32, 24, PaperText3, TextAnchor.MiddleLeft);

            PaperPrimaryButton(body, "Profile.Save", PaperMeSentence(Loc.T("SAVE")), 32, 1120, 656, 96, () =>
            {
                PlayerPrefs.SetString(ProfileNameKey, input.text.Trim());
                PlayerPrefs.SetInt(ProfileGrapeKey, chosen);
                PlayerPrefs.Save();
                HomeGo(HomeTabHome);
            }, 34, 20);

            Place(body, 0, 0, 720, Mathf.Max(1290, h - 190));
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
        }

        // Movable selection tile: burgundy ring around a paper centre.
        private RectTransform PaperMeRingHolder(Transform parent, float w, float h, float radius, float width, Color inside)
        {
            var ring = Panel(parent, PaperAccent); ring.name = "Profile.Selected";
            Place(ring, 0, 0, w, h); ReviewPlate(ring, PaperAccent, radius); ring.GetComponent<Image>().raycastTarget = false;
            var core = Panel(ring, inside);
            Place(core, width, width, w - width * 2, h - width * 2); ReviewPlate(core, inside, radius - width);
            core.GetComponent<Image>().raycastTarget = false;
            return ring;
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
