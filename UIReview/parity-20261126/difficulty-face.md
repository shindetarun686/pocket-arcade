# Setup screen: difficulty face and slider "blink" (parity pass 2026-11-26)

User request: "improve that difficulty face and match it to the original, and that bar also should blink like original".

Labels: [O] observed in a recording of the original app, [D] APK data (UnityPy on `analysis-input/reference/resources/data.unity3d`), [I] inferred, [?] unknown.

## Evidence used

- Recordings: `Screen_Recording_20261122_123528.mp4` (4-stop slider; idle Medium 5.8-8.1 s, full drag Easy to Extra Hard 10.4-14.3 s), `Screen_Recording_20261122_124345.mp4` (5-stop slider; idle Hard 2.2-3.3 s, drag 3.3-6.1 s), and the setup openings in the other `Screen_Recording_20261124_*` and `WhatsApp Video 2026-11-24 *` clips (all idle on Medium or Easy). Frames were read every frame (about 42 ms at 24 fps) with OpenCV `CAP_PROP_POS_MSEC`.
- APK: the `GameDifficultySlider` tree in `level1` (sliders, `SliderHandleBackground` and its `Scala` component), the three face rigs `DifficultyEmojiFace`, `...ExtraHard` and `...UltraHard` (SpriteRenderer sprite, colour, sorting order, flipX, sprite pivot, texture-rect offset), and the clips `DifficultyEmojiAnimation`, `...ExtraHard` and `...UltraHard`, including the Hermite key slopes.
- Ultra Hard is in no recording. Its face is built from [D] only.

## Contact sheets (this folder: `difficulty-face/`)

| File | Content |
|---|---|
| `face-tiers-original-before-new.png` | Row 1: original frames for Easy, Medium, Hard and Extra Hard [O]. Row 2: our web build before this pass (`Logs/setup-web-playtest/118_RINGSORT-setup-tier-N.png`). Row 3: a PIL mock of the new rig parameters, including Ultra Hard. |
| `face-middrag-original-vs-new.png` | Four original mid-drag frames (stop value 1.66, 2.07, 2.78 and 2.97) against the mock at the same slider value, with the new tint easing. |
| `knob-blink-original-vs-new.png` | Thirteen original knob crops over one second of idle (1:1) against the mock of `ReferenceKnobPulse` at the same phase. |
| `rigmock.py`, `sheets.py`, `knob2.py` | The mock renderer (it mirrors the C# tables), the sheet builder and the knob measurement script. |

The mocks are PIL renderings of our parameters, **not** captures of a Unity build. No Unity or web build was run in this pass.

## Element table

| Element | Original (evidence) | Ours before | Status |
|---|---|---|---|
| Face disc size and position | White disc about 230 px, centre (360, 658) on 720 x 1612 [O]. `Outline_White` 10.24 x 10.5 x root 0.8 = 86 canvas units = 231 px [D] | 230 px at y 658.5 | match |
| Ring stack | White ring 107.5 u, black ring 85.8 u, fill 64.4 u (`Cerchio_1024_Bucato` / `Cerchio_1024`) [D] | same values | match |
| **Layer order** | Sorting order: `Outline_White` 5, `Crown_White` 6, horns and `Crown_Black` 7, `Outline_Black` 10, fill 15, eyes 22, pupils 23, masks 26, mouth, nose and brows 29 [D]. The horns cover the white rim and run into the black ring [O] (Hard and Extra Hard frames) | Horns and crown were drawn **under** the white disc, so the white rim cut every horn off from the black ring. They looked like separate "bear ears" with white gaps. | **fixed** |
| **Horn sprite placement** | `DifficultyEmoji_Horn` has a 256 px square rect at scale 30. Its trimmed 240.9 x 251.8 texture sits +15.08 / +1.08 px into the rect, so the image centre is 7.5 px right of and 1 px below the pivot [D]. The right horn uses flipX [D]. | The trimmed image was centred on the pivot, so it sat about 2.3 u off and rotated about the wrong point. | **fixed** |
| Horn poses | Position (11.8, 5.7) for Easy and Medium, (35.2, 19.2) for Hard and Extra Hard, (31.9, 1.9) for Ultra Hard. Angle 0 up to Hard, -30 deg at Extra Hard, -60 deg at Ultra Hard (left horn; the right is mirrored). The 3-stop clip has no horn rotation [D] | Same key values, but one smoothstep table was used for every rig. | **fixed** (curve per rig) |
| Eye lid masks (`Mask_Top`) | Hermite keys with their stored slopes: x 9.8 / 12.1 / 11.1 / 10.5, y 17.5 / 9.8 / 7.8 / 5.5. Angle at Medium is **-11.89 deg in the 3-stop clip** and **-7.96 deg in the 4- and 5-stop clips**. Hard is -26.88 deg and Extra Hard is -44 deg [D]. | One table for all rigs (-7.96 deg at Medium on 3-stop games). Smoothstep between keys instead of the stored slopes. | **fixed** |
| Mouth | Position keys (-6, -21.3), (0, -22.4), (6, -21.3), (0.7, -18.7). Angle 0, 15.86, 35.9 and 196.5 deg (the clip turns **+160 deg** from Hard to Extra Hard) [D] | End angle stored as -163.48 deg, so during a drag the mouth spun the wrong way, through about -199 deg. | **fixed** |
| Pupils and lower lid masks | Pupil (1.6, 2.2) -> (0, 1.7) x 2.3. Bottom mask scale 1.82 -> 0.722 [D] | same values | match (Hermite now used) |
| Ultra Hard brows | `Impatto` sprite, **black**, pivot (0.5, -0.5), base angle +30 deg / -30 deg. It moves from (∓17.8, 26.4) at scale 1, hidden inside the black ring, to (0, 0) at scale 4.81. This forms a black V wedge on the forehead [D] | Tinted with the face colour, faded by alpha, centred on the transform (pivot ignored), and the left brow used the wrong angle sign. | **fixed** [D only; not recorded] |
| Ultra Hard crown and nose | `Crown_White` (46.4 x 28 u) rises from y 24.4 to 52.3 and `Crown_Black` (32.9 x 21.8 u) from 16.9 to 44.8, both under the black ring. The nose (mouth sprite, 14.6x, 14.61 deg) scales up from 0 [D] | The crown was under the white disc and faded by alpha. Our Ultra capture showed a broken white veil hanging below the face. | **fixed** [D only] |
| Rig per stop count | `DifficultyEmojiFace` for 3 stops, `...ExtraHard` for 4 and `...UltraHard` for 5. The 3- and 4-stop rigs have no crown, brows or nose [D] | One rig for every stop count | **fixed** (`ReferenceDifficultyFaceSlot.Tiers`) |
| Slider-to-clip mapping | The face changes continuously with the knob position [O]. Stop n = clip time n x 0.5 s. Ultra Hard = 2.0167 s (last key) [D] | same | match. The exact sampling law between stops is [I]. |
| Face idle animation | **None.** Over 1.3 s of idle the face pixels do not change (mean frame difference 0.00) [O] (123528, 6.7-8.0 s). No eye blink and no bob. | none | match |
| **Face reaction on tier change** | **None.** While dragging through all four stops, the white disc keeps exactly the same extents: row y 700 spans x 254-466 and the bottom stays at y 772 in every frame from 10.3 to 13.5 s [O] | Scale pulse of +3.5 % and a 2 deg tilt between stops (independent design) | **fixed** (removed) |
| **Tint easing while dragging** | The face fill and knob centre follow weight about u² of the way between stops, in both directions. Pairs of (knob fraction u, colour weight): 0.50 -> 0.27, 0.66 -> 0.48, 0.77 -> 0.61, 0.87 -> 0.81, 0.96 -> 0.93 [O] (123528, 10.4-14.2 s) | smoothstep (0.50 -> 0.50) | **fixed** (u²) |
| Tier colours | Easy #31B743, Medium #FFA907, Hard #FF5F57, Extra Hard #545DBB/BC, Ultra Hard #B4368F (slider `_color*`) [D]. Measured fill colours: Medium (253,168,5), Hard (252,94,88), Extra Hard (86,90,188) [O] | same | match |
| **Knob "blink"** | `SliderHandleBackground` has a `Scala` component: isPlaying 1, scalaFinale 1.1, velocita 1, timeIndipendent 1, curve 0 -> 1 (0.5 s) -> 0 (1 s) with flat tangents [D]. Measured ring diameter 125 -> 137 -> 125 px (x 1.096), centre disc 66 -> 71 px. Peaks at 6.32 and 7.29 s, troughs at 6.78 and 7.78 s, so the **period is 1.0 s**. It starts when the screen opens (5.82 s) [O]. Only the knob pulses: a per-pixel variance map over the idle second shows change only at x 213-348 (the knob) [O]. The centre colour stays constant at (202,134,4) [O]. | none | **fixed** (`ReferenceKnobPulse`) |
| Knob blink while dragging | The scale holds during a drag (125 px in 124345 at 3.3-5.3 s; 130-131 px in 123528 at 10.4-14.2 s) and the breathing carries on once the knob settles [O]. Exactly when it resumes (at the end of the glide, or about 10 px before it) is [I]. | n/a | fixed: pauses while a finger is down or the settle glide is active, then continues from the same phase [I] |
| Knob press tint | Slider `m_Transition` 0 (none) [D] | Knob tinted on highlight and press ((.96,.95,1) and (.88,.85,.94)) | **fixed** (transition None) |
| Knob size | Ring 46.2 u = 124 px, centre 24.1 u = 65 px, centre = tier x ~0.79 [D/O] | 123 px / 66 px, x 0.8 | match (within 1 px) |
| Track and fill blink | No pulse or glow on the rail or fill [O] (variance map) | none | match |

## Code changes

- `Assets/Scripts/ReferenceSetupGraphics.cs`
  - `ReferenceDifficultyPortrait` rewritten in place with the same layer names (`Original.*`). Sibling order now equals the original sorting order. The pose tables are now the per-rig Hermite keys with slopes, plus the baked rotation curves resampled every 0.125 s. Horn texture offset and flipX, brow pivot (0.5, -0.5) and black colour, and the crown, brows and nose only on the 5-stop rig. `Show(...)` takes a `tiers` argument.
  - `ReferenceDifficultyFaceSlot`: new `public int Tiers = 5`, passed to the portrait. The `Show` signature is unchanged, so `ReferenceWoodenBlocks` still compiles and behaves the same.
  - `ReferenceDifficultyHitArea`: new `Pulse` field. Pointer down and up set `Pulse.Held`.
- `Assets/Scripts/ReferenceSetupSlider.cs`: new `ReferenceKnobPulse` (scale 1 -> 1.1 -> 1, smoothstep halves, 1 s, unscaled time; paused while held or while settling; scale 1 under `UiMotion.Reduced`). `ReferenceSetupSettle` gains `Active`.
- `Assets/Scripts/PocketArcadeApp.ReferenceLobby.cs` (face and slider block only):
  - face slots get `Tiers`
  - the face scale and tilt reaction are removed
  - tint easing is `u*u`
  - `slider.transition = None`
  - a `ReferenceKnobPulse` sits on `Difficulty.SelectedHandle`, enabled only when `!MotionInstant` (so automated captures stay static), and is wired to the settle and to every `Lobby.Option.<i>` hit area
- UI names used by tests are unchanged: `Lobby.DifficultyFace`, `Lobby.DifficultySlider`, `Lobby.Option.<i>`, `Lobby.DifficultyLabel*`, `Difficulty.*`. No test or `VerifyPocketArcade.cs` change is needed.

## Assets

No new asset imports were needed. Every sprite the original rig uses is already in `Assets/Resources/ReferenceUI/`: `DifficultyOutline` (Cerchio_1024_Bucato), `DifficultyFill` (Cerchio_1024), `DifficultyEye` (Cerchio_128), `DifficultyQuad`, `DifficultyHorn` (identical to `DifficultyEmoji_Horn`), `DifficultyMouth` (identical to `DifficultyEmoji_Mouth`), `DifficultyEyebrow` (Impatto) and `BackgroundCrown`. Redistribution rights for these original assets are still not established.

## Not changed / cross-area notes

- Ultra Hard **label** colour: the original text is `#CC219A`. Our `ReferenceDifficultyColors[4]` = `#B4368F` is the slider `_colorUltraHard` and is correct for the face and knob. The label shares that array (`Lobby.DifficultyLabel.4`). The label owner should use `#CC219A` for the text only [D].
- The **PLAY** button colour also uses the shared `tint`, so it now eases by u² while dragging, like the original face and knob. The PLAY mid-drag colour itself was not measured.
- Ultra Hard face, crown, brows and nose come from APK data only, because no recording shows Ultra Hard.

## UI/UX checklist

- Touch targets: full-height stop buttons (about 124 px tall) are unchanged.
- Feedback: the knob breathing is the original idle cue. The press tint was removed because the original has none.
- Reduced motion: no idle loop under `UiMotion.Reduced` or `MotionInstant`. The face never had an idle loop.
- Motion timing: 1 s loop, ±5 % around the mean scale, unscaled time.
- Contrast and colours: unchanged.

## Verification

- `powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1`: PASS (warnings only, none of them new in these files).
- Not run, as the brief requires: Unity, Test-UnityUI, web or APK build. The new face and pulse still need a WebGL capture to confirm them in the engine.
