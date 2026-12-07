using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Keyboard/controller selection is visible without shifting hit geometry.
    public sealed class GameplayControlFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        private Outline _outline;
        public void OnSelect(BaseEventData data)
        {
            var button = GetComponent<Button>();
            if (button == null || button.targetGraphic == null) return;
            var graphic = button.targetGraphic;
            _outline = UiMotion.Ensure<Outline>(graphic.gameObject);
            _outline.effectColor = graphic.color.grayscale > .55f ? new Color32(5, 78, 101, 255) : new Color32(255, 224, 137, 255);
            _outline.effectDistance = new Vector2(4, -4); _outline.enabled = true;
        }
        public void OnDeselect(BaseEventData data) { if (_outline != null) _outline.enabled = false; }
    }
}
