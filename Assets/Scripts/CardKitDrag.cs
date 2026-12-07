using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketArcade
{
    // Pointer bridge used by PocketArcadeApp.CardKitDraggable. Begin returns
    // false to refuse the drag; Move receives the pointer delta in the card
    // parent's local units; End fires once when the finger lifts.
    public sealed class CardKitDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IInitializePotentialDragHandler
    {
        public Func<bool> Begin;
        public Action<Vector2> Move;
        public Action End;
        private bool _active;

        public void OnInitializePotentialDrag(PointerEventData eventData) { eventData.useDragThreshold = true; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _active = Begin != null && Begin();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_active || Move == null) return;
            var parent = transform.parent as RectTransform;
            if (parent == null) return;
            Vector2 a, b;
            var cam = eventData.pressEventCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position - eventData.delta, cam, out a) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, cam, out b))
                Move(b - a);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_active) return;
            _active = false;
            if (End != null) End();
        }

        private void OnDisable() { _active = false; }
    }
}
