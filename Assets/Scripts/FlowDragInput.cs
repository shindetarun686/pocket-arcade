using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketArcade
{
    // Board-level gesture adapter. It keeps model mutations separate from the
    // renderer and commits one visual rebuild when the pointer is released.
    public sealed class FlowDragInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _rect;
        private FlowBoard _board;
        private float _pad, _cell;
        private int _size, _lastCell = -1;
        private bool _changed;
        private Action _commit;

        public void Configure(RectTransform rect, FlowBoard board, float pad, float cell, Action commit)
        {
            _rect = rect; _board = board; _pad = pad; _cell = cell; _size = board.Size; _commit = commit;
        }

        private int Cell(PointerEventData eventData)
        {
            Vector2 local;
            if (_rect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out local)) return -1;
            int x = Mathf.FloorToInt((local.x - _pad) / _cell);
            int y = Mathf.FloorToInt((-local.y - _pad) / _cell);
            return x < 0 || y < 0 || x >= _size || y >= _size ? -1 : y * _size + x;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _changed = false; _lastCell = Cell(eventData);
            if (_lastCell < 0) return;
            _changed = _board.IsEndpoint(_lastCell) ? _board.Begin(_lastCell) : _board.Extend(_lastCell);
        }

        public void OnDrag(PointerEventData eventData)
        {
            int cell = Cell(eventData);
            if (cell < 0 || cell == _lastCell) return;
            _lastCell = cell;
            if (_board.Extend(cell)) _changed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _lastCell = -1;
            if (_changed && _commit != null) _commit();
            _changed = false;
        }
    }
}
