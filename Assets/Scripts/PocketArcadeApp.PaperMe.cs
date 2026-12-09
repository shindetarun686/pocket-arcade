using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shared drawing pieces for Settings, My Profile and My Vineyard in the paper look.
    // Presentation only. Reference coordinates are 720 wide (mock-up px x 2).
    public sealed partial class PocketArcadeApp
    {
        // "SAVE" -> "Save"; text that already has lower-case letters is left alone.
        private static string PaperMeSentence(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            for (int i = 0; i < value.Length; i++)
                if (char.IsLetter(value[i]) && char.IsLower(value[i])) return value;
            return char.ToUpperInvariant(value[0]) + value.Substring(1).ToLowerInvariant();
        }

        // "games played" -> "Games played".
        private static string PaperMeCap(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }

        // Text that shrinks to fit its box. slab = the title face (bold style of the app), otherwise body face.
        private Text PaperMeLabel(Transform parent, string value, float x, float y, float w, float h, int size, Color tint, TextAnchor anchor, bool slab = false)
        {
            var label = ReviewText(parent, value, x, y, w, h, size, tint, slab);
            label.alignment = anchor; label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = Mathf.Min(16, size); label.resizeTextMaxSize = size;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        // Plain paper page, back arrow and slab title. No band.
        private void PaperMeHeader(RectTransform page, string title, string backName, Action back)
        {
            var bg = Panel(page, PaperPage); bg.name = "Paper.Page";
            Place(bg, 0, 0, 720, ReviewHeight); bg.GetComponent<Image>().raycastTarget = false;
            var button = ReviewButton(page, backName, "", Color.clear, back, 8, 88, 88, 80);
            PaperIcon(button.transform, "PaperBack", 22, 18, 44, PaperText2);
            var heading = PaperMeLabel(page, title, 104, 88, 560, 80, 40, PaperText, TextAnchor.MiddleLeft, true);
            heading.name = "TopBar.Title";
        }

        // Two text tabs with a burgundy underline under the active one and a hairline under the row.
        private void PaperMeTabs(Transform parent, float y, int active, string first, string second, string name, Action<int> choose)
        {
            PaperLine(parent, 0, y + 70, 720, 2);
            float x = 32;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                bool on = i == active;
                var label = ReviewText(parent, Loc.T(i == 0 ? first : second), x, y, 400, 70, 28, on ? PaperText : PaperText3, false);
                label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                float w = Mathf.Max(label.preferredWidth, 80);
                Place(label.rectTransform, x, y, w + 4, 70);
                if (on)
                {
                    var bar = Panel(parent, PaperAccent); bar.name = name + "Underline";
                    Place(bar, x, y + 68, w, 4); bar.GetComponent<Image>().raycastTarget = false;
                }
                ReviewButton(parent, name + i, "", Color.clear, () => choose(index), x - 16, y, w + 32, 72);
                x += w + 48;
            }
        }

        // Thin slider: hairline rail, burgundy fill, ring handle. Same Slider behaviour as before.
        private Slider PaperMeSlider(Transform parent, string name, float x, float y, float w, float min, float max, float value,
            bool whole, Action<float> change)
        {
            const float height = 56, rail = 8, inset = 28, touch = 80;
            var host = Panel(parent, Color.clear); host.name = name;
            Place(host, x, y, w, height);
            var track = Panel(host, PaperHair2); track.name = "Background";
            Place(track, inset, (height - rail) / 2, w - inset * 2, rail); ReviewPlate(track, PaperHair2, rail / 2);
            track.GetComponent<Image>().raycastTarget = false;
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(host, false); Place(fillArea, inset, (height - rail) / 2, w - inset * 2, rail);
            var fill = Panel(fillArea, PaperAccent); fill.name = "Fill"; Stretch(fill); ReviewPlate(fill, PaperAccent, rail / 2);
            fill.GetComponent<Image>().raycastTarget = false;
            var area = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(host, false); Stretch(area);
            area.offsetMin = new Vector2(inset, 0); area.offsetMax = new Vector2(-inset, 0);
            var handle = Panel(area, Color.clear); handle.name = "Handle";
            handle.GetComponent<Image>().raycastTarget = false;
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(touch, 0);
            PaperDisc(handle, (touch - 44) / 2, 6, 44, PaperAccent);
            PaperDisc(handle, (touch - 44) / 2 + 4, 10, 36, PaperSurface);
            var slider = host.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill; slider.handleRect = handle;
            slider.minValue = min; slider.maxValue = max; slider.wholeNumbers = whole;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => change(v));
            return slider;
        }

        // Burgundy outlined button with a line icon and a label, both centred together.
        private Button PaperMeOutlineButton(Transform parent, string name, string label, string icon, float x, float y, float w, float h, Action action)
        {
            var accent = PaperAccent;
            var line = new Color(accent.r, accent.g, accent.b, .45f);
            var edge = Panel(parent, line); edge.name = name + ".Edge";
            Place(edge, x, y, w, h); ReviewPlate(edge, line, 20); edge.GetComponent<Image>().raycastTarget = false;
            var button = ReviewButton(parent, name, "", PaperPage, action, x + 2, y + 2, w - 4, h - 4);
            ReviewPlate(button.GetComponent<RectTransform>(), PaperPage, 18);
            var old = button.GetComponentInChildren<Text>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            var caption = ReviewText(button.transform, label, 0, 0, 400, h - 4, 30, accent, false);
            caption.alignment = TextAnchor.MiddleLeft; caption.raycastTarget = false;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            float textWidth = caption.preferredWidth, total = 36 + 16 + textWidth, start = (w - 4 - total) / 2;
            Place(caption.rectTransform, start + 52, 0, textWidth + 4, h - 4);
            PaperIcon(button.transform, icon, start, (h - 4 - 36) / 2, 36, accent);
            return button;
        }

        // Selected-state ring: a burgundy plate with the surface colour inset by "width" on top.
        private static void PaperMeRing(Transform parent, float x, float y, float w, float h, float radius, float width, Color inside)
        {
            var ring = Panel(parent, PaperAccent); ring.name = "Paper.Ring";
            Place(ring, x, y, w, h); ReviewPlate(ring, PaperAccent, radius); ring.GetComponent<Image>().raycastTarget = false;
            var core = Panel(ring, inside); core.name = "Paper.Ring.Core";
            Place(core, width, width, w - width * 2, h - width * 2); ReviewPlate(core, inside, Mathf.Max(4, radius - width));
            core.GetComponent<Image>().raycastTarget = false;
        }
    }
}
