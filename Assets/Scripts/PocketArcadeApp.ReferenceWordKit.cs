using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Presentation helpers for the paper look of Word Guess, Hangman, Word Finder, Guess The Person, Ball Run and
    // Tower (header plates, tool buttons, cream keys, wood frames). Drawing only: no game logic lives here.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color WordKitGreen = new Color32(92, 168, 138, 255);
        private static readonly Color WordKitGold = new Color32(207, 169, 79, 255);
        private static readonly Color WordKitGrey = new Color32(150, 139, 160, 255);
        private static readonly Color WordKitKeyCream = new Color32(251, 245, 232, 255);
        private static readonly Color WordKitKeyLip = new Color32(214, 199, 168, 255);
        private static readonly Color WordKitWoodRim = new Color32(120, 80, 52, 255);
        private static readonly Color WordKitWoodDark = new Color32(92, 60, 38, 255);

        public sealed class WordKitToolView
        {
            public Button Button;
            public Image Icon;
            public Text Caption, Count;
            public GameObject Dot;
            private Graphic[] _layers; private Color[] _colours;
            public void Capture(Transform parent, int fromChild)
            {
                var list = new List<Graphic>();
                for (int i = fromChild; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    if (child.GetComponent<Button>() != null) continue;
                    foreach (var g in child.GetComponentsInChildren<Graphic>(true)) list.Add(g);
                }
                _layers = list.ToArray(); _colours = new Color[_layers.Length];
                for (int i = 0; i < _layers.Length; i++) _colours[i] = _layers[i].color;
            }
            // Same dimming the old power buttons had: face, icon and caption fade together.
            public void SetActive(bool active)
            {
                if (Button != null) Button.interactable = active;
                if (_layers == null) return;
                for (int i = 0; i < _layers.Length; i++)
                    if (_layers[i] != null) { var c = _colours[i]; c.a *= active ? 1f : .45f; _layers[i].color = c; }
            }
        }

        // Page on the paper colour. ReviewPage adds the old themed sky/pattern for some page names: remove it.
        private RectTransform WordKitPage(Color color, string name)
        {
            var page = ReviewPage(color, name);
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) { backdrop.gameObject.SetActive(false); Destroy(backdrop.gameObject); }
            _grapeDarkPage = ReferenceDarkMode;
            return page;
        }

        // Header: plates with a muted label above a bold figure. Returns the figure texts. The plates are centred
        // on the page; widths[i] is the width of plate i. Back arrow and restart are drawn by the caller.
        private Text[] WordKitHeader(RectTransform page, string[] labels, string[] values, Color[] inks, float[] widths, Text[] labelOut = null, float y = 62, float h = 92)
        {
            const float gap = 12;
            float total = (widths.Length - 1) * gap; foreach (float w in widths) total += w;
            float x = (720 - total) / 2;
            var figures = new Text[widths.Length];
            for (int i = 0; i < widths.Length; i++)
            {
                var plate = PaperGameStatPlate(page, x, y, widths[i], h);
                var label = ReviewText(plate, labels[i], 0, h * .09f, widths[i], h * .3f, Mathf.RoundToInt(h * .24f), PaperText2, false);
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = "WordKit.Label";
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 12; label.resizeTextMaxSize = Mathf.RoundToInt(h * .24f);
                figures[i] = ReviewText(plate, values[i], 0, h * .35f, widths[i], h * .6f, Mathf.RoundToInt(h * .48f), inks[i]);
                figures[i].alignment = TextAnchor.MiddleCenter; figures[i].raycastTarget = false; figures[i].name = "WordKit.Figure";
                if (labelOut != null && i < labelOut.Length) labelOut[i] = label;
                x += widths[i] + gap;
            }
            return figures;
        }

        // Bold tool button (Hint, Shuffle ...): paper face, accent ring, icon, caption, count dot. The real Button is
        // transparent and sits over the face with the same rect. count < 0 shows no dot; video shows the ad badge.
        private WordKitToolView WordKitTool(Transform parent, string name, string icon, string caption, float x, float y, float size,
            Action action, int count = -1, bool video = false)
        {
            var view = new WordKitToolView();
            int before = parent.childCount;
            PaperGameToolFace(parent, x, y, size);
            view.Icon = PaperIcon(parent, icon, x + size * .27f, y + size * .27f, size * .46f, PaperGameToolInk);
            if (!string.IsNullOrEmpty(caption)) view.Caption = PaperGameToolCaption(parent, caption, x, y + size + 8, size);
            if (video)
            {
                float d = 40;
                var ring = Panel(parent, new Color(1, 1, 1, 1)); ring.name = name + ".Video";
                ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
                Place(ring, x + size - d + 8, y - 12, d, d);
                var green = Panel(ring, new Color32(49, 183, 67, 255)); green.GetComponent<Image>().sprite = ReviewDisc(); green.GetComponent<Image>().raycastTarget = false;
                Place(green, 3, 3, d - 6, d - 6);
                var clap = Art.ReferenceIcon("WatchAdIcon");
                if (clap != null)
                {
                    var img = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    img.transform.SetParent(green, false); img.sprite = clap; img.preserveAspect = true; img.raycastTarget = false;
                    Place(img.rectTransform, 7, 7, d - 20, d - 20);
                }
                view.Dot = ring.gameObject;
            }
            else if (count >= 0)
            {
                float d = 40;
                var dot = PaperDisc(parent, x + size - d + 8, y - 12, d, PaperAccent); dot.name = name + ".Badge";
                view.Dot = dot.gameObject;
                view.Count = ReviewText(dot, count.ToString(), 0, -1, d, d, 24, PaperOnAccent);
                view.Count.alignment = TextAnchor.MiddleCenter; view.Count.raycastTarget = false;
            }
            view.Capture(parent, before);
            var button = ReviewButton(parent, name, "", Color.clear, action, x, y, size, size);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) UnityEngine.Object.Destroy(label.gameObject);
            view.Button = button;
            if (video) MarkRewardedButton(button.gameObject);
            return view;
        }

        // Cream key with a lip under it (keyboard keys). Returns the real button; put the letter on it.
        private Button WordKitKey(Transform parent, string name, Color fill, Action action, float x, float y, float w, float h, float radius = 12)
        {
            var lip = Panel(parent, Color.Lerp(fill, Color.black, fill == WordKitKeyCream ? .16f : .24f)); lip.name = name + ".Lip";
            Place(lip, x, y + 5, w, h); ReviewPlate(lip, lip.GetComponent<Image>().color, radius); lip.GetComponent<Image>().raycastTarget = false;
            var button = ReviewButton(parent, name, "", fill, action, x, y, w, h);
            ReviewPlate(button.GetComponent<RectTransform>(), fill, radius);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) UnityEngine.Object.Destroy(label.gameObject);
            return button;
        }

        // Wooden frame around a dark or coloured inside. Returns the inside; everything drawn ignores input.
        private RectTransform WordKitFrame(Transform parent, string name, float x, float y, float w, float h, Color rim, Color inside, float radius, float rimWidth)
        {
            var shadow = Panel(parent, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); shadow.name = name + ".Shadow";
            Place(shadow, x, y + 10, w, h); ReviewPlate(shadow, shadow.GetComponent<Image>().color, radius); shadow.GetComponent<Image>().raycastTarget = false;
            var outer = Panel(parent, Color.Lerp(rim, Color.black, .18f)); outer.name = name;
            Place(outer, x, y, w, h); ReviewPlate(outer, outer.GetComponent<Image>().color, radius); outer.GetComponent<Image>().raycastTarget = false;
            var light = Panel(outer, rim); light.name = name + ".Rim"; light.GetComponent<Image>().raycastTarget = false;
            Place(light, 0, 0, w, h - 5); ReviewPlate(light, rim, radius);
            // Grain: a few darker and lighter bands along the rim.
            for (int i = 0; i < 9; i++)
            {
                float gx = w * (.05f + i * .11f);
                var band = Panel(light, i % 2 == 0 ? new Color(1, 1, 1, .06f) : new Color(0, 0, 0, .07f)); band.GetComponent<Image>().raycastTarget = false;
                Place(band, gx, radius * .5f, 6 + (i % 3) * 3, h - radius - 10);
            }
            var cover = Panel(light, rim); cover.GetComponent<Image>().raycastTarget = false; cover.name = name + ".Cover";
            Place(cover, rimWidth - 1, rimWidth - 1, w - rimWidth * 2 + 2, h - 5 - rimWidth * 2 + 2); ReviewPlate(cover, Color.Lerp(rim, Color.black, .35f), Mathf.Max(6, radius - rimWidth * .5f));
            var inner = Panel(light, inside); inner.name = name + ".Inside"; inner.GetComponent<Image>().raycastTarget = false;
            Place(inner, rimWidth, rimWidth, w - rimWidth * 2, h - 5 - rimWidth * 2); ReviewPlate(inner, inside, Mathf.Max(6, radius - rimWidth * .6f));
            return inner;
        }
    }
}
