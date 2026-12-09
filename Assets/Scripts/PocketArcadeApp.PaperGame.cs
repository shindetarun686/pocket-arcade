using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Paper theme pieces shared by the game lobby, the lobby settings dialog, How to play, the confirm
    // dialog and Level failed. Presentation only. Reference coordinates are 720 wide (mock-up px x 2).
    public sealed partial class PocketArcadeApp
    {
        // Ink at 62 % over the game behind a dialog.
        private static Color PaperGameDim { get { return new Color(36 / 255f, 26 / 255f, 38 / 255f, .62f); } }

        // Transparent square button with a line icon in the middle (back, star, gear, close).
        private Button PaperGameIconButton(Transform parent, string name, string icon, float x, float y, float box, float iconSize, Color tint, Action action)
        {
            var button = ReviewButton(parent, name, "", Color.clear, action, x, y, box, box);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) UnityEngine.Object.Destroy(label.gameObject);
            PaperIcon(button.transform, icon, (box - iconSize) / 2, (box - iconSize) / 2, iconSize, tint);
            return button;
        }

        // Icon plus label, centred together inside a button (Play vs Bot / Play vs Friend).
        private void PaperGameButtonContent(Transform button, float bw, float bh, string icon, string label, int size, Color ink)
        {
            float avail = bw - 40 - 40 - 12;
            var text = ReviewText(button, label, 0, 0, avail, bh, size, ink, false);
            text.alignment = TextAnchor.MiddleLeft; text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow; text.raycastTarget = false;
            float textWidth = text.preferredWidth;
            if (textWidth > avail && textWidth > 0)
            {
                text.fontSize = Mathf.Max(16, Mathf.FloorToInt(size * avail / textWidth));
                textWidth = Mathf.Min(avail, text.preferredWidth);
            }
            float start = (bw - (40 + 12 + textWidth)) / 2;
            PaperIcon(button, icon, start, (bh - 40) / 2, 40, ink);
            Place(text.rectTransform, start + 52, 0, textWidth + 8, bh);
        }

        // PaperPrimaryButton / PaperSecondaryButton draw their caption in the slab font. The mock-ups use the
        // plain body font for most buttons (No, Yes, Play again, Play vs Bot ...): call this on those.
        private static void PaperGameRegularCaption(Button button)
        {
            if (button == null) return;
            var texts = button.GetComponentsInChildren<Text>(true);
            if (texts.Length == 0) return;
            var caption = texts[texts.Length - 1];
            if (Art.BodyFont != null) { caption.font = Art.BodyFont; caption.fontStyle = FontStyle.Normal; }
        }

        // Game picture inside a rounded square: the menu poster cropped to a square (object-position 50 % 58 %),
        // or the code-drawn launcher illustration for games without a poster. The caller masks the square.
        private void PaperGamePicture(RectTransform square, string id, float side)
        {
            var poster = Art.ReferencePoster(id);
            if (poster != null)
            {
                var art = new GameObject("Original poster", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(square, false); art.texture = poster; art.raycastTarget = false; Stretch(art.rectTransform);
                float tw = Mathf.Max(1, poster.width), th = Mathf.Max(1, poster.height);
                art.uvRect = tw >= th
                    ? new Rect((1 - th / tw) * .5f, 0, th / tw, 1)
                    : new Rect(0, 1 - (.58f * (th - tw) + tw) / th, 1, tw / th);
                if (!MotionInstant) UiMotion.Fade(art, .5f);
            }
            else
            {
                var art = new GameObject("Lobby.CodeNativeArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(LauncherArtwork)).GetComponent<LauncherArtwork>();
                art.transform.SetParent(square, false); art.SetGame(id); art.raycastTarget = false;
                Place(art.rectTransform, 0, -side * .14f, side, side * 1.28f);
                if (!MotionInstant) UiMotion.Fade(art, .5f);
            }
        }

        // Paper "Are you sure" dialog: ink dim over the game, card, left-aligned title, muted body, No / Yes.
        // Same object names and back-key behaviour as the shared Confirm in PocketArcadeApp.cs, which should call this.
        private void PaperGameConfirm(string title, string message, Action confirmed)
        {
            var overlay = Panel(_root, PaperGameDim);
            overlay.gameObject.name = "ConfirmationOverlay";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("ConfirmationOverlay.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);

            bool hasMessage = !string.IsNullOrEmpty(message);
            Text detail = null; float detailH = 0;
            if (hasMessage)
            {
                detail = ReviewText(layer, Loc.T(message), 48, 0, 528, 40, 28, PaperText2, false);
                detail.name = "ConfirmationOverlay.Description"; detail.alignment = TextAnchor.UpperLeft;
                detail.horizontalOverflow = HorizontalWrapMode.Wrap; detail.verticalOverflow = VerticalWrapMode.Overflow; detail.raycastTarget = false;
                detail.lineSpacing = 1.1f;
                detailH = Mathf.Clamp(detail.preferredHeight, 40, 200);
            }
            float cardH = 48 + 56 + (hasMessage ? 16 + detailH : 0) + 48 + 88 + 48;
            float cardY = Mathf.Max(24, (ReviewHeight - cardH) / 2 - 40);
            var card = PaperCard(layer, 48, cardY, 624, cardH, 32);

            var heading = ReviewText(card, Loc.T(title), 48, 48, 528, 56, 48, PaperText);
            heading.name = "ConfirmationOverlay.Title"; heading.alignment = TextAnchor.MiddleLeft; heading.raycastTarget = false;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 28; heading.resizeTextMaxSize = 48;
            if (detail != null)
            {
                detail.transform.SetParent(card, false);
                Place(detail.rectTransform, 48, 48 + 56 + 16, 528, detailH);
            }
            float buttonsY = 48 + 56 + (hasMessage ? 16 + detailH : 0) + 48;

            var previousBack = _back;
            Action cancel = () => { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); _back = previousBack; };
            _back = cancel;
            var no = PaperSecondaryButton(card, "Confirm.No", Loc.T("No"), 48, buttonsY, 252, 88, PaperSurface, cancel, 32, 20);
            PaperGameRegularCaption(no);
            var yes = PaperPrimaryButton(card, "Confirm.Yes", Loc.T("Yes"), 324, buttonsY, 252, 88,
                () => { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); _back = previousBack; confirmed(); }, 32, 20);
            PaperGameRegularCaption(yes);
            if (!MotionInstant) UiMotion.Fade(overlay, .25f);
        }

        // ---- in-game frame pieces (shared by every game screen; presentation only) -----------------------

        // Plate behind the header figures (You / Bot, Score / Best, Level ...): paper card with hairline and soft shadow.
        // Put the figure texts on top of it (add them to the returned rect, or to the same parent after it).
        // Everything it draws ignores input.
        private RectTransform PaperGameStatPlate(Transform parent, float x, float y, float w, float h)
        {
            var card = PaperCard(parent, x, y, w, h, Mathf.Min(24, h / 2));
            card.name = "Paper.StatPlate";
            card.GetComponent<Image>().raycastTarget = false;
            int at = card.GetSiblingIndex();
            for (int k = 1; k <= 2 && at - k >= 0; k++)
            {
                var sibling = card.parent.GetChild(at - k).GetComponent<Image>();
                if (sibling != null && (sibling.name == "Paper.Shadow" || sibling.name == "Paper.Edge")) sibling.raycastTarget = false;
            }
            return card;
        }

        // Bold tool button face (Undo, Hint, Erase, Notes, Add ...): paper face, 3 px accent ring, soft shadow.
        // Draw the icon (tinted PaperGameToolInk, about 46 % of size) and the count dot on the returned rect; put
        // the real Button (transparent) over it with the same x, y, size so input is unchanged. Size 104 is the
        // standard (52 px in the 360 mock-ups). The caption goes under it: use PaperGameToolCaption.
        private RectTransform PaperGameToolFace(Transform parent, float x, float y, float size)
        {
            var shadow = Panel(parent, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .18f)); shadow.name = "Paper.ToolShadow";
            Place(shadow, x, y + 6, size, size); ReviewPlate(shadow, shadow.GetComponent<Image>().color, size * .30f); shadow.GetComponent<Image>().raycastTarget = false;
            var ring = Panel(parent, PaperAccent); ring.name = "Paper.ToolRing";
            Place(ring, x, y, size, size); ReviewPlate(ring, PaperAccent, size * .30f); ring.GetComponent<Image>().raycastTarget = false;
            var face = Panel(parent, PaperSurface); face.name = "Paper.ToolFace";
            Place(face, x + 3, y + 3, size - 6, size - 6); ReviewPlate(face, PaperSurface, size * .30f - 3); face.GetComponent<Image>().raycastTarget = false;
            return face;
        }

        private static Color PaperGameToolInk { get { return PaperAccent; } }

        // Caption under a tool button: bold, ink. width = the button size.
        private Text PaperGameToolCaption(Transform parent, string text, float x, float y, float width)
        {
            var caption = ReviewText(parent, text, x - 16, y, width + 32, 30, 24, PaperText, true);
            caption.alignment = TextAnchor.UpperCenter; caption.raycastTarget = false;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            return caption;
        }
    }
}
