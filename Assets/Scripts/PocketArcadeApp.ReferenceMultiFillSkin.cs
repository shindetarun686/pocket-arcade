using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Multi-Color Fill extras on top of the shared paper screen (header, Hint, cream tiles come from the shared
    // Block Fill code): leather board with stitching, tile rims and lips, striped lines, darker start discs.
    // ShowReferenceFill (PocketArcadeApp.ReferenceBlockFill.cs) calls MultiFillSkin only behind `if (multi)`.
    // Also the PtrMf* pieces that Pointers uses (line-icon header buttons, header texts, Hint button).
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color MultiFillRim = new Color32(237, 227, 206, 255);
        private static readonly Color MultiFillLip = new Color32(46, 12, 26, 235);

        // Flat page: hides the decorative backdrop of the old theme and recolours the page background.
        private void PtrMfPlainPage(RectTransform page, Color color, bool recolourBackground)
        {
            if (page == null) return;
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) backdrop.gameObject.SetActive(false);
            if (!recolourBackground || page.parent == null) return;
            int index = page.GetSiblingIndex() - 1;
            if (index < 0) return;
            var bg = page.parent.GetChild(index).GetComponent<Image>();
            if (bg != null) bg.color = color;
        }

        // Turns a ReviewCircle button (octagon + glyph) into a bare line icon. Name, action and interactable
        // state of the button are untouched; the icon greys when the button is not interactable.
        private void PtrMfRestyleCircle(Button button, string icon)
        {
            if (button == null) return;
            var old = button.GetComponent<ReferenceCircleState>();
            if (old != null) old.enabled = false;
            var shadow = button.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;
            var image = button.image;
            if (image != null) { image.sprite = null; image.color = new Color(1, 1, 1, 0); }
            var kids = new List<Transform>();
            foreach (Transform child in button.transform) kids.Add(child);
            foreach (var child in kids) child.gameObject.SetActive(false);
            float box = button.GetComponent<RectTransform>().sizeDelta.x;
            const float size = 48;
            var glyph = PaperIcon(button.transform, icon, (box - size) / 2, (box - size) / 2, size, PaperText);
            var grey = PaperText; grey.a = .3f;
            button.gameObject.AddComponent<PtrMfIconState>().Bind(button, glyph, PaperText, grey);
        }

        // Header of Paper game screens: tier in muted body text over a bold "Level N". Hides the old pill
        // and plate (Shell.* objects of ShellLevelHeader) and keeps their strings.
        private void PtrMfHeaderTexts(RectTransform page, string tierName, string levelValue)
        {
            string english = string.IsNullOrEmpty(tierName) ? "" : char.ToUpperInvariant(tierName[0]) + tierName.Substring(1).ToLowerInvariant();
            PaperGameStatPlate(page, 210, 112, 300, 100);
            var tier = ReviewText(page, PaperT(english, (tierName ?? "").ToUpperInvariant()), 160, 122, 400, 34, 24, PaperText2, false);
            tier.name = "Paper.Tier"; tier.alignment = TextAnchor.MiddleCenter; tier.raycastTarget = false;
            var level = ReviewText(page, levelValue, 160, 146, 400, 62, 48, PaperText);
            level.name = "Paper.Level"; level.alignment = TextAnchor.MiddleCenter; level.raycastTarget = false;
        }

        // Hint button as a bold paper tool (face, accent ring, tinted bulb, caption). The
        // ShellPowerButton keeps working: its Circle / Icon are replaced by invisible stand-ins so SetActive
        // cannot recolour the plate; a disabled button simply fades.
        private void PtrMfHintSkin(ShellPowerButton hint, float size, bool countBadge)
        {
            if (hint == null || hint.Button == null) return;
            var rect = hint.Button.GetComponent<RectTransform>();
            var stand = new GameObject("Hint.State", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            stand.transform.SetParent(hint.Button.transform, false); stand.enabled = false; stand.raycastTarget = false;
            hint.Circle = stand;
            if (hint.Icon != null) hint.Icon.enabled = false;
            if (hint.Frame != null) hint.Frame.gameObject.SetActive(false);
            var shadow = hint.Button.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;
            // The button itself becomes transparent; the bold paper face goes behind the badge (first siblings).
            var buttonImage = hint.Button.image;
            if (buttonImage != null) { buttonImage.sprite = null; buttonImage.color = Color.clear; }
            int before = rect.childCount;
            PaperGameToolFace(rect, 0, 0, size);
            for (int i = 0; i < 3; i++) rect.GetChild(before + i).SetSiblingIndex(i);
            var bulb = PaperIcon(rect, "Hint", size * .27f, size * .27f, size * .46f, PaperGameToolInk);
            bulb.name = "Hint.Bulb"; bulb.transform.SetSiblingIndex(3);
            var caption = PaperGameToolCaption(rect, PaperT("Hint", "Hint"), 0, size + 8, size);
            caption.name = "Hint.Caption"; caption.transform.SetSiblingIndex(4);
            if (countBadge && hint.Badge != null)
            {
                var disc = hint.Badge.GetComponent<Image>();
                if (disc != null) disc.color = PaperAccent;
                if (hint.Badge.childCount > 0) { var ring = hint.Badge.GetChild(0).GetComponent<Image>(); if (ring != null) ring.color = new Color(0, 0, 0, 0); }
                if (hint.BadgeText != null) hint.BadgeText.color = PaperOnAccent;
            }
            var group = hint.Button.gameObject.AddComponent<CanvasGroup>();
            hint.Button.gameObject.AddComponent<PtrMfFade>().Bind(hint.Button, group);
        }

        // ---- Multi-Color Fill only ----------------------------------------------------------------------

        // Called once the tiles, lines and start discs exist and before the first refresh.
        private void MultiFillSkin(RectTransform page, RectTransform area, RectTransform tileLayer, RectTransform lineLayer, RectTransform discLayer,
            FillLineGraphic[] lines, Image[] tiles, Func<int, FillColors> colors, int lineCount, float pitch, float tileSize, float k,
            string game, float bx, float by, float boardW, float boardH)
        {
            // The shared (Block Fill) steel-blue frame is replaced by the leather board below.
            foreach (var frame in new[] { "Fill.FrameShadow", "Fill.FrameOutline", "Fill.FrameRim", "Fill.Frame" })
            {
                var old = page.Find(frame);
                if (old != null) old.gameObject.SetActive(false);
            }

            // Fit the board between the page margins: scale the whole board (input is mapped in its own
            // local space, so taps still land on the same cells).
            float s = Mathf.Min(1f, 616f / Mathf.Max(1f, boardW));
            area.localScale = new Vector3(s, s, 1);
            area.anchoredPosition = new Vector2(bx + boardW * (1 - s) / 2, -(by + boardH * (1 - s) / 2));
            float sw = boardW * s, sh = boardH * s, pad = 28;
            float lx = bx + boardW * (1 - s) / 2 - pad, ly = by + boardH * (1 - s) / 2 - pad, lw = sw + 2 * pad, lh = sh + 2 * pad;

            // Leather board: soft shadow, dark edge, burgundy hide, stitching. Inserted right under the board.
            var drop = Panel(page, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); drop.name = game + ".LeatherShadow";
            Place(drop, lx, ly + 8, lw, lh); ReviewPlate(drop, drop.GetComponent<Image>().color, 38); drop.GetComponent<Image>().raycastTarget = false;
            var edge = Panel(page, new Color32(42, 11, 22, 255)); edge.name = game + ".LeatherEdge";
            Place(edge, lx, ly, lw, lh); ReviewPlate(edge, new Color32(42, 11, 22, 255), 38); edge.GetComponent<Image>().raycastTarget = false;
            var hide = Panel(page, new Color32(105, 24, 52, 255)); hide.name = game + ".Leather";
            Place(hide, lx + 2, ly + 2, lw - 4, lh - 4); ReviewPlate(hide, new Color32(105, 24, 52, 255), 36); hide.GetComponent<Image>().raycastTarget = false;
            var stitch = new GameObject(game + ".Stitching", typeof(RectTransform), typeof(CanvasRenderer), typeof(MultiFillStitchGraphic)).GetComponent<MultiFillStitchGraphic>();
            stitch.transform.SetParent(hide, false); Stretch(stitch.rectTransform);
            stitch.raycastTarget = false; stitch.color = new Color32(214, 168, 140, 190); stitch.Inset = 14; stitch.Radius = 26;
            int at = area.GetSiblingIndex();
            drop.SetSiblingIndex(at); edge.SetSiblingIndex(at + 1); hide.SetSiblingIndex(at + 2);

            // Tiles: a darker lip below and a cream rim around the (tinted) face.
            var faces = new List<RectTransform>();
            foreach (Transform child in tileLayer) if (child.name.StartsWith(game + ".Cell.")) faces.Add((RectTransform)child);
            foreach (var face in faces)
            {
                float fx = face.anchoredPosition.x, fy = -face.anchoredPosition.y;
                var rim = Panel(tileLayer, MultiFillRim); rim.name = game + ".Rim";
                Place(rim, fx - 3 * k, fy - 3 * k, tileSize + 6 * k, tileSize + 6 * k); ReviewPlate(rim, MultiFillRim, 16 * k);
                rim.GetComponent<Image>().raycastTarget = false;
                rim.SetSiblingIndex(face.GetSiblingIndex());
            }
            var lips = new List<Image>();
            foreach (Transform child in tileLayer) if (child.name.StartsWith(game + ".Lip.")) lips.Add(child.GetComponent<Image>());
            foreach (var lip in lips) if (lip != null) lip.color = MultiFillLip;

            // Lines: soft shadow plus a lighter centre stripe that follows the line (FillLineGraphic.Echo).
            var stripeLayer = new GameObject(game + ".Stripes", typeof(RectTransform)).GetComponent<RectTransform>();
            stripeLayer.SetParent(area, false); TopLeft(stripeLayer, boardW, boardH);
            stripeLayer.SetSiblingIndex(discLayer.GetSiblingIndex());
            for (int l = 0; l < lineCount && l < lines.Length; l++)
            {
                if (lines[l] == null) continue;
                var shadow = lines[l].gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, .3f); shadow.effectDistance = new Vector2(0, -4 * k); shadow.useGraphicAlpha = false;
                var stripe = FillLine(stripeLayer, game + ".Stripe." + l, boardW, boardH, 45 * k * .3f, Color.Lerp(colors(l).Line, Color.white, .45f));
                lines[l].Echo = stripe;
            }

            // Start discs: darker disc inside the white rim (the shared white centre dot is kept).
            var glows = new List<GameObject>();
            foreach (Transform child in discLayer) if (child.name == "Grape.Glow") glows.Add(child.gameObject);
            foreach (var glow in glows) glow.SetActive(false);
            for (int l = 0; l < lineCount; l++)
            {
                var start = discLayer.Find(game + ".Start." + l);
                if (start == null) continue;
                var disc = start.GetComponent<Image>();
                if (disc != null) disc.color = colors(l).Dark;
            }
        }
    }

    // Greys a line icon while its button is not interactable.
    public sealed class PtrMfIconState : MonoBehaviour
    {
        private Button _button;
        private Image _icon;
        private Color _on, _off;
        private int _last = -1;

        public void Bind(Button button, Image icon, Color on, Color off)
        {
            _button = button; _icon = icon; _on = on; _off = off; Apply();
        }

        private void LateUpdate() { Apply(); }

        private void Apply()
        {
            if (_button == null || _icon == null) return;
            int state = _button.IsInteractable() ? 1 : 0;
            if (state == _last) return;
            _last = state;
            _icon.color = state == 1 ? _on : _off;
        }
    }

    // Fades a control while it is not interactable.
    public sealed class PtrMfFade : MonoBehaviour
    {
        private Button _button;
        private CanvasGroup _group;

        public void Bind(Button button, CanvasGroup group) { _button = button; _group = group; Apply(); }

        private void LateUpdate() { Apply(); }

        private void Apply()
        {
            if (_button == null || _group == null) return;
            float wanted = _button.IsInteractable() ? 1f : .45f;
            if (!Mathf.Approximately(_group.alpha, wanted)) _group.alpha = wanted;
        }
    }

    // Dashed stitching just inside a rounded rectangle (one mesh).
    public sealed class MultiFillStitchGraphic : MaskableGraphic
    {
        public float Inset = 14, Radius = 26, Dash = 14, Gap = 9, Width = 3;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float w = r.width - 2 * Inset, h = r.height - 2 * Inset, rad = Mathf.Min(Radius, Mathf.Min(w, h) * .5f);
            if (w <= 0 || h <= 0) return;
            float straightX = w - 2 * rad, straightY = h - 2 * rad, arc = Mathf.PI * .5f * rad;
            float total = 2 * straightX + 2 * straightY + 4 * arc, step = Dash + Gap;
            Vector2 min = new Vector2(r.xMin + Inset, r.yMin + Inset);
            for (float d = 0; d < total; d += step)
            {
                float end = Mathf.Min(d + Dash, total);
                int pieces = 4;
                Vector2 previous = PointAt(d, min, w, h, rad, straightX, straightY, arc);
                for (int i = 1; i <= pieces; i++)
                {
                    Vector2 next = PointAt(Mathf.Lerp(d, end, i / (float)pieces), min, w, h, rad, straightX, straightY, arc);
                    Vector2 along = next - previous;
                    if (along.sqrMagnitude > .0001f)
                    {
                        Vector2 n = new Vector2(-along.y, along.x).normalized * (Width * .5f);
                        int at = vh.currentVertCount;
                        vh.AddVert(previous + n, color, Vector2.zero); vh.AddVert(next + n, color, Vector2.zero);
                        vh.AddVert(next - n, color, Vector2.zero); vh.AddVert(previous - n, color, Vector2.zero);
                        vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
                    }
                    previous = next;
                }
            }
        }

        // Clockwise from the top-left end of the top edge (y up in rect space).
        private static Vector2 PointAt(float d, Vector2 min, float w, float h, float rad, float sx, float sy, float arc)
        {
            float maxX = min.x + w, maxY = min.y + h;
            if (d < sx) return new Vector2(min.x + rad + d, maxY);
            d -= sx;
            if (d < arc) { float a = d / Mathf.Max(.0001f, rad); return new Vector2(maxX - rad + Mathf.Sin(a) * rad, maxY - rad + Mathf.Cos(a) * rad); }
            d -= arc;
            if (d < sy) return new Vector2(maxX, maxY - rad - d);
            d -= sy;
            if (d < arc) { float a = d / Mathf.Max(.0001f, rad); return new Vector2(maxX - rad + Mathf.Cos(a) * rad, min.y + rad - Mathf.Sin(a) * rad); }
            d -= arc;
            if (d < sx) return new Vector2(maxX - rad - d, min.y);
            d -= sx;
            if (d < arc) { float a = d / Mathf.Max(.0001f, rad); return new Vector2(min.x + rad - Mathf.Sin(a) * rad, min.y + rad - Mathf.Cos(a) * rad); }
            d -= arc;
            if (d < sy) return new Vector2(min.x, min.y + rad + d);
            d -= sy;
            float b = d / Mathf.Max(.0001f, rad);
            return new Vector2(min.x + rad - Mathf.Cos(b) * rad, maxY - rad + Mathf.Sin(b) * rad);
        }
    }
}
