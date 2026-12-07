# Original difficulty motion analysis — 24 November 2026

## Evidence

- Recording: `C:\Users\shind\Downloads\Screen_Recording_20261124_110231.mp4`
- SHA-256: `f984695fe408404384c422aa49fa06e6683a03cc24adcd716bbe2444b7b268a`
- Decoded dimensions: 720 × 1612; reported 23.999 FPS; 644 frames; estimated 26.834 s.
- Sequential 0.25 s samples, manifest and six contact sheets: `original-recordings-20261124/110231/`.
- Packaged resource declarations independently identify separate Easy, Medium/Normal, Hard, Extra Hard and Ultra Hard label/face/slider objects. The video establishes their runtime presentation; declarations alone do not establish motion.

## Observed interaction

The control is continuous, not a set of instant buttons. While the finger drags:

1. The white handle follows the finger and the coloured fill grows continuously.
2. The active tint blends through green → amber → coral → blue-violet → magenta.
3. The previous difficulty label moves/fades upward while the next label rises from below. Both are visible during the hand-off.
4. The face changes reaction with the difficulty: cheerful Easy, flatter Medium, horned/angry Hard and Extra Hard, then the crowned/spiked Ultra Hard face.
5. The face colour changes with the same progress as the rail and Play button. The reaction hand-off is visually soft rather than a single-frame sprite replacement.
6. Level text changes only with the selected mode; gameplay is not shown in this recording.

The visible passes are input-paced rather than fixed-duration animations: Easy→Medium is approximately 4.5–7.3 s, Medium→Hard approximately 8.3–11.8 s, Hard→Extra Hard approximately 12.5–16.3 s, and Extra Hard→Ultra Hard approximately 17.0–20.0 s. These durations mostly reflect the user's slow drag and must not be copied as mandatory tween lengths.

## Implemented interpretation

- The shared setup slider is now continuous during drag. Save/profile selection commits on release, so a half-drag cannot switch or overwrite a game profile.
- Adjacent labels use a clipped vertical carousel and crossfade.
- Two independently rendered face reactions overlap, crossfade, scale and tilt slightly according to drag progress.
- Rail, handle centre and Play button use the same interpolated tint.
- Rapid input replaces the current visual state directly; correctness does not depend on an animation-complete callback.
- Reduced Motion rounds presentation to the nearest reaction and removes the interpolated motion.
- The existing approved four gameplay tiers remain Easy, Medium, Hard and Extra Hard. The video proves a fifth original Ultra Hard visual state, but it does not define working Ultra Hard rules for all twenty reconstructed games, so this pass does not silently add a fifth gameplay profile.
- Extra Hard now uses the video's blue-violet family rather than the Ultra Hard magenta family.

## Runtime verification

- Unity WebGL `0.5.3-web-preview` built successfully at `2026-11-23T05:58:05.0754482Z`, 57,070,009 bytes.
- The localhost preview is `http://127.0.0.1:4179/` while the loopback server remains running.
- The browser test completed at `2026-11-23T06:01:15.097Z`: twenty playable routes, eighty setup states, settings, Water/Nuts transfer and undo, and the new in-drag intermediate reaction all passed with zero browser errors or failed requests.
- The first two-face crossfade prototype was rejected after its midpoint capture showed doubled eyes. The delivered version uses one coherent layered face and continuously changes colour, eyelids, mouth angle, horn opacity, scale and tilt.

## Visual comparison

| Evidence | Image |
| --- | --- |
| Original Easy→Medium transition at 5.25 s | [Original transition](difficulty-motion-review/original-easy-medium-transition.png) |
| Current actual WebGL intermediate drag state | [Pocket Arcade transition](difficulty-motion-review/pocket-arcade-easy-medium-transition.png) |

The images are comparable interaction states, not pixel-identical timestamps. The original was sampled from a finger-driven continuous drag; the current capture was taken during an automated continuous pointer drag.

## Unknowns

- Exact original easing curves, animation clips and per-layer keyframes were not recovered from the video.
- Finger coordinates and touch events are not recorded as structured data; time ranges are visual estimates from sequential decoded frames.
- The video does not show keyboard/controller behavior, reduced-motion behavior, release snapping, or gameplay consequences for each tier.
- The recording shows Nuts and Bolts only. The clone applies this shared setup reaction to all twenty games because they use the same setup component, but original per-game exceptions remain unknown.
