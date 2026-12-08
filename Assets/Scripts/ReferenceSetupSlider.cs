using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Independently drawn setup-slider rail. Gradient stops were measured on
    // the recorded original setup screens (720-wide frames):
    //  3 stops: tier fill, then plain grey to the end (Hangman, 2048, versus games);
    //  4 stops: grey -> blue near the right end (Cross Sums, Block Fill, Water Sort);
    //  5 stops: grey -> blue -> magenta (Escape, Petdoku, Sudoku, Nuts and Bolts).
    // Colours are the APK slider tints (#6A6A6A grey, #545DBB blue, #B4368F magenta).
    public sealed class ReferenceSetupTrack : ReferenceSetupGraphic
    {
        public int Tiers = 4;
        public float FillEnd;            // 0..1 along the rail (the knob centre)
        public Color SelectedColor = Color.white;

        private static readonly Color Grey = PocketArcade.Grape.C(0x6E6485);
        private static readonly Color Blue = PocketArcade.Grape.C(0x5A5FD0);
        private static readonly Color Magenta = PocketArcade.Grape.C(0x9A2FA0);

        private Color Rest(float t)
        {
            if (Tiers >= 5)
            {
                if (t < .60f) return Grey;
                if (t < .724f) return Color.Lerp(Grey, Blue, (t - .60f) / .124f);
                if (t < .793f) return Blue;
                if (t < .883f) return Color.Lerp(Blue, Magenta, (t - .793f) / .09f);
                return Magenta;
            }
            if (Tiers == 4)
            {
                if (t < .787f) return Grey;
                if (t < .939f) return Color.Lerp(Grey, Blue, (t - .787f) / .152f);
                return Blue;
            }
            return Grey;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Mesh = vh;
            float width = rectTransform.rect.width, height = rectTransform.rect.height;
            if (width < .1f || height < .1f) return;
            float radius = Mathf.Min(height / 2, width / 2);
            const int segments = 140;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments, b = (i + 1f) / segments;
                float left = a * width, right = b * width;
                float leftDelta = left < radius ? radius - left : left > width - radius ? left - width + radius : 0;
                float rightDelta = right < radius ? radius - right : right > width - radius ? right - width + radius : 0;
                float leftHalf = Mathf.Sqrt(Mathf.Max(0, radius * radius - leftDelta * leftDelta));
                float rightHalf = Mathf.Sqrt(Mathf.Max(0, radius * radius - rightDelta * rightDelta));
                float mid = (a + b) / 2;
                Color tint = mid <= FillEnd ? SelectedColor : Color.white;   // empty rail is white
                tint.a *= color.a;
                Quad(P(a, .5f - leftHalf / height), P(a, .5f + leftHalf / height), P(b, .5f + rightHalf / height), P(b, .5f - rightHalf / height), tint);
            }
        }
    }

    // After release the knob glides to the chosen stop instead of jumping.
    // The APK slider declares _sliderVelocityLerp = 10; it is used here as an
    // exponential approach rate (the exact original motion law is inferred).
    public sealed class ReferenceSetupSettle : MonoBehaviour
    {
        public Slider Slider;
        public System.Action<float> Apply;
        public float Rate = 10f;
        private float _target, _last;
        private bool _active;

        public bool Active { get { return _active; } }

        public void Begin(float target)
        {
            if (Slider == null) return;
            _target = target; _last = Slider.value; _active = true;
        }

        private void Update()
        {
            if (!_active || Slider == null) return;
            // The player grabbed the knob again: their input wins.
            if (Mathf.Abs(Slider.value - _last) > .0001f) { _active = false; return; }
            float value = Mathf.Lerp(Slider.value, _target, 1 - Mathf.Exp(-Rate * Time.unscaledDeltaTime));
            if (Mathf.Abs(value - _target) < .003f) { value = _target; _active = false; }
            Slider.SetValueWithoutNotify(value); _last = Slider.value;
            if (Apply != null) Apply(value);
        }
    }

    // The knob "blink": the original SliderHandleBackground carries a looping
    // scale component [D] (scalaFinale 1.1, velocita 1, unscaled time, curve
    // 0 -> 1 at 0.5 s -> 0 at 1 s with flat tangents). The recordings confirm it
    // [O]: the white ring breathes 125 -> 137 -> 125 px every 1.0 s from the
    // moment the screen opens, the whole knob (ring and centre) scales about
    // its centre, nothing else on the rail pulses, and the scale holds while
    // the knob is dragged or still gliding to its stop, then carries on.
    // Disabled (scale 1) under reduced or instant motion.
    public sealed class ReferenceKnobPulse : MonoBehaviour
    {
        public float Peak = 1.1f;
        public float Period = 1f;
        public bool Held;
        public ReferenceSetupSettle Settle;
        private float _phase;

        // Unity AnimationCurve with zero tangents: a smoothstep up then down.
        public static float Curve(float phase)
        {
            float u = phase < .5f ? phase * 2 : (1 - phase) * 2;
            u = Mathf.Clamp01(u);
            return u * u * (3 - 2 * u);
        }

        private void OnEnable() { _phase = 0; Apply(); }
        private void OnDisable() { transform.localScale = Vector3.one; }

        private void Update()
        {
            if (UiMotion.Reduced) { _phase = 0; Apply(); return; }
            bool paused = Held || (Settle != null && Settle.Active);
            if (!paused) _phase = Mathf.Repeat(_phase + Time.unscaledDeltaTime / Mathf.Max(.05f, Period), 1);
            Apply();
        }

        private void Apply()
        {
            float scale = Mathf.Lerp(1, Peak, Curve(_phase));
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
