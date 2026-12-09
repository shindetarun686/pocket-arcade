using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Small drawing helpers for the paper Home, Categories, Category, Favourites and Search screens.
    // Presentation only.
    public sealed partial class PocketArcadeApp
    {
        private static Sprite _paperHomeFade;

        // Square rounded poster crop. focusY is how far down the portrait poster the square sits (0 top, 1 bottom).
        private static RectTransform PaperHomeThumb(Transform parent, string id, float x, float y, float size, float radius, float focusY = .58f)
        {
            var holder = Panel(parent, PaperSurface); holder.name = "Paper.Thumb";
            Place(holder, x, y, size, size); ReviewPlate(holder, PaperSurface, radius);
            holder.GetComponent<Image>().raycastTarget = false;
            var texture = Art.Poster(id);
            if (texture == null) return holder;
            holder.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var image = new GameObject("Thumb", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(holder, false); image.texture = texture; image.raycastTarget = false; Stretch(image.rectTransform);
            float have = texture.width / (float)texture.height;
            image.uvRect = have > 1f
                ? new Rect((1 - 1 / have) / 2, 0, 1 / have, 1)
                : new Rect(0, (1 - have) * (1 - focusY), 1, have);
            return holder;
        }

        // Soft shadow under a rounded tile.
        private static void PaperHomeShadow(Transform parent, float x, float y, float w, float h, float radius)
        {
            var color = new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .12f);
            var shadow = Panel(parent, color); shadow.name = "Paper.Shadow";
            Place(shadow, x, y + 6, w, h); ReviewPlate(shadow, color, radius);
            shadow.GetComponent<Image>().raycastTarget = false;
        }

        // Horizontal fade from clear (left) to the page colour (right).
        private static RectTransform PaperHomeFadeRight(Transform parent, float x, float y, float w, float h)
        {
            if (_paperHomeFade == null)
            {
                var texture = new Texture2D(64, 1, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Clamp;
                for (int i = 0; i < 64; i++) texture.SetPixel(i, 0, new Color(1, 1, 1, i / 63f));
                texture.Apply();
                _paperHomeFade = Sprite.Create(texture, new Rect(0, 0, 64, 1), new Vector2(.5f, .5f), 100);
            }
            var fade = Panel(parent, PaperPage); fade.name = "Paper.Fade";
            var image = fade.GetComponent<Image>(); image.sprite = _paperHomeFade; image.raycastTarget = false;
            Place(fade, x, y, w, h);
            return fade;
        }

        // Single-line label that shrinks to fit its width.
        private Text PaperHomeLabel(Transform parent, string value, float x, float y, float w, float h, int size, Color tint, bool bold, int minSize = 14)
        {
            var label = ReviewText(parent, value, x, y, w, h, size, tint, bold);
            label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = minSize; label.resizeTextMaxSize = size;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }
    }
}
