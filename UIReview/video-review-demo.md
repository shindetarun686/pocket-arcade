# Video-based playable review demo

Delivery is ready at [playable demo](http://127.0.0.1:4176) and [side-by-side comparison](http://127.0.0.1:4176/review.html), on this Windows PC while `Serve-VideoReview.cjs` is running.

Final WebGL build succeeded at `2026-11-19T11:20:24.1299736Z`, 59,517,885 bytes reported by Unity. Browser interaction checks pass on this exact build. The rendered volume-slider handle additionally passes a bitmap aspect-ratio regression check (33 x 33 pixels). Build details are in `Builds/VideoReviewWeb/build-summary.json`; captures and check results are in `UIReview/video-review-demo/`.

This review uses `Screen_Recording_20261120_114731.mp4` as the reference. See [recording evidence](original-recording-review.md) for timestamped frames and coverage.

## Review scope

The review-specific build includes the same 20 existing game routes. Updated visual screens are the launcher, settings, and Water Sort. Remaining games retain their existing gameplay presentation. The user will review this pilot before wider visual rollout.

- Cream launcher surface, white header, pink menu icon, tall rounded two-column cards, thick white borders, left-aligned titles and underlines, scroll navigation.
- Settings with a working volume slider and sound/vibration toggles. Reduce-motion preference is provided for the new pouring animation. Optional colour symbols retain the non-colour identification aid. Only functioning settings are shown.
- Dark plum Water Sort page, white circular navigation/restart controls, difficulty/level heading, refined glass contours, saturated liquid bands, lifted selection, animated pouring, gold undo/hint controls, hint counter and functional spare-tube action.
- Existing model methods handle legal moves, hints, undo, levels, saves and spare-tube unlocks. Completion records and next-level progression are retained. Visual timing is a review choice rather than a measured original animation duration.

The implementation uses Unity uGUI and custom mesh graphics. UI/UX Pro Max guided touch spacing, control feedback, and reduced-motion handling. The recording supplies the screen-specific visual direction.

## Isolation

Presentation hooks activate only with `POCKET_ARCADE_VIDEO_REVIEW`. Normal builds keep their existing launcher/settings/Water Sort rendering. The review has separate product/company names and a separate localhost origin. No APK is rebuilt by this workflow.

Main files:

- `Assets/Scripts/PocketArcadeApp.VideoReview.cs`
- `Assets/Scripts/ReferenceTubeGraphic.cs`
- `Assets/Editor/BuildVideoReview.cs`
- `Assets/WebGLTemplates/VideoReview/index.html`

Build entry: `PocketArcade.Editor.BuildVideoReview.Web`, target WebGL. Output: `Builds/VideoReviewWeb`. Start `node Serve-VideoReview.cjs` from the Unity project for `http://127.0.0.1:4176`.

## Verification

- Game and Editor scripts: compile passed.
- Module inventory: 20 unique executable modules passed.
- Sort/dots models: 91,214 assertions passed.
- Interactive browser verification and actual captures: see [checks](video-review-demo/checks.json) and the [original/Unity comparison](video-review-comparison.html). The checks cover a valid pour, undo, hint, settings/menu routes and phone viewport fit; they do not certify complete playthroughs of all games.

## Differences remaining for review

- The existing independent card illustrations are reused inside the reference-inspired layout. Original character art and complete banner compositions are not reproduced pixel for pixel.
- Water Sort uses the existing level/difficulty/save data. Tube and colour counts can differ from the recording's Medium Level 1. The view renders actual model contents rather than inventing matching-looking containers.
- The locked spare's existing confirmation unlock is retained. The recording's rewarded-video badge is omitted because no rewarded-ad service is implemented here.
- Skip and help remain available as text controls. Those placements are review choices not established by the recording.
- Results and confirmation dialogs use existing working components; the recording does not show their original equivalents.
- Exact original font assignment, texture noise and animation timing are unverified. Only one original aspect ratio is recorded.
- There is no original gameplay evidence for the other 19 modules in this recording.
