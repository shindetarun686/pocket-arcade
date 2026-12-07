using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Self-driving UI particle for the Nuts and Bolts celebrations (bolt
    // complete light, fireworks, confetti). Positions are anchored units of a
    // top-left anchored parent; it destroys itself when its life ends, and
    // disappears with its page if the screen is rebuilt first.
    public sealed class NutsFxParticle : MonoBehaviour
    {
        public Vector2 Velocity;
        public float Gravity, Spin, Life = 1, Delay, FadeIn = .06f, FadeOut = .35f, Sway, Grow;
        public float StartAlpha = 1;
        private RectTransform _rect;
        private Graphic _graphic;
        private float _age, _swayPhase;
        private Vector3 _scale;

        private void Start()
        {
            _rect = (RectTransform)transform;
            _graphic = GetComponent<Graphic>();
            _scale = _rect.localScale;
            _swayPhase = Random.value * 6.28f;
            Apply(0);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Delay > 0) { Delay -= dt; Apply(0); return; }
            _age += dt;
            if (_age >= Life) { Destroy(gameObject); return; }
            Velocity.y -= Gravity * dt;
            var position = _rect.anchoredPosition + Velocity * dt;
            if (Sway != 0) position.x += Mathf.Sin(_age * 7 + _swayPhase) * Sway * dt;
            _rect.anchoredPosition = position;
            if (Spin != 0) _rect.localRotation = Quaternion.Euler(0, 0, _rect.localEulerAngles.z + Spin * dt);
            if (Grow != 0) _rect.localScale = _scale * (1 + Grow * _age / Life);
            Apply(_age);
        }

        private void Apply(float age)
        {
            if (_graphic == null) return;
            float a = Delay > 0 ? 0 : Mathf.Clamp01(age / Mathf.Max(.001f, FadeIn)) * Mathf.Clamp01((Life - age) / Mathf.Max(.001f, FadeOut));
            var tint = _graphic.color; tint.a = StartAlpha * a; _graphic.color = tint;
        }
    }
}
