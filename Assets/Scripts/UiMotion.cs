using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Small self-removing tweens for runtime-built UI. Screens are rebuilt after
    // every action, so callers attach motion only to the pieces that changed.
    // Purely presentational: never touches a model or input routing.
    public sealed class UiMotion : MonoBehaviour
    {
        public enum Kind { Pop, Fade, Shake, Slide, Flip, Pulse, Float, Rise, Exit, Bounce, GrowX, GrowY, Wobble }

        // Player preference: reduced motion skips decorative motion entirely.
        public static bool Reduced;

        private Kind _kind;
        private float _delay, _duration, _time;
        private Vector2 _offset, _home;
        private Vector3 _scale = Vector3.one;
        private CanvasGroup _group;
        private RectTransform _rect;

        // Unity overloads == for destroyed/missing components, so `??` cannot be
        // used with GetComponent; this helper does the check correctly.
        public static T Ensure<T>(GameObject target) where T : Component
        {
            var existing = target.GetComponent<T>();
            return existing != null ? existing : target.AddComponent<T>();
        }

        private static UiMotion Attach(Component target, Kind kind, float duration, float delay)
        {
            if (target == null) return null;
            if (Reduced)
            {
                // Final state immediately; transient effects are removed.
                if (kind == Kind.Float || kind == Kind.Rise || kind == Kind.Exit) Object.Destroy(target.gameObject);
                return null;
            }
            var motion = target.gameObject.AddComponent<UiMotion>();
            motion._kind = kind; motion._duration = Mathf.Max(.01f, duration); motion._delay = delay;
            motion._rect = target.transform as RectTransform;
            motion._scale = target.transform.localScale;
            if (motion._rect != null) motion._home = motion._rect.anchoredPosition;
            motion.Apply(0);
            return motion;
        }

        public static void Pop(Component target, float delay = 0, float duration = .22f) { Attach(target, Kind.Pop, duration, delay); }
        public static void Flip(Component target, float delay = 0, float duration = .2f) { Attach(target, Kind.Flip, duration, delay); }
        public static void Shake(Component target) { Attach(target, Kind.Shake, .36f, 0); }
        public static void Pulse(Component target, float delay = 0) { Attach(target, Kind.Pulse, .34f, delay); }

        public static void Fade(Component target, float duration = .2f, float delay = 0)
        {
            if (target == null) return;
            var group = UiMotion.Ensure<CanvasGroup>(target.gameObject);
            var motion = Attach(target, Kind.Fade, duration, delay); if (motion != null) { motion._group = group; motion.Apply(0); }
        }

        // Moves from (home + offset) to home. Offset is in anchored units.
        // Like Slide but lands with a small bounce (dropped discs, falling tiles).
        public static void Bounce(Component target, Vector2 offset, float duration = .32f, float delay = 0)
        {
            var motion = Attach(target, Kind.Bounce, duration, delay);
            if (motion != null) { motion._offset = offset; motion.Apply(0); }
        }

        // Grows from its pivot edge along one axis (lines being drawn).
        public static void GrowX(Component target, float duration = .16f, float delay = 0) { Attach(target, Kind.GrowX, duration, delay); }
        public static void GrowY(Component target, float duration = .16f, float delay = 0) { Attach(target, Kind.GrowY, duration, delay); }

        // Quick tilt wiggle (selection, nudge).
        public static void Wobble(Component target, float delay = 0) { Attach(target, Kind.Wobble, .4f, delay); }

        public static void Slide(Component target, Vector2 offset, float duration = .16f, float delay = 0)
        {
            var motion = Attach(target, Kind.Slide, duration, delay);
            if (motion != null) { motion._offset = offset; motion.Apply(0); }
        }

        // Rises and fades out, then destroys the object (score pops, toasts).
        public static void Float(Component target, float duration = 1f, float rise = 90, float delay = 0)
        {
            if (target == null) return;
            var group = UiMotion.Ensure<CanvasGroup>(target.gameObject);
            var motion = Attach(target, Kind.Float, duration, delay); if (motion != null) { motion._group = group; motion._offset = new Vector2(0, rise); motion.Apply(0); }
        }

        // Travels by `offset` while fading out, then destroys the object.
        public static void Exit(Component target, Vector2 offset, float duration = .35f)
        {
            if (target == null) return;
            var group = UiMotion.Ensure<CanvasGroup>(target.gameObject);
            var motion = Attach(target, Kind.Exit, duration, 0); if (motion != null) { motion._group = group; motion._offset = offset; motion.Apply(0); }
        }

        // Confetti-style fall with spin; destroys itself at the end.
        public static void Rise(Component target, Vector2 travel, float duration, float delay)
        {
            var motion = Attach(target, Kind.Rise, duration, delay);
            if (motion != null) { motion._offset = travel; motion.Apply(0); }
        }

        private static float EaseOutBack(float t) { const float c = 1.70158f; t -= 1; return 1 + (c + 1) * t * t * t + c * t * t; }
        private static float EaseOut(float t) { return 1 - (1 - t) * (1 - t); }
        public static float EaseOutBounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1 / d) return n * t * t;
            if (t < 2 / d) { t -= 1.5f / d; return n * t * t + .75f; }
            if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + .9375f; }
            t -= 2.625f / d; return n * t * t + .984375f;
        }
        public static float EaseInOut(float t) { return t < .5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2; }

        private void Apply(float t)
        {
            switch (_kind)
            {
                case Kind.Pop: transform.localScale = _scale * Mathf.LerpUnclamped(.55f, 1, EaseOutBack(t)); break;
                case Kind.Flip: transform.localScale = new Vector3(_scale.x * Mathf.Max(.02f, EaseOut(t)), _scale.y, _scale.z); break;
                case Kind.Pulse: transform.localScale = _scale * (1 + .14f * Mathf.Sin(t * Mathf.PI)); break;
                case Kind.Fade: if (_group != null) _group.alpha = EaseOut(t); break;
                case Kind.Shake:
                    if (_rect != null) _rect.anchoredPosition = _home + new Vector2(Mathf.Sin(t * Mathf.PI * 7) * 18 * (1 - t), 0);
                    break;
                case Kind.Bounce:
                    if (_rect != null) _rect.anchoredPosition = _home + _offset * (1 - EaseOutBounce(t));
                    break;
                case Kind.GrowX: transform.localScale = new Vector3(_scale.x * Mathf.Max(.01f, EaseOut(t)), _scale.y, _scale.z); break;
                case Kind.GrowY: transform.localScale = new Vector3(_scale.x, _scale.y * Mathf.Max(.01f, EaseOut(t)), _scale.z); break;
                case Kind.Wobble: transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 4) * 6 * (1 - t)); break;
                case Kind.Slide:
                    if (_rect != null) _rect.anchoredPosition = _home + _offset * (1 - EaseOut(t));
                    break;
                case Kind.Float:
                    if (_rect != null) _rect.anchoredPosition = _home + _offset * EaseOut(t);
                    if (_group != null) _group.alpha = t < .65f ? 1 : 1 - (t - .65f) / .35f;
                    break;
                case Kind.Exit:
                    if (_rect != null) _rect.anchoredPosition = _home + _offset * (t * t);
                    if (_group != null) _group.alpha = 1 - t;
                    break;
                case Kind.Rise:
                    if (_rect != null) _rect.anchoredPosition = _home + new Vector2(_offset.x * t, _offset.y * t * t);
                    transform.localRotation = Quaternion.Euler(0, 0, t * 540 * Mathf.Sign(_offset.x + .01f));
                    break;
            }
        }

        private void Update()
        {
            if (_delay > 0) { _delay -= Time.unscaledDeltaTime; return; }
            _time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_time / _duration);
            Apply(t);
            if (t < 1) return;
            if (_kind == Kind.Float || _kind == Kind.Rise || _kind == Kind.Exit) { Destroy(gameObject); return; }
            transform.localScale = _scale;
            if (_rect != null && (_kind == Kind.Shake || _kind == Kind.Slide || _kind == Kind.Bounce)) _rect.anchoredPosition = _home;
            if (_kind == Kind.Wobble) transform.localRotation = Quaternion.identity;
            Destroy(this);
        }
    }

    // Press-and-hold detector. When the hold fires, the following click is
    // marked consumed so the tap action does not also run.
    public sealed class LongPress : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action OnHold;
        public float Delay = .38f;
        public bool Consumed;
        private float _downAt = -1;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData data) { _downAt = Time.unscaledTime; Consumed = false; }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData data) { _downAt = -1; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData data) { _downAt = -1; }
        private void Update()
        {
            if (_downAt < 0 || Time.unscaledTime - _downAt < Delay) return;
            _downAt = -1; Consumed = true;
            if (OnHold != null) OnHold();
        }
        // Returns true (and clears the flag) when a hold already handled this press.
        public bool TakeConsumed() { var was = Consumed; Consumed = false; return was; }
    }

    // Lightweight press feedback for every runtime button.
    public sealed class PressScale : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        private Vector3 _rest = Vector3.one; private bool _down;
        private void Awake() { _rest = transform.localScale; }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData data)
        {
            var button = GetComponent<Button>(); if (button != null && !button.interactable) return;
            _down = true; transform.localScale = _rest * .94f;
        }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData data) { Release(); }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData data) { Release(); }
        private void Release() { if (!_down) return; _down = false; transform.localScale = _rest; }
    }
}
