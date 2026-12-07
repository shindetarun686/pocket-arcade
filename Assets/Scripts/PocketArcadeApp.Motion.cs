using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Choreography for "animate, then redraw": a move is applied to the model
    // immediately, the current on-screen objects play the transition, and only
    // then is the screen rebuilt in its final state. Input is locked meanwhile.
    public sealed partial class PocketArcadeApp
    {
        private bool _animating;
        private int _animationTicket;

        private bool MotionInstant { get { return UiMotion.Reduced || (SaveStore.UsesIsolatedTestStorage && !_referenceCaptureMotion); } }

        // Runs `choreography` then `then`. Instant (synchronous) when motion is
        // reduced or under automated tests, so model and UI stay in step.
        private void Sequence(IEnumerator choreography, Action then)
        {
            if (MotionInstant || choreography == null) { then(); return; }
            int ticket = ++_animationTicket, session = _screenSession;
            _animating = true;
            StartCoroutine(RunSequence(choreography, () =>
            {
                if (ticket != _animationTicket) return;
                _animating = false;
                if (session == _screenSession) then();
            }));
        }

        private IEnumerator RunSequence(IEnumerator choreography, Action done)
        {
            yield return choreography;
            done();
        }

        private void CancelAnimations() { _animationTicket++; _animating = false; }

        // Moves a UI element in world space (it may be reparented to the root so
        // it can fly over other content), with optional rotation and arc height.
        private IEnumerator Fly(RectTransform item, Vector3 worldTo, float rotation, float duration, float arc = 0, bool easeInOut = true)
        {
            if (item == null) yield break;
            Vector3 from = item.position; Quaternion startRot = item.rotation; Quaternion endRot = Quaternion.Euler(0, 0, rotation);
            float scale = _root.lossyScale.y, time = 0;
            while (time < duration && item != null)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration), e = easeInOut ? UiMotion.EaseInOut(t) : 1 - (1 - t) * (1 - t);
                var p = Vector3.Lerp(from, worldTo, e);
                p.y += Mathf.Sin(t * Mathf.PI) * arc * scale;
                item.position = p; item.rotation = Quaternion.Slerp(startRot, endRot, e);
                yield return null;
            }
            if (item != null) { item.position = worldTo; item.rotation = endRot; }
        }

        private static IEnumerator Wait(float seconds) { float t = 0; while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; } }

        // Lifts a child out of its parent so it draws above everything.
        private RectTransform Detach(RectTransform item)
        {
            if (item == null) return null;
            item.SetParent(_root, true); item.SetAsLastSibling();
            return item;
        }

        // Sparkle burst centred on any UI element.
        private void SparkleAt(RectTransform target, Color tint, int count = 16, float spread = 180)
        {
            if (target == null || _root == null) return;
            var centre = target.TransformPoint(target.rect.center); Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, RectTransformUtility.WorldToScreenPoint(null, centre), null, out local))
                Art.Sparkle(_root, new Vector2(local.x - _root.rect.xMin, _root.rect.yMax - local.y), tint, count, spread);
        }

        // Ripple of pulses across a board, ordered by distance from a corner.
        private void WinWave(RectTransform board, float spacing = .028f)
        {
            if (board == null || MotionInstant) return;
            for (int i = 0; i < board.childCount; i++)
            {
                var child = board.GetChild(i) as RectTransform;
                if (child == null) continue;
                float order = (child.anchoredPosition.x - child.anchoredPosition.y) / 120f;
                UiMotion.Pulse(child, Mathf.Max(0, order) * spacing);
            }
        }

        // Screen entrance: content slides in from the travel direction.
        private void ScreenEnter(int direction)
        {
            if (MotionInstant) return;
            var group = UiMotion.Ensure<CanvasGroup>(_root.gameObject); group.alpha = 1;
            UiMotion.Fade(_root, .22f);
            UiMotion.Slide(_root, new Vector2(direction * 70, 0), .24f);
        }

        // Short, crisp vibration on Android (milliseconds); no-op elsewhere.
        private void Haptic(int milliseconds)
        {
            if (!_haptics || UiMotion.Reduced && milliseconds < 20) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                            using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, -1))
                                vibrator.Call("vibrate", oneShot);
                        else vibrator.Call("vibrate", (long)milliseconds);
                    }
                }
            }
            catch (Exception) { }
#endif
        }
    }
}
