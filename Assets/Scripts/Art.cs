using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Procedural HD art. Every sprite is generated at runtime in white/grey so
    // UI tint colours keep working, with lighting baked in for a 3D look.
    public static class Art
    {
        private static Sprite _bevel, _sphere, _gradient, _glow, _vignette;
        private static readonly Dictionary<string, Texture2D> Posters = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> ReferencePosters = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> ReferenceIcons = new Dictionary<string, Sprite>();
        private static Font _title, _body, _referenceMenu, _brother, _tileNumber, _keypadNumber, _noteNumber, _badgeNumber;

        // Fonts (UIReview/parity-20261126/fonts.md). The original UI draws almost every text with the
        // TextMeshPro asset "CocogooseNarrow-Regular SDF", which ships only as an SDF atlas; the
        // *-SDFTrace fonts are outlines traced from that atlas. -Title / -Body are the same outlines at
        // 0.88x / 0.82x with Lilita One / Baloo 2 vertical metrics, so screens sized for those stand-ins
        // keep their footprint; the plain trace carries Brother 1816 metrics for the same reason. The old
        // stand-ins stay as load fallbacks. Cyrillic falls back to a trace of the original Noto Sans Black
        // atlas, CJK to the Loc* subsets (see each font's .meta).
        public static Font TitleFont { get { return LoadFont(ref _title, "Fonts/CocogooseNarrow-Regular-SDFTrace-Title", "Fonts/LilitaOne"); } }
        public static Font BodyFont { get { return LoadFont(ref _body, "Fonts/CocogooseNarrow-Regular-SDFTrace-Body", "Fonts/Baloo2"); } }
        // Original menu / reference-screen typeface (game names, setup, settings, level header, buttons).
        public static Font ReferenceMenuFont { get { return LoadFont(ref _referenceMenu, "Fonts/CocogooseNarrow-Regular-SDFTrace", "Fonts/ReferenceMenu"); } }
        // Brother 1816 Black, byte-identical to the packaged original; the original uses it only on a few
        // leftover texts (Sudoku "Save me!"/"Home", house-ad button), not on the menu.
        public static Font Brother1816Font { get { return LoadFont(ref _brother, "Fonts/ReferenceMenu", null); } }
        // Original numeric TMP assets (digits and '+' only; other characters fall back to the Cocogoose trace).
        // FigtreeMedium-Regular_Numbers+ SDF: Sudoku cell digits, Cross Sums and Matching Numbers cells.
        public static Font TileNumberFont { get { return LoadFont(ref _tileNumber, "Fonts/FigtreeMedium-Regular_Numbers-SDFTrace", null); } }
        // Figtree-Regular_Numbers+ SDF: Sudoku number keypad.
        public static Font KeypadNumberFont { get { return LoadFont(ref _keypadNumber, "Fonts/Figtree-Regular_Numbers-SDFTrace", null); } }
        // Figtree-Bold_Numbers+ SDF: Sudoku pencil-mark notes.
        public static Font NoteNumberFont { get { return LoadFont(ref _noteNumber, "Fonts/Figtree-Bold_Numbers-SDFTrace", null); } }
        // FigtreeExtraBold-Regular_Numbers+ SDF: power-up count / price badges ("3", "+6", "125").
        public static Font BadgeNumberFont { get { return LoadFont(ref _badgeNumber, "Fonts/FigtreeExtraBold-Regular_Numbers-SDFTrace", null); } }

        private static Font LoadFont(ref Font cache, string path, string fallbackPath)
        {
            if (cache == null) cache = Resources.Load<Font>(path);
            if (cache == null && fallbackPath != null) cache = Resources.Load<Font>(fallbackPath);
            return cache;
        }

        // Verified packaged visual references; provenance and hashes live in UIReview.
        // The old independently drawn poster collection stays available as fallback.
        public static bool HasReferenceArtwork { get { return ReferencePoster("99_WATERSORT") != null; } }

        public static Sprite ReferenceIcon(string name)
        {
            Sprite icon;
            if (!ReferenceIcons.TryGetValue(name, out icon))
            {
                var texture = Resources.Load<Texture2D>("ReferenceUI/" + name);
                icon = texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                ReferenceIcons[name] = icon;
            }
            return icon;
        }

        public static Texture2D ReferencePoster(string id)
        {
            Texture2D texture;
            if (!ReferencePosters.TryGetValue(id, out texture))
            {
                texture = Resources.Load<Texture2D>("ReferencePosters/" + id);
                ReferencePosters[id] = texture;
            }
            return texture;
        }

        public static Texture2D Poster(string id)
        {
            var reference = ReferencePoster(id);
            if (reference != null) return reference;
            Texture2D texture;
            if (!Posters.TryGetValue(id, out texture)) { texture = Resources.Load<Texture2D>("Posters/" + id); Posters[id] = texture; }
            return texture;
        }

        private static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        // Rounded tile with a lit top, soft inner highlight and a darker lower
        // bevel. 9-sliced so it scales to any tile, button or board.
        public static Sprite Bevel
        {
            get
            {
                if (_bevel != null) return _bevel;
                const int size = 128, radius = 34;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "HD bevel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cut = radius * .7f;
                    float alpha = Grape.ChamferAlpha(x, y, size, cut);
                    // Distance inward from the chamfered edge.
                    float ex = Mathf.Min(x, size - 1 - x), ey = Mathf.Min(y, size - 1 - y);
                    float inset = Mathf.Max(0, Mathf.Min(Mathf.Min(ex, ey), (ex + ey - cut) * .7071f));
                    float v = y / (float)(size - 1); // 0 bottom, 1 top
                    float shade = Mathf.Lerp(.86f, 1f, v);
                    // Lower bevel lip and top rim light.
                    if (v < .5f) shade -= .14f * (1 - Smooth(0, 9, inset)) * (1 - v * 2);
                    else shade += .1f * (1 - Smooth(0, 7, inset)) * (v * 2 - 1);
                    shade = Mathf.Clamp01(shade);
                    byte c = (byte)(255 * shade);
                    pixels[y * size + x] = new Color32(c, c, c, (byte)(255 * alpha));
                }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                _bevel = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return _bevel;
            }
        }

        // Glossy marble: radial lighting from the upper left with a specular spot.
        public static Sprite Sphere
        {
            get
            {
                if (_sphere != null) return _sphere;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "HD sphere", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                var light = new Vector2(.36f, .68f);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + .5f) / size, (y + .5f) / size);
                    float r = (p - new Vector2(.5f, .5f)).magnitude / .5f;
                    float alpha = Mathf.Clamp01((1 - r) * size * .5f);
                    float diffuse = 1 - Mathf.Clamp01((p - light).magnitude / .9f) * .55f;
                    float rim = Smooth(.78f, 1f, r) * .18f;
                    float shade = Mathf.Clamp01(diffuse - rim);
                    float spec = Mathf.Pow(Mathf.Clamp01(1 - (p - new Vector2(.34f, .72f)).magnitude / .16f), 2.2f) * .9f;
                    float value = Mathf.Clamp01(shade + spec * (1 - shade));
                    byte c = (byte)(255 * value);
                    pixels[y * size + x] = new Color32(c, c, c, (byte)(255 * alpha));
                }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                _sphere = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
                return _sphere;
            }
        }

        // Vertical page gradient (lighter top) for screen backgrounds.
        public static Sprite Gradient
        {
            get
            {
                if (_gradient != null) return _gradient;
                const int h = 256;
                var texture = new Texture2D(4, h, TextureFormat.RGBA32, false) { name = "HD page gradient", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[4 * h];
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    byte c = (byte)(255 * Mathf.Lerp(.62f, 1f, Smooth(0, 1, v)));
                    for (int x = 0; x < 4; x++) pixels[y * 4 + x] = new Color32(c, c, c, 255);
                }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                _gradient = Sprite.Create(texture, new Rect(0, 0, 4, h), new Vector2(.5f, .5f), 100);
                return _gradient;
            }
        }

        private static Sprite _fadeDown;
        // White with alpha 1 at the top easing to 0 at the bottom (title scrims).
        public static Sprite FadeDown
        {
            get
            {
                if (_fadeDown != null) return _fadeDown;
                const int h = 128;
                var texture = new Texture2D(4, h, TextureFormat.RGBA32, false) { name = "HD fade", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[4 * h];
                for (int y = 0; y < h; y++)
                {
                    float a = Mathf.Pow(y / (float)(h - 1), 1.6f);
                    for (int x = 0; x < 4; x++) pixels[y * 4 + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                _fadeDown = Sprite.Create(texture, new Rect(0, 0, 4, h), new Vector2(.5f, .5f), 100);
                return _fadeDown;
            }
        }

        // Soft radial glow used behind boards and for sparkles.
        public static Sprite Glow
        {
            get
            {
                if (_glow != null) return _glow;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "HD glow", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f).magnitude / .5f;
                    float a = Mathf.Pow(Mathf.Clamp01(1 - r), 2.2f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                _glow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
                return _glow;
            }
        }

        // Burst of little stars and dots that fly out and fade (matches, wins).
        public static void Sparkle(RectTransform parent, Vector2 centerTopLeft, Color tint, int count = 12, float spread = 160)
        {
            if (parent == null) return;
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Sparkle", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var image = go.GetComponent<Image>(); image.raycastTarget = false;
                image.sprite = i % 3 == 0 ? Glow : Sphere;
                image.color = i % 2 == 0 ? Color.white : tint;
                var rect = go.GetComponent<RectTransform>();
                float size = 10 + (float)random.NextDouble() * 18;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(centerTopLeft.x, -centerTopLeft.y); rect.sizeDelta = new Vector2(size, size);
                float angle = (float)(random.NextDouble() * Mathf.PI * 2), distance = spread * (.5f + (float)random.NextDouble() * .7f);
                UiMotion.Exit(go.GetComponent<RectTransform>(), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance, .45f + (float)random.NextDouble() * .25f);
            }
        }
    }

    // "Grape" reskin tokens (reskin/style-guide.md): shared colours and chamfered shapes.
    public static class Grape
    {
        public static readonly Color DayPage = C(0xF1ECFA), DaySurface = C(0xFFFFFF), DayInk = C(0x221535), DayMuted = C(0x5C4C75);
        public static readonly Color DayPrimary = C(0x6B2FB3), DayDanger = C(0xB02A55), DayInfo = C(0x1F5FA8), Reward = C(0xFFC23D);
        public static readonly Color NightPage = C(0x150E22), NightSurface = C(0x251A3A), NightSurfaceHi = C(0x372955), NightInk = C(0xF3EEFC);
        public static readonly Color NightMuted = C(0xBCAED6), NightPrimary = C(0xBE9BFF), NightDanger = C(0xFF93B4), NightInfo = C(0x8FC4FF), NightReward = C(0xFFCE5C);
        // Button fills that carry white text and stay visible on light and dark pages, with their drop-shadow lips.
        public static readonly Color PrimaryMid = C(0x8A4FD6), DangerMid = C(0xC93B68), InfoMid = C(0x3A74C4);
        public static readonly Color PrimaryLip = C(0x52288F), DangerLip = C(0x86203F), InfoLip = C(0x244D87);

        public static Color C(int rgb, int alpha = 255)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)alpha);
        }

        // Anti-aliased coverage of pixel (x, y) in a square whose corners are cut at 45 degrees.
        public static float ChamferAlpha(int x, int y, int size, float cut)
        {
            float ex = Mathf.Min(x + .5f, size - x - .5f), ey = Mathf.Min(y + .5f, size - y - .5f);
            return Mathf.Clamp01((ex + ey - cut) * .7071f + .5f);
        }

        private static Sprite _octagon;
        // Octagon for round buttons and knobs. Game pieces that are round by rule keep their discs.
        public static Sprite Octagon
        {
            get
            {
                if (_octagon != null) return _octagon;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Grape octagon", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * ChamferAlpha(x, y, size, size * .29f)));
                texture.SetPixels32(pixels); texture.Apply(false, true);
                return _octagon = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
            }
        }
    }
}
