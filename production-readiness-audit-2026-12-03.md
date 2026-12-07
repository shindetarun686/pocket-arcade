# Production-readiness audit — PocketArcade Android (2026-12-03)

Scope: release build configuration, analytics initialisation, Android permissions, privacy disclosures and the 10 analytics events.

The audit is read-only. No production APK or AAB was built, signed or published.

Evidence comes from:
- the project sources;
- the development APK `Builds/AndroidFirebaseTest/PocketArcadeOffline-firebase-test.apk` (same Firebase setup as release);
- a physical-device run on a realme RMP2204 (Android 14);
- the automated tests run today.

## Update (same day): B3, B4 and B5 resolved

These are user decisions, now implemented and verified on a development build installed on the realme tablet.

**B3, version.** The release route `BuildReferenceReview.Android` now sets `1.0.0` with version code **12**, written to `Builds/AndroidSetupReview/PocketArcadeOffline-1.0.0.apk`. Code 12 continues after the last review build (11).

**B5, advertising ID.** The new `Assets/Plugins/Android/LauncherManifest.xml` is Unity's default launcher manifest plus the opt-out:
- removes `AD_ID`, `ACCESS_ADSERVICES_AD_ID` and `ACCESS_ADSERVICES_ATTRIBUTION` with `tools:node="remove"`;
- adds `google_analytics_adid_collection_enabled=false`.

Gradle is unchanged. The rebuilt APK's merged manifest confirms the three permissions are gone and the flag is `false`. Signature and 16 KB alignment pass, and Firebase still initialises on the device.
- The install-referrer permission stays. It is campaign attribution, not the advertising ID; declare it, or remove it later if unwanted.

**B4, footer.** The Settings footer now reads **"Pocket Arcade · plays offline · usage analytics, no ad tracking"**. It renders on two lines on the tablet.

**Still open:**
- B1, upload keystore;
- B2, AAB route;
- B6, consent defaults and privacy-policy URL;
- B7, DebugView with the device online.

## Verdict: **not ready for production**

The code and analytics are working, but **7 blockers** remain in signing, packaging, versioning, privacy and GA4 verification. Every blocker needs a decision or credentials from you: a keystore, a version, privacy wording, consent policy, or a device on Wi-Fi.

## Blockers

| # | Area | Finding | Smallest safe fix |
|---|---|---|---|
| B1 | Signing | The release route `BuildReferenceReview.Android` sets `useCustomKeystore = false`, so it signs with Unity's **debug** key. There is no keystore in the project. | Create an upload keystore and keep it outside the project. Pass its path, alias and passwords through environment variables in the release route. Enrol in Play App Signing. |
| B2 | Packaging | `buildAppBundle = false`. The route produces an APK, but Google Play requires an **AAB** for new apps. | Turn on `EditorUserBuildSettings.buildAppBundle` in a production build route. Keep the APK route for sideload testing. |
| B3 | Versioning | Version is hard-coded to `0.5.9` / code `11`, with the output name `…-0.5.9-setup.apk`. These are left over from the old package's review builds. | Choose the launch version (for example `1.0.0`, code `12`) and the output name. |
| B4 | In-app disclosure | The Settings footer says **"Pocket Arcade · offline · no ad tracking"** (`PocketArcadeApp.ReferenceSettings.cs` around line 287). With Firebase, the app sends analytics when online and collects the **advertising ID by default**, so the text is now inaccurate. | Either disable ad-ID collection (B5) and reword the footer, for example "Pocket Arcade · plays offline · anonymous usage analytics", or remove the claim. Add a "Privacy Policy" link. This is a UI text change and needs your approval. |
| B5 | Permissions | Firebase Analytics merges in `com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION` and the install-referrer permission. The app has no ads. | Add a small manifest override in its own `.androidlib`, leaving Gradle untouched. It should set `<meta-data android:name="google_analytics_adid_collection_enabled" android:value="false"/>` and remove the AD_ID and AdServices permissions with `tools:node="remove"`. Otherwise, declare advertising-ID use in Play Console. |
| B6 | Consent / privacy policy | The bridge calls `SetAnalyticsCollectionEnabled(true)` unconditionally. There are no consent-mode defaults in the manifest, no consent prompt and no privacy-policy URL. | With your privacy owner, decide whether EEA/UK users need opt-in. At minimum, set consent defaults in the manifest: `google_analytics_default_allow_ad_storage`, `_ad_user_data` and `_ad_personalization` set to `false`. Publish a privacy policy and link it in the app and the store listing. |
| B7 | GA4 ingestion | The device test showed all 10 events reaching the SDK, but the tablet was **offline**, so nothing was uploaded. DebugView and GA4 are **unverified**. The Firebase ↔ GA4 566999004 link is also unconfirmed. | Connect the tablet to Wi-Fi, replay a short session and confirm in DebugView. Check the link under Firebase Project settings → Integrations. |

## Area results

### Release build configuration
| Check | Result |
|---|---|
| Application ID | PASS: `com.ezygamers.offlinegame` in ProjectSettings, `Configure()` and the APK verifier. `check-android-config` passes. |
| Target / min SDK | PASS: target 36, which meets Play's API 35+ requirement. The release route uses min SDK 25; `Configure()` uses 26 for the dev routes. That inconsistency is harmless, but pick one. |
| ABIs | Release: ARMv7, ARM64, x86_64 (64-bit requirement met). 16 KB alignment has only been verified on the arm64 test APK. Re-run zipalign `-P 16` on the release artifact. |
| Debuggable / dev flags | PASS: the release route uses `BuildOptions.None`. `POCKET_ARCADE_DEVELOPMENT_PREVIEW` is set only on web and Windows preview routes. |
| Minify / ProGuard | Disabled (`AndroidMinifyRelease 0`), so there is no R8 risk to Firebase or Unity reflection. |
| Firebase gating | PASS: all three Android routes add `POCKET_ARCADE_FIREBASE` through `FirebaseAndroidDefines()`. The build stops if the config is missing or registered for the wrong package. |
| Signing / AAB / version | **FAIL**: see B1–B3. |
| Gradle | EDM4U sections only (5 Firebase / Play-services dependencies, AndroidX + Jetifier). The launcher template is unchanged, with release lint off. |

### Analytics initialisation
| Check | Result |
|---|---|
| SDK | PASS: official Firebase App / Analytics 14.2.0 and EDM4U 1.2.190, hash-pinned. The bridge compiles (`Compile-FirebaseBridge`). |
| Device start-up | PASS: logcat shows `FirebaseApp initialization successful` and `App measurement initialized` for the package, with no FA / Firebase warnings or errors and no bridge failure warning. |
| Ordering / safety | The sink is configured first in `Awake`; events queue until `CheckAndFixDependenciesAsync` succeeds. If initialisation fails, gameplay continues and the queue is bounded at 200. |
| Duplicates / timers | PASS: there is one dispatch point and one session timer. The 60-game Unity test shows the same 304 events as before the SDK was added. |

### Android permissions (merged manifest)
- **Needed:** INTERNET and ACCESS_NETWORK_STATE (analytics upload), WAKE_LOCK (Firebase scheduling), VIBRATE (game haptics).
- **Questionable for an app without ads:** AD_ID, ACCESS_ADSERVICES_AD_ID, ACCESS_ADSERVICES_ATTRIBUTION and the install-referrer permission. See B5.
- **Not a manifest permission:** `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` is an app-private signature permission that AndroidX adds automatically. It needs no disclosure.

### Privacy disclosures (Play Data safety, to be confirmed by your privacy owner)
With the current configuration the app **collects** the following:
- **App activity:** app interactions, meaning gameplay events.
- **App info and performance:** possibly, through Firebase's automatic diagnostics.
- **Device or other IDs:** the Firebase app-instance ID, plus the **advertising ID unless B5 is fixed**.

Data is encrypted in transit. Firebase processes it as Google's service. The app needs a deletion-request route; Analytics data can be deleted by app-instance ID through GA4 user deletion.

The current in-app text contradicts this (B4).

**Target audience:** if the store listing targets children under 13, the Families policy restricts the advertising ID and analytics SDKs. Confirm the audience.

### The 10 events
| Event | Unit tests | 60-game Unity test | Device (realme, logcat) | DebugView / GA4 |
|---|---|---|---|---|
| select_content | PASS | PASS (60 games) | PASS ×3 | unverified (offline) |
| game_start | PASS | PASS | PASS ×3 (single, vs_friend; difficulty easy) | unverified |
| level_start | PASS | PASS | PASS ×6 (incl. level 1→2, after restart, after draw) | unverified |
| level_end | PASS | — | PASS ×3: win (level 1, 22 s), loss (score 0, 32 s), draw (28 s) | unverified |
| game_exit | PASS | PASS (60 games) | PASS ×3 (back, menu, back) | unverified |
| game_restart | PASS | PASS (no event when restart is cancelled) | PASS ×1 (39 s) | unverified |
| hint_used | PASS | — | PASS ×1 | unverified |
| tutorial_begin | PASS | — | PASS ×1 | unverified |
| post_score | PASS | — | PASS ×1 (score 0) | unverified |
| game_play_time | PASS | PASS (60 games, once per session) | PASS ×3 (exit 91 s / 1.52 min, loss 42 s, exit 41 s) | unverified |

Every event on the device carried the expected parameters and one `game_session_id` per session. The "Level Failed" offer stage logged nothing; only the final stage logged the loss.

## Non-blocking notes
1. **Firebase desktop config:** `Assets/StreamingAssets/google-services-desktop.json` (generated by Firebase) ships in every build, including WebGL and Windows. Android already carries the same key in its resources, but keep it out of public web builds.
2. **Known analytics gaps** (from `analytics-ga4.md`):
   - Leaving during the 0.4–2 s result delay in some duel games produces `game_exit` without a `level_end`.
   - A session is lost if the OS kills the app in the background.
   - Idle foreground time counts as play time.
3. **Test tablet:** it still has the Firebase debug properties set. Remove them after verification (`setprop debug.firebase.analytics.app .none.`).
4. **GA4 property settings:** set data retention, register the custom definitions (listed in `analytics-ga4.md`) and choose key events.
5. **Device coverage:** physical testing has covered one device and 3 of 60 games. The other 57 are covered by the automated Unity Play Mode session test only.

## Tests run for this audit (all PASS)
- `check-android-config.cjs`
- `check-analytics-hooks.cjs`
- `check-module-inventory.cjs`
- `Test-GameAnalytics.ps1` (56,163 assertions)
- `Compile-FirebaseBridge.ps1`

Earlier today, after the SDK was installed: `Compile-WithoutEditor`, `Test-AllModels` (6,869,013 assertions), `Test-UnityUI` (60 games, 304 events), and the development APK build with signature and 16 KB checks.

## Suggested order to reach release
1. Decide B3 (version), B4 (wording) and B5 / B6 (ad ID and consent). Write and host the privacy policy.
2. Implement B4 and B5 (small, isolated changes), then re-run all tests.
3. Provide the upload keystore (B1) and add an AAB production route (B2).
4. Verify DebugView with the device online (B7).
5. Build the release AAB and verify signing, 16 KB alignment and the manifest. Run an internal-testing track on Play before production.
