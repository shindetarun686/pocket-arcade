using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // "Paper" theme helpers: warm paper surfaces, ink text, one burgundy accent, line icons, hairlines,
    // soft shadows and the wax-seal dot. Presentation only. Used by the shared screens (home, categories,
    // favourites, search, lobby, popups, settings, profile, My Vineyard). Reference coordinates are 720 wide;
    // the approved mock-ups are 360 wide, so multiply mock-up numbers by 2.
    public sealed partial class PocketArcadeApp
    {
        // ---- colours (day and night) -------------------------------------------------------------------
        private static Color PaperPage { get { return ReferenceDarkMode ? Grape.NightPage : Grape.DayPage; } }
        private static Color PaperSurface { get { return ReferenceDarkMode ? Grape.NightSurface : Grape.DaySurface; } }
        private static Color PaperText { get { return ReferenceDarkMode ? Grape.NightInk : Grape.DayInk; } }
        private static Color PaperText2 { get { return ReferenceDarkMode ? Grape.NightMuted : Grape.DayMuted; } }
        private static Color PaperText3 { get { return ReferenceDarkMode ? Grape.C(0xA09598) : Grape.C(0x6F6371); } }
        private static Color PaperAccent { get { return ReferenceDarkMode ? Grape.NightPrimary : Grape.DayPrimary; } }
        private static Color PaperOnAccent { get { return ReferenceDarkMode ? Grape.C(0x241A26) : Color.white; } }
        private static Color PaperHair { get { var c = PaperText; c.a = .12f; return c; } }
        private static Color PaperHair2 { get { var c = PaperText; c.a = .20f; return c; } }
        // Genre dots (small, muted): Puzzle, Logic, Numbers, Word, Cards, Board, Arcade.
        private static readonly int[] PaperGenreColors = { 0xC2506F, 0x4F86B8, 0xD2804F, 0x4F9A7A, 0xB0475A, 0x8A6A4A, 0xC9A24A };

        // ---- wording ------------------------------------------------------------------------------------

        // Paper-screen wording. English shows the approved wording. Other languages keep the original app's
        // translation of oldKey (the exact English key the screen used before), set in sentence case, so
        // translated players lose nothing. If the old key has no translation, the English wording is shown.
        private static string PaperT(string english, string oldKey)
        {
            if (Loc.Current == "en") return english;
            string translated = Loc.T(oldKey);
            if (string.IsNullOrEmpty(translated) || translated == oldKey) return english;
            return PaperMeSentence(translated);
        }

        // ---- pieces ------------------------------------------------------------------------------------

        // Line icon from Resources/ReferenceUI (PaperBack, PaperSearch, PaperGear, PaperStar, PaperStarFill, PaperHome,
        // PaperCats, PaperSettings, PaperChevron, PaperDown, PaperGrid, PaperList, PaperPencil, PaperHelp, PaperBot,
        // PaperUser, PaperVolume, PaperMusic, PaperVibrate, PaperSun, PaperMoon, PaperReset, PaperShield, PaperDoc,
        // PaperInfo, PaperBell, PaperClose, PaperHeart, PaperTrophy, PaperPlay). White artwork, tinted by "tint".
        private static Image PaperIcon(Transform parent, string icon, float x, float y, float size, Color tint)
        {
            var go = new GameObject("Paper.Icon." + icon, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = Art.ReferenceIcon(icon); image.preserveAspect = true; image.color = tint; image.raycastTarget = false;
            Place(image.rectTransform, x, y, size, size);
            return image;
        }

        // Raised card: soft shadow, hairline edge, surface fill. Returns the surface; put children in it.
        private static RectTransform PaperCard(Transform parent, float x, float y, float w, float h, float radius = 24)
        {
            var shadow = Panel(parent, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .10f)); shadow.name = "Paper.Shadow";
            Place(shadow, x, y + 5, w, h); ReviewPlate(shadow, shadow.GetComponent<Image>().color, radius); shadow.GetComponent<Image>().raycastTarget = false;
            var edge = Panel(parent, PaperHair); edge.name = "Paper.Edge";
            Place(edge, x - 1.5f, y - 1.5f, w + 3, h + 3); ReviewPlate(edge, PaperHair, radius + 1.5f); edge.GetComponent<Image>().raycastTarget = false;
            var card = Panel(parent, PaperSurface); card.name = "Paper.Card";
            Place(card, x, y, w, h); ReviewPlate(card, PaperSurface, radius);
            return card;
        }

        // Wax-seal dot: the sign for "played" games and earned badges. size is the dot diameter.
        private static void PaperSeal(Transform parent, float x, float y, float size)
        {
            var accent = PaperAccent;
            var halo = Panel(parent, new Color(accent.r, accent.g, accent.b, .18f)); halo.name = "Paper.Seal.Halo";
            halo.GetComponent<Image>().sprite = ReviewDisc(); halo.GetComponent<Image>().raycastTarget = false;
            Place(halo, x - size * .2f, y - size * .2f, size * 1.4f, size * 1.4f);
            var dot = Panel(parent, accent); dot.name = "Paper.Seal";
            dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, x, y, size, size);
            var ring = Panel(dot, new Color(1, 1, 1, .28f)); ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
            Stretch(ring);
            var core = Panel(ring, accent); core.GetComponent<Image>().sprite = ReviewDisc(); core.GetComponent<Image>().raycastTarget = false;
            Place(core, size * .2f, size * .2f, size * .6f, size * .6f);
        }

        // Plain filled disc (genre dots, step dots, switch knobs).
        private static RectTransform PaperDisc(Transform parent, float x, float y, float size, Color color)
        {
            var disc = Panel(parent, color); disc.name = "Paper.Disc";
            disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
            Place(disc, x, y, size, size);
            return disc;
        }

        // One-pixel-class line, e.g. under tabs or between rows.
        private static RectTransform PaperLine(Transform parent, float x, float y, float w, float h = 2)
        {
            var line = Panel(parent, PaperHair); line.name = "Paper.Line";
            line.GetComponent<Image>().raycastTarget = false;
            Place(line, x, y, w, h);
            return line;
        }

        // Filled accent button (primary action). Label is the already-translated text.
        private Button PaperPrimaryButton(Transform parent, string name, string label, float x, float y, float w, float h, Action action, int fontSize = 32, float radius = 20)
        {
            var button = ReviewButton(parent, name, "", PaperAccent, action, x, y, w, h);
            ReviewPlate(button.GetComponent<RectTransform>(), PaperAccent, radius);
            var text = button.GetComponentInChildren<Text>();
            if (text != null) UnityEngine.Object.Destroy(text.gameObject);
            var caption = ReviewText(button.transform, label, 8, 0, w - 16, h, fontSize, PaperOnAccent); caption.alignment = TextAnchor.MiddleCenter; caption.raycastTarget = false;
            caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 16; caption.resizeTextMaxSize = fontSize;
            return button;
        }

        // Outlined button (secondary action) on a surface of colour "behind".
        private Button PaperSecondaryButton(Transform parent, string name, string label, float x, float y, float w, float h, Color behind, Action action, int fontSize = 32, float radius = 20)
        {
            var edge = Panel(parent, PaperHair2); edge.name = name + ".Edge";
            Place(edge, x, y, w, h); ReviewPlate(edge, PaperHair2, radius); edge.GetComponent<Image>().raycastTarget = false;
            var button = ReviewButton(parent, name, "", behind, action, x + 2, y + 2, w - 4, h - 4);
            ReviewPlate(button.GetComponent<RectTransform>(), behind, Mathf.Max(4, radius - 2));
            var text = button.GetComponentInChildren<Text>();
            if (text != null) UnityEngine.Object.Destroy(text.gameObject);
            var caption = ReviewText(button.transform, label, 8, 0, w - 20, h - 4, fontSize, PaperText); caption.alignment = TextAnchor.MiddleCenter; caption.raycastTarget = false;
            caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 16; caption.resizeTextMaxSize = fontSize;
            return button;
        }

        // Switch drawing only (88 x 52). The caller puts its own click handling on a button over it.
        private static void PaperSwitchVisual(Transform parent, float x, float y, bool on, float alpha = 1)
        {
            var accent = on ? PaperAccent : PaperHair2; accent.a *= alpha;
            var track = Panel(parent, accent); track.name = "Paper.Switch";
            Place(track, x, y, 88, 52); ReviewPlate(track, accent, 26); track.GetComponent<Image>().raycastTarget = false;
            var knob = PaperDisc(track, on ? 40 : 6, 6, 40, ReferenceDarkMode && on ? Grape.C(0x241A26) : Color.white);
            knob.name = "Paper.Switch.Knob";
        }
    }
}
