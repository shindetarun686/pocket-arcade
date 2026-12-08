using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Keep available/inactive icon and caption treatment in step with real controls.
    public sealed class ReferenceCircleState : MonoBehaviour
    {
        private Button _button;
        private Image _icon;
        private Text _caption;
        private Color _fill, _ink, _captionInk;
        private bool _last, _initialized;

        public void Initialize(Button button, Image icon, Text caption, Color fill, Color ink, Color captionInk)
        {
            _button = button; _icon = icon; _caption = caption; _fill = fill; _ink = ink; _captionInk = captionInk;
            Refresh();
        }

        private void LateUpdate() { Refresh(); }
        private void Refresh()
        {
            if (_button == null || _icon == null) return;
            bool active = _button.IsInteractable();
            if (_initialized && active == _last) return;
            _initialized = true; _last = active;
            _button.image.color = active ? _fill : new Color32(74, 63, 94, 255);
            _icon.color = active ? _ink : new Color32(142, 132, 163, 255);
            if (_caption != null) _caption.color = active ? _captionInk : new Color32(55, 59, 67, 255);
        }
    }
}
