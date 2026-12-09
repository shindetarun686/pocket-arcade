using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Presentation helpers for the paper-style puzzle screens (Shikaku, Minesweeper, Number Slide, Sliding Puzzle):
    // wooden frame, header buttons and figure plates, bold tool buttons, line icons drawn once in code.
    // Everything here only draws; nothing reads or changes game state. Reference coordinates are 720 wide.
    public sealed partial class PocketArcadeApp
    {
        private static Color PzWoodRim { get { return new Color32(0xD9, 0xBF, 0x92, 255); } }
        private static Color PzWoodRimDark { get { return new Color32(0xB4, 0x98, 0x68, 255); } }
        private static Color PzWoodRecess { get { return new Color32(0xA3, 0x8E, 0x69, 255); } }

        // "MEDIUM" -> "Medium", "EXTRA HARD" -> "Extra hard".
        private static string PzTitleCase(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Substring(0, 1).ToUpperInvariant() + value.Substring(1).ToLowerInvariant();
        }

        // The old backdrop pattern and glow of the dark theme do not belong on the paper page.
        private void PzClearBackdrop(RectTransform page)
        {
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) { backdrop.gameObject.SetActive(false); Destroy(backdrop.gameObject); }
            _grapeDarkPage = false;
        }

        private Button PzHeaderBack(RectTransform page, string name, Action action)
        {
            return PaperGameIconButton(page, name, "PaperBack", 8, 64, 96, 48, PaperText, action);
        }

        private Button PzHeaderRestart(RectTransform page, string name, Action action)
        {
            return PaperGameIconButton(page, name, "PaperReset", 616, 64, 96, 48, PaperText, action);
        }

        // Two figures on paper plates, centred between the header buttons. Returns {left value, right value}.
        private Text[] PzFigures(Transform parent, string leftLabel, string leftValue, string rightLabel, string rightValue, float y)
        {
            var texts = new Text[2];
            const float w = 190, h = 90;
            for (int i = 0; i < 2; i++)
            {
                var card = PaperGameStatPlate(parent, i == 0 ? 160 : 370, y, w, h);
                var label = ReviewText(card, i == 0 ? leftLabel : rightLabel, 6, 8, w - 12, 28, 22, PaperText2, false);
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                float width = label.preferredWidth;
                if (width > w - 16 && width > 0) label.fontSize = Mathf.Max(12, Mathf.FloorToInt(22 * (w - 16) / width));
                texts[i] = ReviewText(card, i == 0 ? leftValue : rightValue, 0, 34, w, 52, 42, PaperText);
                texts[i].alignment = TextAnchor.MiddleCenter; texts[i].raycastTarget = false;
            }
            return texts;
        }

        // Raised wooden frame round a sunken surface. (x, y, w, h) is the outer size; everything ignores input.
        private RectTransform PzFrame(Transform parent, float x, float y, float w, float h, Color rim, Color rimDark, Color recess, float radius, float pad)
        {
            var holder = new GameObject("Pz.Frame", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false); Place(holder, x, y, w, h);
            Func<float, float, float, float, Color, float, RectTransform> plate = (px, py, pw, ph, tint, corner) =>
            {
                var panel = Panel(holder, tint); Place(panel, px, py, pw, ph); ReviewPlate(panel, tint, Mathf.Max(4, corner));
                panel.GetComponent<Image>().raycastTarget = false;
                return panel;
            };
            plate(0, 12, w, h, new Color(.1f, .07f, .1f, ReferenceDarkMode ? 0f : .26f), radius);
            plate(0, 0, w, h, rimDark, radius);
            plate(0, 0, w, h - 6, rim, radius);
            plate(4, 4, w - 8, h - 14, new Color(1, 1, 1, .10f), radius - 3);
            plate(pad, pad, w - 2 * pad, h - 2 * pad - 4, recess, radius - pad + 8);
            return holder;
        }

        // Soft highlight over the upper part of a rounded block (pure decoration, ignores input).
        private static void PzGloss(Transform host, float inset, float heightFraction, float radius, float alpha)
        {
            var gloss = Panel(host, new Color(1, 1, 1, alpha)); gloss.name = "Pz.Gloss";
            gloss.anchorMin = new Vector2(0, 1 - heightFraction); gloss.anchorMax = new Vector2(1, 1);
            gloss.pivot = new Vector2(.5f, .5f);
            gloss.offsetMin = new Vector2(inset, 0); gloss.offsetMax = new Vector2(-inset, -inset);
            ReviewPlate(gloss, new Color(1, 1, 1, alpha), Mathf.Max(4, radius));
            gloss.GetComponent<Image>().raycastTarget = false;
        }

        private static Image PzSpriteIcon(Transform parent, Sprite sprite, float x, float y, float size, Color tint)
        {
            var go = new GameObject("Pz.Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.color = tint; image.raycastTarget = false;
            Place(image.rectTransform, x, y, size, size);
            return image;
        }

        // ---- line icons drawn once (white, tinted by the caller) -----------------------------------------
        private static Sprite _pzFlagSprite, _pzShovelSprite;

        private static Sprite PzLineSprite(string kind)
        {
            if (kind == "flag" && _pzFlagSprite != null) return _pzFlagSprite;
            if (kind == "shovel" && _pzShovelSprite != null) return _pzShovelSprite;
            const int size = 96;
            float[][] lines;
            if (kind == "flag")
                lines = new[]
                {
                    new[] { 30f, 12f, 30f, 84f }, new[] { 30f, 14f, 74f, 30f }, new[] { 74f, 30f, 30f, 50f }, new[] { 20f, 84f, 46f, 84f }
                };
            else
                lines = new[]
                {
                    new[] { 73f, 22f, 58f, 38f }, new[] { 65f, 14f, 81f, 30f },
                    new[] { 66.5f, 46.5f, 22.6f, 73.4f }, new[] { 22.6f, 73.4f, 49.5f, 29.5f }, new[] { 49.5f, 29.5f, 66.5f, 46.5f }
                };
            const float half = 5.2f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + .5f, py = size - (y + .5f), best = 999f;
                    foreach (var line in lines)
                    {
                        float dx = line[2] - line[0], dy = line[3] - line[1];
                        float len2 = dx * dx + dy * dy;
                        float t = len2 <= 0 ? 0 : Mathf.Clamp01(((px - line[0]) * dx + (py - line[1]) * dy) / len2);
                        float cx = line[0] + dx * t - px, cy = line[1] + dy * t - py;
                        best = Mathf.Min(best, Mathf.Sqrt(cx * cx + cy * cy));
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(half - best + .5f)));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            if (kind == "flag") _pzFlagSprite = sprite; else _pzShovelSprite = sprite;
            return sprite;
        }

        // ---- bold tool button (Undo, Hint ...) -----------------------------------------------------------
        // Face, ring, icon, caption and count dot are drawn on a look layer that ignores input; the returned
        // view holds the real transparent Button (same rect, name and action) and, for callers that use
        // SetActive, an invisible probe that records the inactive state so the look can dim with it.
        private ShellPowerButton PzTool(Transform page, string name, string icon, string caption, float x, float y, Action action,
            ShellBadge badge = ShellBadge.None, int count = 0)
        {
            const float size = 104;
            var look = new GameObject(name + ".Look", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            look.SetParent(page, false); Place(look, 0, 0, 720, ReviewHeight);
            var group = look.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            PaperGameToolFace(look, x, y, size);
            PaperIcon(look, icon, x + (size - 52) / 2, y + (size - 52) / 2, 52, PaperGameToolInk);
            if (!string.IsNullOrEmpty(caption)) PaperGameToolCaption(look, Loc.T(caption), x, y + size + 10, size);

            var view = new ShellPowerButton();
            view.Button = ReviewButton(page, name, "", Color.clear, action, x, y, size, size);
            var oldText = view.Button.GetComponentInChildren<Text>();
            if (oldText != null) Destroy(oldText.gameObject);
            var probe = new GameObject("Pz.Probe", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            probe.transform.SetParent(view.Button.transform, false); probe.raycastTarget = false; probe.enabled = false; probe.color = Color.white;
            view.Circle = probe; view.Fill = Color.white; view.CaptionInk = PaperText;
            if (badge == ShellBadge.Count)
            {
                const float d = 42;
                view.Badge = Panel(view.Button.transform, PaperAccent); view.Badge.name = name + ".Badge";
                view.Badge.GetComponent<Image>().sprite = ReviewDisc(); view.Badge.GetComponent<Image>().raycastTarget = false;
                Place(view.Badge, size - d + 12, -12, d, d);
                view.BadgeText = ReviewText(view.Badge, count.ToString(), 0, -1, d, d, 26, PaperOnAccent);
                view.BadgeText.alignment = TextAnchor.MiddleCenter; view.BadgeText.raycastTarget = false;
            }
            look.gameObject.AddComponent<PzToolDim>().Init(view.Button, probe, group);
            return view;
        }

        // Dims the tool's look layer like the old buttons dimmed: inactive (SetActive(false) or not interactable)
        // and the rewarded-ad availability fade on the button.
        private sealed class PzToolDim : MonoBehaviour
        {
            private Button _button;
            private Image _probe;
            private CanvasGroup _group, _buttonGroup;

            public void Init(Button button, Image probe, CanvasGroup group) { _button = button; _probe = probe; _group = group; }

            private void LateUpdate()
            {
                if (_button == null || _group == null) return;
                bool off = !_button.interactable || (_probe != null && _probe.color == ShellInactive);
                float alpha = off ? .45f : 1f;
                if (_buttonGroup == null) _buttonGroup = _button.GetComponent<CanvasGroup>();
                if (_buttonGroup != null) alpha = Mathf.Min(alpha, _buttonGroup.alpha);
                if (!Mathf.Approximately(_group.alpha, alpha)) _group.alpha = alpha;
            }
        }
    }
}
