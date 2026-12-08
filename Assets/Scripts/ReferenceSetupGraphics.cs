using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // All geometry below is independently drawn uGUI presentation. The source
    // recordings, not a replacement game theme, determine its composition.
    public abstract class ReferenceSetupGraphic : MaskableGraphic
    {
        protected VertexHelper Mesh;
        protected Vector2 P(float x, float y)
        {
            var rect = rectTransform.rect;
            return new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
        }
        protected void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = Mesh.currentVertCount;
            Mesh.AddVert(a, tint, Vector2.zero); Mesh.AddVert(b, tint, Vector2.zero);
            Mesh.AddVert(c, tint, Vector2.zero); Mesh.AddVert(d, tint, Vector2.zero);
            Mesh.AddTriangle(i, i + 1, i + 2); Mesh.AddTriangle(i, i + 2, i + 3);
        }
        protected void Disc(float cx, float cy, float rx, float ry, Color tint, int sides = 64)
        {
            int start = Mesh.currentVertCount; Mesh.AddVert(P(cx, cy), tint, Vector2.zero);
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                Mesh.AddVert(P(cx + Mathf.Cos(angle) * rx, cy + Mathf.Sin(angle) * ry), tint, Vector2.zero);
            }
            for (int i = 1; i <= sides; i++) Mesh.AddTriangle(start, start + i, start + i + 1);
        }
        protected void Triangle(float ax, float ay, float bx, float by, float cx, float cy, Color tint)
        {
            int i = Mesh.currentVertCount;
            Mesh.AddVert(P(ax, ay), tint, Vector2.zero); Mesh.AddVert(P(bx, by), tint, Vector2.zero); Mesh.AddVert(P(cx, cy), tint, Vector2.zero);
            Mesh.AddTriangle(i, i + 1, i + 2);
        }
    }

    public sealed class ReferenceDifficultyFace : ReferenceSetupGraphic
    {
        public float Difficulty;
        public Color Tint = Color.green;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Mesh = vh;
            float horns = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Difficulty - 1));
            if (horns > .001f)
            {
                // White silhouette and dark lobes follow the recorded angry
                // face. Actual bound source layers can replace this fallback.
                Disc(.15f, .83f, .20f, .18f, new Color(1, 1, 1, horns));
                Disc(.85f, .83f, .20f, .18f, new Color(1, 1, 1, horns));
                Disc(.15f, .83f, .105f, .095f, new Color(0, 0, 0, horns));
                Disc(.85f, .83f, .105f, .095f, new Color(0, 0, 0, horns));
            }
            Disc(.5f, .5f, .495f, .495f, Color.white);
            Disc(.5f, .5f, .398f, .398f, Color.black);
            Disc(.5f, .5f, .298f, .298f, Tint);
            Disc(.355f, .52f, .108f, .108f, Color.black);
            Disc(.645f, .52f, .108f, .108f, Color.black);
            if (Difficulty > 0)
            {
                // Flat/angry upper lids, with distinct expressions not just a
                // color-only state. The large text names every level as well.
                float slope = Mathf.Lerp(.02f, .08f, Mathf.Clamp01(Difficulty - 1));
                Quad(P(.23f, .66f), P(.47f, .66f - slope), P(.47f, .56f - slope), P(.23f, .6f), Tint);
                Quad(P(.53f, .66f - slope), P(.77f, .66f), P(.77f, .6f), P(.53f, .56f - slope), Tint);
            }
            Disc(.385f, .565f, .029f, .029f, Color.white);
            Disc(.675f, .565f, .029f, .029f, Color.white);
            if (Difficulty == 0)
            {
                Disc(.5f, .345f, .16f, .115f, Color.black);
                Disc(.5f, .413f, .171f, .10f, Tint);
            }
            else
            {
                Disc(.525f, .325f, .14f, .09f, Color.black);
                Quad(P(.35f, .435f), P(.68f, .435f), P(.65f, .37f), P(.38f, .35f), Tint);
            }
        }
    }

    // The original bound SpriteRenderer rig (GameDifficultySlider/
    // DifficultyEmojiFace, ...ExtraHard, ...UltraHard) reassembled as uGUI
    // images. Values are serialized data read from the APK [D]: sprite sizes,
    // pivots, sorting order and the DifficultyEmojiAnimation* key frames
    // (Hermite keys with their stored slopes; the baked rotation curves are
    // resampled every 0.125 s). The slider value scrubs the clip: stop n is
    // clip time n * 0.5 s (Ultra Hard: 2.0167 s). No original code is included.
    public sealed class ReferenceDifficultyPortrait : MonoBehaviour
    {
        private const float FaceUnits = 107.52001f;   // Outline_White: 10.24 * 10.5
        private const float UltraTime = 2.0166667f;
        private const float EyeUnits = 10.322581f;     // Cerchio_128 at 12.4 pixels per unit
        private RectTransform _layers;
        private Image _fill, _leftEye, _rightEye, _leftPupil, _rightPupil;
        private Image _leftTop, _rightTop, _leftBottom, _rightBottom;
        private Image _leftHorn, _rightHorn, _mouth, _nose;
        private Image _crownWhite, _crownBlack, _leftBrow, _rightBrow;
        private bool _attempted;

        // Hermite keys {time, value, slope} (in and out slopes are equal in these clips).
        // "3" tables belong to the three-stop clip; the others to ExtraHard/UltraHard.
        private static readonly float[] MaskX3 = { 0, 9.8f, 0, .5f, 12.1f, 0, 1, 11.1f, 0 };
        private static readonly float[] MaskX = { 0, 9.8f, 0, .5f, 12.1f, 0, 1, 11.1f, -1.6f, 1.5f, 10.5f, 0, UltraTime, 10.5f, 0 };
        private static readonly float[] MaskY3 = { 0, 17.5f, 0, .5f, 9.8f, -8, 1, 7.8f, 0 };
        private static readonly float[] MaskY = { 0, 17.5f, 0, .5f, 9.8f, -8, 1, 7.8f, -4.3f, 1.5f, 5.5f, 0, UltraTime, 5.5f, 0 };
        private static readonly float[] HornX = { 0, 11.8f, 0, .5f, 11.8f, 0, 1, 35.2f, 0, 1.5f, 35.2f, 0, UltraTime, 31.9f, 0 };
        private static readonly float[] HornY = { 0, 5.7f, 0, .5f, 5.7f, 0, 1, 19.2f, 0, 1.5f, 19.2f, 0, UltraTime, 1.9f, 0 };
        private static readonly float[] PupilX = { 0, 1.6f, 0, .5f, 0, 0 };
        private static readonly float[] PupilY = { 0, 2.2f, 0, .5f, 1.7f, 0 };
        private static readonly float[] MouthX = { 0, -6, 0, .5f, 0, 12, 1, 6, 0, 1.5f, .7f, 0, UltraTime, .7f, 0 };
        private static readonly float[] MouthY3 = { 0, -21.3f, 0, .5f, -22.4f, 0, 1, -21.3f, 0 };
        private static readonly float[] MouthY = { 0, -21.3f, 0, .5f, -22.4f, 0, 1, -21.3f, 3.7f, 1.5f, -18.7f, 0, UltraTime, -18.7f, 0 };
        private static readonly float[] BottomScale = { 0, 1.82f, 0, .5f, .722413f, 0 };
        private static readonly float[] CrownBlackY = { 0, 16.9f, 0, 1.5f, 16.9f, 0, UltraTime, 44.8f, 0 };
        private static readonly float[] CrownWhiteY = { 0, 24.4f, 0, 1.5f, 24.4f, 0, UltraTime, 52.3f, 0 };
        private static readonly float[] BrowX = { 0, 17.8f, 0, 1.5f, 17.8f, 0, UltraTime, 0, 0 };
        private static readonly float[] BrowY = { 0, 26.387f, 0, 1.5f, 26.387f, 0, UltraTime, 0, 0 };
        private static readonly float[] BrowScale = { 0, 1, 0, 1.5f, 1, 0, UltraTime, 4.81f, 0 };
        private static readonly float[] NoseScale = { 0, 0, 0, 1.5f, 0, 0, UltraTime, 14.6f, 0 };

        // Baked rotation curves (left-side degrees), sampled every 0.125 s.
        private static readonly float[] MaskAngle3 = { 3.11f, 1.82f, -1.58f, -6.38f, -11.89f, -17.39f, -22.2f, -25.59f, -26.88f };
        private static readonly float[] MaskAngle = { 3.11f, 2.25f, -.1f, -3.62f, -7.96f, -12.79f, -17.78f, -22.59f, -26.88f, -31.77f, -37.4f, -42.06f, -44 };
        private static readonly float[] MouthAngle3 = { 0, 1.64f, 5.69f, 10.86f, 15.86f, 21.52f, 28.12f, 33.6f, 35.9f };
        private static readonly float[] MouthAngle = { 0, 1.64f, 5.69f, 10.86f, 15.86f, 19.64f, 23.11f, 27.98f, 35.9f, 66.69f, 121.22f, 173.24f, 196.52f };
        private static readonly float[] HornAngle4 = { 0, 0, 0, 0, 0, 0, 0, 0, 0, -4.7f, -15, -25.3f, -30 };
        private static readonly float[] HornAngle5 = { 0, 0, 0, 0, 0, 0, 0, 0, 0, -3.31f, -11.31f, -21.16f, -30, -38.66f, -48.2f, -56.13f, -60 };

        private static float Hermite(float t, float[] k)
        {
            if (t <= k[0]) return k[1];
            for (int i = 0; i + 3 < k.Length; i += 3)
            {
                if (t > k[i + 3]) continue;
                float dt = k[i + 3] - k[i], u = (t - k[i]) / dt, u2 = u * u, u3 = u2 * u;
                return (2 * u3 - 3 * u2 + 1) * k[i + 1] + (u3 - 2 * u2 + u) * dt * k[i + 2]
                    + (3 * u2 - 2 * u3) * k[i + 4] + (u3 - u2) * dt * k[i + 5];
            }
            return k[k.Length - 2];
        }

        private static float Sampled(float t, float[] values)
        {
            float x = Mathf.Max(0, t) / .125f;
            int i = Mathf.FloorToInt(x);
            if (i >= values.Length - 1) return values[values.Length - 1];
            return Mathf.Lerp(values[i], values[i + 1], x - i);
        }

        private Image Piece(string name, string source, Color tint)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(_layers, false); image.sprite = Art.ReferenceIcon(source); image.color = tint; image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        // Places a sprite whose transform sits at (x, y) face units. The offset
        // is the drawn image centre relative to that transform (pivot or
        // trimmed-texture offset); it turns with the sprite like a SpriteRenderer.
        private static void PlaceUnits(Image image, float x, float y, float width, float height, float angle = 0, float offsetX = 0, float offsetY = 0)
        {
            float radians = angle * Mathf.Deg2Rad, cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            x += offsetX * cos - offsetY * sin; y += offsetX * sin + offsetY * cos;
            float cx = .5f + x / FaceUnits, cy = .5f + y / FaceUnits;
            float halfWidth = width / FaceUnits / 2, halfHeight = height / FaceUnits / 2;
            image.rectTransform.anchorMin = new Vector2(cx - halfWidth, cy - halfHeight);
            image.rectTransform.anchorMax = new Vector2(cx + halfWidth, cy + halfHeight);
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        public bool Show(float difficulty, Color tint, bool visible, int tiers)
        {
            if (!_attempted)
            {
                _attempted = true;
                if (Art.ReferenceIcon("DifficultyOutline") == null || Art.ReferenceIcon("DifficultyFill") == null ||
                    Art.ReferenceIcon("DifficultyEye") == null || Art.ReferenceIcon("DifficultyMouth") == null ||
                    Art.ReferenceIcon("DifficultyHorn") == null || Art.ReferenceIcon("DifficultyQuad") == null ||
                    Art.ReferenceIcon("DifficultyEyebrow") == null || Art.ReferenceIcon("BackgroundCrown") == null)
                    return false;
                _layers = new GameObject("Original bound face layers", typeof(RectTransform)).GetComponent<RectTransform>();
                _layers.SetParent(transform, false); _layers.anchorMin = Vector2.zero; _layers.anchorMax = Vector2.one;
                _layers.offsetMin = _layers.offsetMax = Vector2.zero;
                // Sibling order = original sorting order: Outline_White 5,
                // Crown_White 6, horns and Crown_Black 7, Outline_Black 10,
                // fill 15, eyes 22, pupils 23, masks 26, mouth/nose/brows 29.
                // The horns therefore cover the white rim and tuck under the black ring.
                var outlineWhite = Piece("Original.Outline.White", "DifficultyOutline", Color.white);
                _crownWhite = Piece("Original.Crown.White", "BackgroundCrown", Color.white);
                _leftHorn = Piece("Original.Horn.Left", "DifficultyHorn", Color.white);
                _rightHorn = Piece("Original.Horn.Right", "DifficultyHorn", Color.white);
                _crownBlack = Piece("Original.Crown.Black", "BackgroundCrown", Color.black);
                var outlineBlack = Piece("Original.Outline.Black", "DifficultyOutline", Color.black);
                _fill = Piece("Original.FaceFillColor", "DifficultyFill", tint);
                _leftEye = Piece("Original.EyeLeft", "DifficultyEye", Color.black);
                _rightEye = Piece("Original.EyeRight", "DifficultyEye", Color.black);
                _leftPupil = Piece("Original.PupilLeft", "DifficultyEye", Color.white);
                _rightPupil = Piece("Original.PupilRight", "DifficultyEye", Color.white);
                _leftTop = Piece("Original.EyeLeft.MaskTop", "DifficultyQuad", tint);
                _rightTop = Piece("Original.EyeRight.MaskTop", "DifficultyQuad", tint);
                _leftBottom = Piece("Original.EyeLeft.MaskBottom", "DifficultyEye", tint);
                _rightBottom = Piece("Original.EyeRight.MaskBottom", "DifficultyEye", tint);
                _mouth = Piece("Original.Mouth", "DifficultyMouth", Color.black);
                _nose = Piece("Original.Nose", "DifficultyMouth", Color.black);
                _leftBrow = Piece("Original.Eyebrow.Left", "DifficultyEyebrow", Color.black);
                _rightBrow = Piece("Original.Eyebrow.Right", "DifficultyEyebrow", Color.black);
                _rightHorn.rectTransform.localScale = new Vector3(-1, 1, 1);   // flipX

                PlaceUnits(outlineWhite, 0, 0, 10.24f * 10.500001f, 10.24f * 10.500001f);
                PlaceUnits(outlineBlack, 0, 0, 10.24f * 8.379787f, 10.24f * 8.379787f);
                PlaceUnits(_fill, 0, 0, 10.24f * 6.284841f, 10.24f * 6.284841f);
                PlaceUnits(_leftEye, -15.6f, 0, EyeUnits * 2.3f, EyeUnits * 2.3f);
                PlaceUnits(_rightEye, 15.6f, 0, EyeUnits * 2.3f, EyeUnits * 2.3f);
            }
            if (_layers == null) return false;
            _layers.gameObject.SetActive(visible);
            tiers = Mathf.Clamp(tiers, 3, 5);
            difficulty = Mathf.Clamp(difficulty, 0, tiers - 1);
            float t = difficulty <= 3 ? difficulty * .5f : Mathf.Lerp(1.5f, UltraTime, difficulty - 3);
            bool late = tiers > 3;   // the ExtraHard and UltraHard clips share their first 1.5 s

            _fill.color = tint;
            _leftTop.color = _rightTop.color = _leftBottom.color = _rightBottom.color = tint;

            float maskX = Hermite(t, late ? MaskX : MaskX3), maskY = Hermite(t, late ? MaskY : MaskY3);
            float maskAngle = Sampled(t, late ? MaskAngle : MaskAngle3);
            PlaceUnits(_leftTop, -maskX, maskY, .16f * 150.79736f, .16f * 61.6103f, maskAngle);
            PlaceUnits(_rightTop, maskX, maskY, .16f * 150.79736f, .16f * 61.6103f, -maskAngle);

            float bottom = EyeUnits * Hermite(t, BottomScale);
            PlaceUnits(_leftBottom, -15.9f, -15.6f, bottom, bottom);
            PlaceUnits(_rightBottom, 15.9f, -15.6f, bottom, bottom);

            // WhitePupil is a child of the 2.3x eye, so its offset scales with it.
            float pupilX = Hermite(t, PupilX) * 2.3f, pupilY = Hermite(t, PupilY) * 2.3f;
            float pupil = EyeUnits * .2768f * 2.3f;
            PlaceUnits(_leftPupil, -15.6f + pupilX, pupilY, pupil, pupil);
            PlaceUnits(_rightPupil, 15.6f + pupilX, pupilY, pupil, pupil);

            // DifficultyEmoji_Horn: 256 px square sprite at scale 30 whose trimmed
            // 240.9 x 251.8 texture sits 7.5 px right of and 1 px below its centre.
            float hornX = Hermite(t, HornX), hornY = Hermite(t, HornY);
            float hornAngle = tiers == 3 ? 0 : Sampled(t, tiers == 4 ? HornAngle4 : HornAngle5);
            PlaceUnits(_leftHorn, -hornX, hornY, 240.92387f * .3f, 251.84775f * .3f, hornAngle, 2.262f, -.3f);
            PlaceUnits(_rightHorn, hornX, hornY, 240.92387f * .3f, 251.84775f * .3f, -hornAngle, -2.262f, -.3f);

            PlaceUnits(_mouth, Hermite(t, MouthX), Hermite(t, late ? MouthY : MouthY3), .87f * 27.49618f, .48f * 27.49618f,
                Sampled(t, late ? MouthAngle : MouthAngle3));

            // Crown, eyebrows (Impatto, pivot 0.5 / -0.5) and nose exist only in
            // the five-stop rig. Before Ultra Hard they rest hidden under the
            // black ring, exactly as authored, so no fade is needed.
            bool ultraRig = tiers >= 5;
            _crownWhite.enabled = _crownBlack.enabled = _leftBrow.enabled = _rightBrow.enabled = _nose.enabled = ultraRig;
            if (ultraRig)
            {
                PlaceUnits(_crownWhite, 0, Hermite(t, CrownWhiteY), 1.12f * 41.4f, .74f * 37.8f);
                PlaceUnits(_crownBlack, 0, Hermite(t, CrownBlackY), 1.12f * 29.4f, .74f * 29.4f);
                float brow = Hermite(t, BrowScale), browX = Hermite(t, BrowX), browY = Hermite(t, BrowY);
                PlaceUnits(_leftBrow, -browX, browY, 2.56f * brow, 5.12f * brow, 30, 0, 5.12f * brow);
                PlaceUnits(_rightBrow, browX, browY, 2.56f * brow, 5.12f * brow, -30, 0, 5.12f * brow);
                float nose = Hermite(t, NoseScale);
                _nose.enabled = nose > .01f;
                PlaceUnits(_nose, -.27f, -9.01f, .87f * nose, .48f * nose, 14.61f);
            }
            return true;
        }
    }

    // One face shown by the setup slider. The original face only scrubs its
    // expression clip with the slider value: recordings show no bounce, tilt
    // or idle loop on the face itself (UIReview/parity-20261126/difficulty-face.md).
    public sealed class ReferenceDifficultyFaceSlot : MonoBehaviour
    {
        // Visible stops on this slider (3, 4 or 5) select the original rig:
        // DifficultyEmojiFace, ...ExtraHard or ...UltraHard.
        public int Tiers = 5;
        private Image _image;
        private CanvasGroup _group;
        private ReferenceDifficultyFace _fallback;
        private ReferenceDifficultyPortrait _portrait;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _group = GetComponent<CanvasGroup>();
            _fallback = new GameObject("Fallback geometry", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferenceDifficultyFace)).GetComponent<ReferenceDifficultyFace>();
            _fallback.transform.SetParent(transform, false);
            _fallback.rectTransform.anchorMin = Vector2.zero; _fallback.rectTransform.anchorMax = Vector2.one;
            _fallback.rectTransform.offsetMin = _fallback.rectTransform.offsetMax = Vector2.zero; _fallback.raycastTarget = false;
            _portrait = gameObject.AddComponent<ReferenceDifficultyPortrait>();
        }

        private int _shown = -1;
        private float _baseScale = 1, _pop = 1;

        // Small bounce when the mascot changes level.
        private void Update()
        {
            if (_pop >= 1) return;
            _pop = Mathf.Min(1, _pop + Time.unscaledDeltaTime / .25f);
            transform.localScale = Vector3.one * (_baseScale * (1 + .12f * Mathf.Sin(_pop * Mathf.PI)));
        }

        public void Show(float difficulty, Color tint, float alpha, float scale, float tilt)
        {
            difficulty = Mathf.Clamp(difficulty, 0, 4);
            int assetIndex = Mathf.Clamp(Mathf.RoundToInt(difficulty), 0, 4);
            var asset = Art.ReferenceIcon(new[] { "DifficultyEasy", "DifficultyMedium", "DifficultyHard", "DifficultyExtraHard", "DifficultyUltraHard" }[assetIndex]);
            _image.sprite = asset; _image.enabled = asset != null; _image.preserveAspect = true;
            bool nativeLayers = _portrait.Show(difficulty, tint, asset == null, Tiers);
            _fallback.gameObject.SetActive(asset == null && !nativeLayers);
            _fallback.Difficulty = difficulty; _fallback.Tint = tint; _fallback.SetVerticesDirty();
            _group.alpha = Mathf.Clamp01(alpha);
            if (_shown >= 0 && _shown != assetIndex && !UiMotion.Reduced) _pop = 0;
            _shown = assetIndex; _baseScale = scale;
            transform.localScale = Vector3.one * scale;
            transform.localRotation = Quaternion.Euler(0, 0, tilt);
        }
    }

    public sealed class ReferenceDifficultyLids : ReferenceSetupGraphic
    {
        public float Difficulty;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Mesh = vh;
            if (Difficulty == 0)
            {
                Disc(.355f, .388f, .085f, .065f, color);
                Disc(.645f, .388f, .085f, .065f, color);
                return;
            }
            float slope = Mathf.Lerp(.02f, .08f, Mathf.Clamp01(Difficulty - 1));
            Quad(P(.23f, .66f), P(.47f, .66f - slope), P(.47f, .56f - slope), P(.23f, .6f), color);
            Quad(P(.53f, .66f - slope), P(.77f, .66f), P(.77f, .6f), P(.53f, .56f - slope), color);
        }
    }

    public sealed class ReferenceDifficultyTrack : ReferenceSetupGraphic
    {
        public float Value;
        public Color SelectedColor;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Mesh = vh;
            float width = rectTransform.rect.width, height = rectTransform.rect.height;
            if (width < .1f || height < .1f) return;
            float radius = Mathf.Min(height / 2, width / 2), selectedEnd = Mathf.Clamp01(Value / 4f);
            const int segments = 100;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments, b = (i + 1f) / segments;
                float left = a * width, right = b * width;
                float leftDelta = left < radius ? radius - left : left > width - radius ? left - width + radius : 0;
                float rightDelta = right < radius ? radius - right : right > width - radius ? right - width + radius : 0;
                float leftHalf = Mathf.Sqrt(Mathf.Max(0, radius * radius - leftDelta * leftDelta));
                float rightHalf = Mathf.Sqrt(Mathf.Max(0, radius * radius - rightDelta * rightDelta));
                float mid = (a + b) / 2;
                Color tint = mid <= selectedEnd ? SelectedColor : mid < .55f ? Grape.C(0x6E6485) :
                    mid < .8f ? Color.Lerp(Grape.C(0x6E6485), Grape.C(0x5A5FD0), (mid - .55f) / .25f) :
                    Color.Lerp(Grape.C(0x5A5FD0), Grape.C(0x9A2FA0), (mid - .8f) / .2f);
                Quad(P(a, .5f - leftHalf / height), P(a, .5f + leftHalf / height), P(b, .5f + rightHalf / height), P(b, .5f - rightHalf / height), tint);
            }
        }
    }

    public sealed class ReferenceSetupGear : ReferenceSetupGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Mesh = vh;
            Disc(.5f, .5f, .36f, .36f, color);
            for (int i = 0; i < 6; i++)
            {
                float angle = (i * 60 + 30) * Mathf.Deg2Rad;
                Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 side = new Vector2(-forward.y, forward.x) * .105f;
                Vector2 a = Vector2.one * .5f + forward * .3f, b = Vector2.one * .5f + forward * .48f;
                Quad(P(a.x - side.x, a.y - side.y), P(a.x + side.x, a.y + side.y), P(b.x + side.x, b.y + side.y), P(b.x - side.x, b.y - side.y), color);
                Disc(b.x, b.y, .105f, .105f, color, 20);
            }
            Disc(.5f, .5f, .155f, .155f, Color.white);
        }
    }

    public sealed class ReferenceSetupScenery : ReferenceSetupGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Mesh = vh;
            Color ground = color, hills = new Color(color.r, color.g, color.b, .55f);
            // Stepped chamfered tiles along the foot of the screen.
            Quad(P(.04f, 0), P(.04f, .13f), P(.30f, .13f), P(.30f, 0), hills);
            Quad(P(.34f, 0), P(.34f, .19f), P(.66f, .19f), P(.66f, 0), hills);
            Quad(P(.70f, 0), P(.70f, .15f), P(.96f, .15f), P(.96f, 0), hills);
            Quad(P(0, 0), P(0, .078f), P(1, .078f), P(1, 0), ground);
        }
    }

    // The five named buttons provide discrete Submit/keyboard targets while
    // forwarding pointer drags to Unity's native Slider (no gesture-only UI).
    public sealed class ReferenceDifficultyHitArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, ISelectHandler, IDeselectHandler
    {
        public Slider Slider;
        public Image Focus;
        public System.Action Released;
        public ReferenceKnobPulse Pulse;   // the knob's breathing pauses while a finger is down
        public void OnPointerDown(PointerEventData data) { if (Pulse != null) Pulse.Held = true; if (Slider != null) Slider.OnPointerDown(data); }
        public void OnPointerUp(PointerEventData data) { if (Pulse != null) Pulse.Held = false; if (Slider != null) Slider.OnPointerUp(data); if (Released != null) Released(); }
        public void OnDrag(PointerEventData data) { if (Slider != null) Slider.OnDrag(data); }
        public void OnInitializePotentialDrag(PointerEventData data) { if (Slider != null) Slider.OnInitializePotentialDrag(data); }
        public void OnSelect(BaseEventData data) { if (Focus != null) Focus.enabled = true; }
        public void OnDeselect(BaseEventData data) { if (Focus != null) Focus.enabled = false; }
    }
}
