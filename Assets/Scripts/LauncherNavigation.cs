using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Menu-only presentation tokens. Gameplay palettes remain unchanged.
    public static class LauncherTheme
    {
        public static readonly Color Background = new Color32(18, 22, 30, 255);
        public static readonly Color Surface = new Color32(36, 44, 58, 255);
        public static readonly Color Text = new Color32(246, 249, 252, 255);
        public static readonly Color Track = new Color32(32, 39, 52, 255);
        public static readonly Color Thumb = new Color32(255, 183, 64, 255);
    }

    public sealed class LauncherNavigation : MonoBehaviour
    {
        public Button PageUp, PageDown;
        // Card height / width. The original banner cell is 126 x 160 units
        // (GridLayoutGroup m_CellSize) [D]; the illustrated fallback keeps 800/624.
        public float CellAspect = 800f / 624f;
        // When > 0, each card's fixed-size "Banner" child is scaled to the cell
        // width, like the original GridLayoutMinColumnsScaler (scaleChildren=1).
        public float BannerWidth;
        // Cards per row on a portrait screen (landscape shows four, or one for lists).
        public int Columns = 2;
        private ScrollRect _scroll;
        private GridLayoutGroup _grid;
        private float _width = -1;
        private Coroutine _toTop;
        public void Initialize(ScrollRect scroll, GridLayoutGroup grid)
        {
            _scroll = scroll; _grid = grid;
            scroll.onValueChanged.AddListener(value => UpdatePaging());
        }
        private void LateUpdate()
        {
            if (_scroll != null && Mathf.Abs(_scroll.viewport.rect.width - _width) > .5f) Refresh();
        }
        public void Refresh()
        {
            if (_scroll == null) return;
            _width = _scroll.viewport.rect.width;
            int columns = Columns > 1 && _scroll.viewport.rect.height < _width * .65f ? 4 : Columns;
            _grid.constraintCount = columns;
            float width = Mathf.Max(120, (_width - _grid.padding.horizontal - (columns - 1) * _grid.spacing.x) / columns);
            _grid.cellSize = new Vector2(width, width * CellAspect);
            if (BannerWidth > 0)
                foreach (Transform cell in _scroll.content)
                {
                    var banner = cell.Find("Banner");
                    if (banner != null) banner.localScale = Vector3.one * (width / BannerWidth);
                }
            int rows = Mathf.CeilToInt(_scroll.content.childCount / (float)columns);
            _scroll.content.sizeDelta = new Vector2(0, rows * _grid.cellSize.y + Mathf.Max(0, rows - 1) * _grid.spacing.y + _grid.padding.vertical);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
            UpdatePaging();
        }
        public void Page(int direction)
        {
            float range = _scroll.content.rect.height - _scroll.viewport.rect.height;
            if (range <= 0) return;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition + direction * _scroll.viewport.rect.height * .85f / range);
            UpdatePaging();
        }
        public void Reveal(int index)
        {
            float top = _grid.padding.top + index / _grid.constraintCount * (_grid.cellSize.y + _grid.spacing.y);
            float bottom = top + _grid.cellSize.y;
            float range = _scroll.content.rect.height - _scroll.viewport.rect.height;
            if (range <= 0) return;
            float offset = (1 - _scroll.verticalNormalizedPosition) * range;
            if (top < offset) offset = top;
            else if (bottom > offset + _scroll.viewport.rect.height) offset = bottom - _scroll.viewport.rect.height;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(offset / range);
        }
        // Original header "ScrollToTopTapArea" [D]. The easing is not recorded;
        // a short ease-out is used [I] (instant under reduced motion).
        public void ScrollToTop()
        {
            if (_scroll == null) return;
            _scroll.StopMovement();
            if (_toTop != null) StopCoroutine(_toTop);
            if (UiMotion.Reduced || !isActiveAndEnabled) { _scroll.verticalNormalizedPosition = 1; return; }
            _toTop = StartCoroutine(ScrollToTopRoutine());
        }
        private System.Collections.IEnumerator ScrollToTopRoutine()
        {
            float from = _scroll.verticalNormalizedPosition, time = 0, duration = .35f;
            while (time < duration && _scroll != null)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                _scroll.verticalNormalizedPosition = Mathf.Lerp(from, 1, 1 - (1 - t) * (1 - t) * (1 - t));
                yield return null;
            }
            _toTop = null;
        }
        public void UpdatePaging()
        {
            if (_scroll == null) return;
            if (PageUp != null) PageUp.interactable = _scroll.verticalNormalizedPosition < .995f;
            if (PageDown != null) PageDown.interactable = _scroll.verticalNormalizedPosition > .005f;
        }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.PageUp)) Page(1);
            if (Input.GetKeyDown(KeyCode.PageDown)) Page(-1);
            if (Input.GetKeyDown(KeyCode.Home)) _scroll.verticalNormalizedPosition = 1;
            if (Input.GetKeyDown(KeyCode.End)) _scroll.verticalNormalizedPosition = 0;
        }
    }

    public sealed class LauncherCardFocus : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private LauncherNavigation _navigation;
        private int _index;
        private Outline _outline;
        private bool _selected, _hover;
        public void Initialize(LauncherNavigation navigation, int index)
        {
            _navigation = navigation; _index = index;
            _outline = gameObject.AddComponent<Outline>();
            _outline.effectColor = Color.white;
            _outline.effectDistance = new Vector2(4, -4);
            _outline.enabled = false;
        }
        public void OnSelect(BaseEventData data) { _selected = true; _navigation.Reveal(_index); Refresh(); }
        public void OnDeselect(BaseEventData data) { _selected = false; Refresh(); }
        public void OnPointerEnter(PointerEventData data) { _hover = true; Refresh(); }
        public void OnPointerExit(PointerEventData data) { _hover = false; Refresh(); }
        private void Refresh() { if (_outline != null) _outline.enabled = _selected || _hover; }
    }

    // Original banner press (JButton element "Frame"): only the white frame
    // grows to 1.01 over 0.35 s on press and returns over 0.2 s on release;
    // no colour change, the poster is not scaled [D]. Curve shape unknown:
    // ease-out is used [I].
    public sealed class LauncherBannerPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Frame;
        private float _from = 1, _to = 1, _time, _duration = .2f;
        private bool _down;
        public void OnPointerDown(PointerEventData data) { _down = true; Go(1.01f, .35f); }
        public void OnPointerUp(PointerEventData data) { Release(); }
        public void OnPointerExit(PointerEventData data) { Release(); }
        private void Release() { if (!_down) return; _down = false; Go(1f, .2f); }
        private void Go(float target, float duration)
        {
            if (Frame == null) return;
            _from = Frame.localScale.x; _to = target; _time = 0; _duration = duration;
            if (UiMotion.Reduced) { Frame.localScale = Vector3.one * target; _time = duration; }
        }
        private void Update()
        {
            if (Frame == null || _time >= _duration) return;
            _time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_time / _duration);
            Frame.localScale = Vector3.one * Mathf.Lerp(_from, _to, 1 - (1 - t) * (1 - t));
        }
    }

    // Original ScrollViewAutoHide [D]: the handle slides in over 0.3 s while
    // the list moves and slides out by 30 units (~80 px) over 0.5 s after 1 s
    // without movement. Easing is not recorded [I].
    public sealed class LauncherScrollbarAutoHide : MonoBehaviour
    {
        public ScrollRect Scroll;
        public float HiddenOffset = 80;
        private RectTransform _rect;
        private Vector2 _home;
        private float _shown, _idle = 99, _last = -1;
        private void Start()
        {
            _rect = (RectTransform)transform; _home = _rect.anchoredPosition;
            _rect.anchoredPosition = _home + new Vector2(HiddenOffset, 0);
            if (Scroll != null) _last = Scroll.verticalNormalizedPosition;
        }
        private void Update()
        {
            if (Scroll == null || _rect == null) return;
            float value = Scroll.verticalNormalizedPosition;
            if (Mathf.Abs(value - _last) > .0001f || Scroll.velocity.sqrMagnitude > 1) _idle = 0; else _idle += Time.unscaledDeltaTime;
            _last = value;
            bool visible = _idle < 1f;
            if (UiMotion.Reduced) _shown = visible ? 1 : 0;
            else _shown = Mathf.MoveTowards(_shown, visible ? 1 : 0, Time.unscaledDeltaTime / (visible ? .3f : .5f));
            float eased = _shown * _shown * (3 - 2 * _shown);
            _rect.anchoredPosition = _home + new Vector2(HiddenOffset * (1 - eased), 0);
        }
    }

    // Original background clouds ("Muovi" component) [D]: horizontal travel
    // of 179.42 units with a 0 -> 1 -> 0 curve with flat tangents; speed 0.03
    // (cloud 1) and 0.02 (cloud 2) cycles per second [I: unit interpretation].
    public sealed class LauncherCloudDrift : MonoBehaviour
    {
        public float Travel, CyclesPerSecond;
        private RectTransform _rect;
        private Vector2 _home;
        private float _phase;
        private void Start() { _rect = (RectTransform)transform; _home = _rect.anchoredPosition; }
        private void Update()
        {
            if (_rect == null || UiMotion.Reduced) return;
            _phase = Mathf.Repeat(_phase + Time.unscaledDeltaTime * CyclesPerSecond, 1);
            float u = _phase < .5f ? _phase * 2 : 2 - _phase * 2;
            _rect.anchoredPosition = _home + new Vector2(Travel * u * u * (3 - 2 * u), 0);
        }
    }
}
