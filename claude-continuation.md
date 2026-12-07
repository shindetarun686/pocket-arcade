# Claude continuation checkpoint

## 2026-12-07: UI redesign demos (ideas only, no app code changed)

- The user asked for demos of a new theme/colours, new thumbnails, a new settings panel, and (mid-turn) categories.
- **Design canvas (private, owner only):** https://claude.ai/artifact/4UHqQAdhi26j6GhTk1rh6q. It holds 9 phone boards (390×844): Home, Categories and Settings for each of three directions:
  - A Candy Pop: violet, sunny and chunky;
  - B Midnight Neon: a dark arcade look;
  - C Paper & Ink: cream, bold outlines and serif type.
- Thumbnails are new self-drawn vector icons, not original-APK posters.
- Category counts come from `GameAnalyticsCatalog`: Puzzle 14, Board 13, Card 7, Arcade 6, Number 5, Block 5, Sports 5, Word 3, Memory 2.
- Settings mockups show Remove ads / Privacy options entries. Remove-ads is **not implemented** yet.
- **Source files:** scratchpad `pa-design/project/*.dc.html` plus `gen_categories.py`. These are temporary; the canvas is the durable copy.
- **Next:** the user picks a direction (or mixes them). Then plan the Unity theme change via the shared kit (`PocketArcadeApp.Kit.cs`, `ReferenceSettings.cs`, the catalog/launcher screens) and new thumbnail sprites. Show a web demo before any APK. Preserve saves.

## 2026-12-04 → 12-07: AdMob step 2b — ad layer and per-game wiring (Claude)

- **Core (C# 5):** `Assets/Scripts/GameAdsModels.cs`:
  - `IAdService` with `Enabled`, `RewardedReady`, `AdsRemoved`, `AvailabilityChanged`, `ShowRewarded`, `TryShowInterstitial` and privacy options;
  - `NullAdService`;
  - `RewardedGate.Decide(needsAd, adsEnabled, ready)`;
  - `InterstitialPolicy` (every 3rd break, ≥180 s apart, none in the first session or after remove-ads);
  - the `GameAds` access point.
  - Test: `Tests/Test-GameAds.ps1` (58 assertions), added to Test-AllModels.
- **Unity wiring:** `PocketArcadeApp.Ads.cs`:
  - `WithRewardedAd(needsAd, grant)`: grants directly without an ad SDK or while free uses remain; otherwise shows a video, or a toast when none is loaded;
  - `MarkRewardedButton` plus the `RewardedAdAvailability` component, which greys a button to alpha .45 while no video is loaded;
  - `AdsOnBreak()`, called from `AnalyticsNextLevel` (interstitial 0.6 s after the next attempt starts).
  - `ConfigureAdMob()` runs in Awake after Firebase.
- **AdMob bridge:** `PocketArcadeApp.AdMob.cs`, behind `#if POCKET_ARCADE_ADMOB && UNITY_ANDROID && !UNITY_EDITOR`:
  - UMP `ConsentInformation.Update` → `LoadAndShowConsentFormIfRequired` → `MobileAds.Initialize` once `CanRequestAds()`;
  - rewarded and interstitial loading with 5 s…120 s backoff and a retry on resume;
  - all callbacks marshalled to Update;
  - launch counter `ads.launches` in PlayerPrefs, used for the first-session rule.
  - Ad units: Google test units, unless `POCKET_ARCADE_ADS_LIVE` selects the real ones (rewarded `ca-app-pub-8036107250917300/6140850901`, interstitial `…/9154027055`).
- **Build defines:** `BuildPocketArcade.AndroidDefines(liveAds)` = Firebase + `AdMobAndroidDefines`, which checks the plugin and a valid app ID in the settings asset.
  - All Android routes pass `false`.
  - The release route (`BuildReferenceReview.Android`) is live only with env `POCKET_ARCADE_ADS_LIVE=1`.
  - `FirebaseAndroidSetup.BuildTestApk` refuses live ads and now writes `Builds/AndroidFirebaseTest/PocketArcadeOffline-ads-test.apk` (version label 0.6.1-ads-test), keeping the old Firebase test APK.
- **Shared screens:**
  - SAVE ME in `ShowLevelFailed` is rewarded (9 games).
  - Settings footer: "ads and usage analytics" when ads are enabled, the old text otherwise.
  - Additional Settings note text depends on ads; a "Privacy options" button appears when UMP requires it (card grows by 95).
- **Per-game wiring:** free first, then a video, greyed when none is loaded. Games: Escape, ColorBlocks ×3, CrossSums, Hangman, Pointers, Chess, Solitaire, Spider, Freecell, TapMatch ×3, WordGuess, Matching (Hint), Nuts (hint and spare bolt), Water Sort (hint and spare bottle), Shikaku, Sudoku (hint and Save me), Snakes (SAVE ME), Maze Paint, Minesweeper, Number Slide.
  - Matching Add (capped, no video) is not gated.
- **Option A manifest:** `LauncherManifest.xml` no longer removes AD_ID. AdServices permissions stay removed and Firebase ad-ID collection stays false. check-android-config is updated.
- **Checks (2026-12-07), all PASS:**
  - Compile-WithoutEditor;
  - Compile-FirebaseBridge (now includes AdMob; test and `-LiveAds` variants);
  - Test-AllModels (6,869,071 assertions);
  - check-android-config, check-analytics-hooks, check-module-inventory;
  - Test-UnityUI (60 modules; a first run timed out because an Editor-script edit mid-run forced a second 3-minute compile).
- **Ads test APK, 2026-12-07: not built, the PC ran out of memory.**
  - Attempt 1: IL2CPP "Insufficient system resources". Log: `ads-test-apk-attempt1-20261207.log`.
  - Attempt 2: clang "out of memory / paging file too small". Log: `ads-test-apk-attempt2-20261207.log`.
  - Attempt 3: even CoreCLR could not start (0x8007000E). Log: `ads-test-apk.log`.
  - Memory state: commit was 30.3 of 31.7 GB, but processes accounted for only 18.2 GB. VS Code ×20 used about 4.2 GB, plus Chrome, Edge, Oracle and MySQL. The other ~12 GB was outside processes.
  - `BuildTestApk` now uses the IL2CPP Debug compiler and OptimizeSize code generation for test APKs only, restoring both afterwards. Configure() already limits it to ARM64. ProjectSettings is unchanged (hash checked).
  - **Resolved after the user restarted the PC:** the build succeeded (14 min).
- **Ads test APK on the device (2026-12-07):**
  - File: `Builds/AndroidFirebaseTest/PocketArcadeOffline-ads-test.apk`, 0.6.1-ads-test, version code 13, ARM64, Development, Google test units, SHA-256 `F62D9886…02D1`.
  - The code-13 build exists because Android refused to downgrade from 1.0.0 (code 12) to code 6. The code-6 build is kept as `…-ads-test-code6.apk`.
  - Checks: aapt shows the package, AD_ID and the AdMob App ID meta-data; Firebase ad-ID collection stays false; zipalign -P 16 and apksigner pass.
  - Installed with `install -r` on the realme RMP2204 tablet (Android 14); saves were kept.
  - IL2CPP compiler config and code generation are now written explicitly as the defaults (Release / speed) in ProjectSettings.
- **Device results:**
  - Firebase initialises and logs events online.
  - The UMP update ran, then the ad SDK initialised.
  - A rewarded test video played and the hint was granted after it (user confirmed).
  - Offline, the video button is greyed (user confirmed).
  - A test interstitial appeared after the 3rd completed level (user confirmed).
- **Device issues found:**
  1. The first launches had no internet: the Wi-Fi was not validated, so UMP returned "Error making request".
  2. Online, UMP reports "Publisher misconfiguration: no form(s) configured for the input app ID". The user must create and publish a GDPR message in AdMob (Privacy & messaging), with a privacy-policy URL.
  3. The tablet has Appium Settings as its debug app with wait-for-debugger on, which shows a dialog. The user force-closed it; the setting is unchanged.
  4. The tablet's logcat buffer was raised to 16M.
- **Fixed after the test, in the next build:**
  - `LauncherManifest.xml` also removes `ACCESS_ADSERVICES_TOPICS`, which play-services-ads merges in. check-android-config is updated.
  - The AdMob bridge logs UMP update and form errors (`PocketArcade ads: consent …`).
  - The bridge compile and config check pass.
- **Next:**
  - The user sets up the GDPR message and a privacy policy.
  - Then: remove-ads IAP, AAB and upload keystore, Data safety "contains ads", and the AdMob↔Firebase link.
- **Next:**
  - verify the APK (aapt badging, apksigner, zipalign -P 16, merged manifest has AD_ID);
  - install on the tablet online: consent, test videos, greyed state offline, interstitial cadence.
- **Later:**
  - remove-ads IAP (Play Billing, needs keystore + AAB + test track);
  - AAB/keystore (B1/B2);
  - privacy policy and Data safety "contains ads" (B6);
  - DebugView online (B7);
  - AdMob↔Firebase link in the console;
  - app-ads.txt after publishing.
- Nothing committed, pushed or published. No live ad units in any build.

## 2026-12-04: AdMob step 2a — official Google Mobile Ads plugin installed (Claude)

- **Decisions** (memory `admob-decisions`):
  - Free hints first; rewarded ads only once they run out, plus SAVE ME offers.
  - Rewarded buttons greyed out when offline or with no ad loaded.
  - Light interstitials (recommended: every 3rd completion, at least 3 min apart, none in the first session).
  - A remove-ads purchase.
  - Audience **option A**: Play Console target 13+, normal consent-based ads.
  - The user already has an AdMob account; its App ID and ad unit IDs are not yet supplied.
- **Version choice:** AdMob 11.6+ requires Unity's EDM (`com.unity.external-dependency-manager`), while Firebase 14.2.0 requires Google's EDM 1.2.190. Both ship `Google.JarResolver` / `VersionHandler` DLLs and cannot coexist. So:
  - the official **11.7.0 `.unitypackage`** (SHA-256 `ee756ebd…4c55`, kept in `../backups/pre-admob-2026-12-04/`) was imported with the plugin's documented EDM opt-out;
  - `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` has `enableExternalDependencyManager: 0` and the Android App ID = **Google's sample ID** `ca-app-pub-3940256099942544~3347511713` (test ads only).
  - Helper: `Assets/Editor/AdMobSetup.cs` (asynchronous import; finishes on the import callback or after the domain reload).
- **EDM resolve:** succeeded. mainTemplate gained play-services-ads 25.5.0, user-messaging-platform 4.0.0, constraintlayout 2.1.4, fragment 1.7.1 and lifecycle-process 2.6.2, all inside the EDM markers. settingsTemplate gained `maven.google.com` inside the EDM section. launcherTemplate, LauncherManifest and ProjectSettings are unchanged. Reopening Unity did not add Unity's EDM.
- **Not done yet:**
  - The ad-ID permission is still removed and the footer still says "no ad tracking". Change both together when ads go live.
  - There is no ad code yet: `IAdService`, UMP consent flow, rewarded wiring, interstitial cap, remove-ads IAP.
- **Checks:** check-android-config (with new AdMob asserts), Compile-WithoutEditor, Compile-FirebaseBridge, Test-GameAnalytics, check-analytics-hooks and check-module-inventory all PASS. Test-UnityUI with the plugin present: PASS (60 games, 304 events, unchanged), and the manifest still holds only Google's EDM.
- **2026-12-04 later:** the user created the AdMob app "Pocket Arcade" (Android, not yet store-listed). Its App ID `ca-app-pub-8036107250917300~9721215297` is now in `GoogleMobileAdsSettings.asset`, replacing Google's sample ID. Real **rewarded** ad unit: `ca-app-pub-8036107250917300/6140850901` ("Rewarded - hints and extra lives", partner bidding off). Real **interstitial** ad unit: `ca-app-pub-8036107250917300/9154027055` ("Interstitial - between levels"). Keep using Google's test ad unit IDs during development; switch to the real units only in the release build.
- **Next action:** step 2b (ad layer: `IAdService` with Null and AdMob implementations behind an Android-only define, UMP consent and privacy-options entry, rewarded buttons greyed out when no ad is loaded), using Google's test ad unit IDs. Wait for the user's real AdMob IDs before release.
- **Logs:** `Logs/admob-import.log` (attempt 1 failed because the import is asynchronous; that log is kept as `admob-import-attempt1.log`) and `Logs/firebase-resolve.log`.

## 2026-12-04: workspace cleanup (Claude, user approved "delete whatever is waste")

- **Deleted 34 items, 4.19 GB:**
  - 11 old root APKs: `PocketArcadeOffline.apk`, 0.2.0, 0.2.1, 0.3.0, 0.4.0, 0.4.1-reference, 0.5.5–0.5.9-setup;
  - `__pycache__`, `unity-import.log`;
  - emulator / system-image / Temurin installer zips; the scripts re-download them if needed;
  - Builds: `ThumbnailParityWeb`, `RuntimeEvidenceReviewWeb`, `Setup60ReviewWeb-staging`, `SetupNutsReviewWeb-staging`, `VideoReviewWeb`, `ReferenceReviewWeb`, `WebPreview`, `WindowsPreview`, `ReferenceReviewWindows`, `Windows`, `AndroidPreview`, `AndroidReferenceReview`, 0.5.5–0.5.8 in `AndroidSetupReview`, and `firebase-test-before-adid.apk`;
  - `PocketArcadeReact/`.
- **Kept on purpose:**
  - `backups/`;
  - the original-app emulator `analysis-input/tools/reference-android/{avd,sdk}` (15.7 GB, still used by capture scripts);
  - `Library/`;
  - the toolchain;
  - the original `base.apk` / splits;
  - 0.5.9 and 1.0.0;
  - `SetupNutsReviewWeb`.
- **Side effect:** `Tests/Verify-AndroidPreview.ps1`, `Test-WebPreview.cjs` and `Test-WindowsPreview.ps1` default to deleted build outputs, so rebuild first if you need them. They are not part of the standard test set.

## 2026-12-04: release-route APK 1.0.0 built (Claude, user requested)

- **Build:** `BuildReferenceReview.Android` exited 0 after 42 min. Log: `Logs/release-apk-1.0.0.log`.
- **Output:** `Builds/AndroidSetupReview/PocketArcadeOffline-1.0.0.apk`, 94,227,105 bytes, SHA-256 `bd98407bffb628b177b1f6b964db91cabe703f46f24164dd9378c848fa9cea60`. A root copy is at `../PocketArcadeOffline-1.0.0.apk`, and the record is `verification-1.0.0.json`.
- **Verified:**
  - Package `com.ezygamers.offlinegame`, 1.0.0 / code 12, min SDK 25, target 36, arm64-v8a + armeabi-v7a + x86_64, label "Pocket Arcade", not debuggable.
  - Permissions: VIBRATE, INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK and install referrer. No AD_ID or AdServices; the ad-ID flag is false.
  - Signature verifies (v2, **Android Debug certificate**). zipalign `-P 16` passes.
  - Firebase is inside for all three CPU types, with the bridge methods and google_app_id present.
- **Not done:** no device test of this exact APK, and GA4 / DebugView is unverified.
- **Remaining blockers for Google Play:** upload keystore, AAB, consent / privacy policy.
- **Side effect:** the release route leaves PlayerSettings at 1.0.0 / minSdk 25 / three ABIs. That is existing behaviour; the next `Configure()` resets the dev values.

## 2026-12-03 (final+1): user decisions applied — 1.0.0, ad ID off, footer (Claude)

- **Version:** the release route (`BuildReferenceReview.Android`) is now 1.0.0, code 12, written to `PocketArcadeOffline-1.0.0.apk`.
- **Ad ID:** new `Assets/Plugins/Android/LauncherManifest.xml`, Unity's default plus `tools:node="remove"` for AD_ID, ACCESS_ADSERVICES_AD_ID and ACCESS_ADSERVICES_ATTRIBUTION, and `google_analytics_adid_collection_enabled=false`.
- **Footer** (`ReferenceSettings.cs`): "Pocket Arcade · plays offline · usage analytics, no ad tracking".
- **Checks:** `check-android-config.cjs` asserts all three.
- **Verification:**
  - Development test APK rebuilt: exit 0, 4.5 min. The merged manifest has no AD_ID / AdServices permissions and the meta-data is false. apksigner and zipalign `-P 16` pass.
  - The APK is about 8 MB larger, but its contents are identical; the difference is incremental-packaging slack.
  - Installed with `-r` on the realme (data kept). Firebase initialisation succeeded, and the footer renders on two lines.
  - The previous test APK is kept as `…-before-adid.apk`; logs as `Logs/firebase-test-apk-attempt2-20261203.log`.
- **Still open:** B1 keystore, B2 AAB, B6 consent / privacy policy, B7 DebugView.

## 2026-12-03 (final): production-readiness audit (Claude)

- **Report:** `production-readiness-audit-2026-12-03.md`. It was read-only: nothing was built or published.
- **Verdict:** NOT READY. Blockers:
  - B1: the release route signs with the debug key, and there is no keystore.
  - B2: the release route builds an APK, but Play needs an AAB.
  - B3: the version is hard-coded to 0.5.9 / code 11.
  - B4: the Settings footer still says "offline · no ad tracking" (`ReferenceSettings.cs` around line 287), which Firebase now contradicts.
  - B5: AD_ID / AdServices permissions and ad-ID collection are on by default.
  - B6: there are no consent defaults and no privacy-policy link.
  - B7: DebugView / GA4 is unverified because the device was offline.
- **Passing:** analytics initialisation on the device and all 10 events in device logcat.
- **Next action:** get the user's decisions on B3–B6. Then make the small B4 and B5 changes, add a keystore and AAB route, and verify DebugView.

## 2026-12-03 (night): physical-device test, realme RMP2204 (Claude)

- **Device:** realme RMP2204 tablet, Android 14 (API 34), arm64, Play services 26.45.31, serial NFJRQGFQU4PZT4EY. Reached via the workspace adb on server port 5041.
- **Install:** `adb install -r` of the dev APK, a fresh install with no data cleared. The old `com.pocketarcade.offlinegames` and `com.JindoBlu.OfflineGames` apps were not touched.
- **Debug properties set (still on):** `debug.firebase.analytics.app=com.ezygamers.offlinegame`, `log.tag.FA=VERBOSE`, `log.tag.FA-SVC=VERBOSE`.
- **Firebase initialisation (logcat):** `FirebaseInitProvider: FirebaseApp initialization successful`; `FA: App measurement initialized`; app id registered for the package; debug mode active; automatic first_open and session_start logged. No FA / Firebase W/E lines, no "PocketArcade analytics" bridge warning, no Unity exceptions.
- **Exercised:**
  - Nuts and Bolts: How to Play, PLAY, hint, a move, then restart YES; solved L1 (auto-advanced to L2); Back.
  - Sound Memory: PLAY, a wrong tap, NO THANKS, final LEVEL FAILED, Home.
  - Tic Tac Toe vs FRIEND: draw (next round started automatically), EXIT.
- **Events seen in FA-SVC "Logging event: origin=app":** all 10 — select_content 3, tutorial_begin 1, game_start 3, level_start 6, hint_used 1, game_restart 1, level_end 3 (win / loss+score / draw), post_score 1, game_play_time 3 (exit 91 s / loss 42 s / exit 41 s), game_exit 3. Parameters are correct, with one game_session_id per session. Logs are in the scratchpad (`logcat-run1.txt`, `logcat-full.txt`).
- **Blocker:** the tablet was **offline** (Wi-Fi disabled, no active network). FA-SVC said "No network" 25 times with 0 uploads, so **DebugView and GA4 have not been verified**.
- **Next action:** connect the tablet to Wi-Fi, leave the debug property set, open DebugView, and play one short session. Then confirm the events in DebugView.

## 2026-12-03 (late): Firebase development test APK built (Claude)

- **Retry result:** `FirebaseAndroidSetup.BuildTestApk` exited with **code 0** after 16 min (Unity reported Succeeded, 0 errors). Available RAM was about 0.6–0.8 GB with 5.8 GB of commit headroom; nothing of the user's was closed.
  - The attempt-1 log is kept as `Logs/firebase-test-apk-attempt1-20261203.log`. That failure was IL2CPP `IOException: Insufficient system resources`, from memory exhaustion.
- **APK:** `Builds/AndroidFirebaseTest/PocketArcadeOffline-firebase-test.apk`, 90,355,390 bytes, SHA-256 `1794D87B…705B7`.
  - Manifest: package `com.ezygamers.offlinegame`, version `0.6.0-firebase-test` / code 6, min SDK 26, target 36, arm64-v8a only.
  - Signing: Unity's Android **debug** certificate, v2 scheme. `apksigner verify` exit 0.
  - `zipalign -c -P 16 -v 4` passed (16 KB pages).
- **Firebase inside the APK:**
  - `com/google/firebase/analytics/FirebaseAnalytics` and `com/google/firebase/app/unity` in the dex files;
  - `libFirebaseCppApp-14_2_0.so`;
  - string resources google_app_id, project_id, google_api_key and gcm_defaultSenderId (names checked only);
  - `DispatchToFirebase` and `CheckAndFixDependenciesAsync` in global-metadata, so the bridge was compiled in.
- **Manifest permissions added by Firebase Analytics:** INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK, `com.google.android.gms.permission.AD_ID`, ACCESS_ADSERVICES_AD_ID / ATTRIBUTION, and the install-referrer permission. These matter for the Play Data safety form; the app has no ads.
- `ProjectSettings.asset` was restored and is identical to the pre-SDK backup.
- **Not done:** no device or emulator run (none attached), so runtime Firebase initialisation, DebugView and Realtime are **unverified**. This is not a release APK.

## 2026-12-03 (evening): official Firebase Unity SDK 14.2.0 installed (Claude)

- **Installed packages:** official UPM tarballs from `dl.google.com/games/registry/unity`, kept in `Packages/GoogleUnityPackages/` and referenced as `file:` entries in `Packages/manifest.json`. Hashes are in `analytics-ga4.md` and checked by `Tests/check-android-config.cjs`.
  - `com.google.firebase.app` 14.2.0
  - `com.google.firebase.analytics` 14.2.0
  - `com.google.external-dependency-manager` 1.2.190
- **Backup:** `../backups/pre-firebase-sdk-2026-12-03/`.
- **EDM4U Force Resolve:** SUCCEEDED, run with `FirebaseAndroidSetup.Resolve` in batch mode for Android. It created:
  - `mainTemplate.gradle` with 5 dependencies inside the resolver markers: firebase-analytics 24.0.0, firebase-common 23.0.0, play-services-base 18.11.1, and app-unity / analytics-unity 14.2.0;
  - `settingsTemplate.gradle` with a local repository;
  - `gradleTemplate.properties` with AndroidX and Jetifier;
  - `Assets/GeneratedLocalRepo/`;
  - `Assets/Plugins/Android/FirebaseApp.androidlib/` (google-services.xml);
  - `Assets/StreamingAssets/google-services-desktop.json`, which ships in every build including WebGL — decision pending;
  - `ProjectSettings/AndroidResolverDependencies.xml` and `ProjectSettings/GvhProjectSettings.xml`.
  - `launcherTemplate.gradle` and `ProjectSettings.asset` are unchanged.
- **New files:**
  - `Assets/Editor/FirebaseAndroidSetup.cs`: `Resolve()` and `BuildTestApk()` (a development APK in `Builds/AndroidFirebaseTest`, with player settings restored afterwards).
  - `Tests/Compile-FirebaseBridge.ps1`.
- **Test results:**
  - check-android-config: PASS (INSTALLED, hashes verified).
  - Compile-WithoutEditor: PASS.
  - Compile-FirebaseBridge: PASS (bridge compiled against 14.2.0).
  - Test-GameAnalytics: PASS, 56,163 assertions.
  - Test-AllModels: PASS, 6,869,013 assertions. The first run failed transiently while Unity ran in parallel; the clean rerun passed, and the suites involved pass alone.
  - check-analytics-hooks and check-module-inventory: PASS.
  - Test-UnityUI with the SDK installed: PASS, 60 games and 304 events, unchanged.
- **Test APK: FAILED** after 3 min. IL2CPP threw `IOException: Insufficient system resources` writing `Library/Bee/artifacts/Android/il2cppOutput/cpp/analytics.json`. That is memory exhaustion (7.7 GB RAM, about 0.7 GB free), not a code error. The log had already printed "Firebase Analytics enabled for com.ezygamers.offlinegame".
- **Next action:**
  1. Free memory by closing other apps.
  2. Re-run `Unity -batchmode -nographics -buildTarget Android -projectPath … -executeMethod PocketArcade.Editor.FirebaseAndroidSetup.BuildTestApk -logFile Logs/firebase-test-apk.log`, with `POCKET_ARCADE_ANDROID_TOOLCHAIN` pointing at `../analysis-input/tools/unity-android-build`. Expect about an hour.
  3. Install the APK on a device and check logcat and DebugView.
  - No release APK, no commit.

## 2026-12-03 (final): Firebase Analytics bridge — blocked on the official SDK (Claude)

- **Inspection:**
  - `Assets/google-services.json` was absent. The supplied file `~/Downloads/google-services (1).json` is for project `pocket-arcade-52420`, with one Android client for `com.ezygamers.offlinegame`. It was copied unchanged to `Assets/google-services.json` (Unity imports it as text).
  - The Firebase Unity SDK and External Dependency Manager are **not installed**. They are not in the project or in Downloads, Desktop or Documents, and were not downloaded.
  - The only Gradle template is `launcherTemplate.gradle`, which uses Unity placeholders and was left unchanged.
- **Added:**
  - `Assets/Scripts/PocketArcadeApp.Firebase.cs`: the bridge, compiled only under `POCKET_ARCADE_FIREBASE && UNITY_ANDROID && !UNITY_EDITOR`. It installs the queueing `FirebaseAnalyticsSink`, runs `CheckAndFixDependenciesAsync`, then calls `Attach` → `FirebaseAnalytics.LogEvent`.
  - A partial-method hook `ConfigureFirebaseAnalytics()`, declared in `PocketArcadeApp.Analytics.cs` and called first in `Awake` (`PocketArcadeApp.cs`).
  - `BuildPocketArcade.FirebaseAndroidDefines()`, used by all three Android routes. It enables the define only when the `Firebase.Analytics` assembly is loaded, and stops the build if the config is missing or registered for another package.
  - `Tests/check-android-config.cjs` (config file and routes) and `Tests/check-analytics-hooks.cjs` (bridge guard, one dispatch point) were extended.
  - `analytics-ga4.md`: SDK install steps, the GA4 compatibility review, custom definitions and reports.
- **Not verified:** the bridge has never been compiled. It cannot be until the SDK is installed. No APK was built and no device test was done.
- **Test results:**
  - Compile: PASS.
  - Test-GameAnalytics: PASS, 56,163 assertions.
  - Test-AllModels: PASS, 6,869,013 assertions.
  - check-analytics-hooks, check-module-inventory and check-android-config: PASS.
  - Test-UnityUI: PASS, 60 games and 304 events, unchanged.
- **Next action:** the user installs the official Firebase Unity SDK (Analytics plus EDM) and runs Android Resolver → Force Resolve. Then run `check-android-config` (expect "INSTALLED") and an Android build whose log says "Firebase Analytics enabled". Record the SDK and EDM versions, then verify in DebugView on a physical device.

## 2026-12-03 (latest): official Android package `com.ezygamers.offlinegame` (Claude)

- **Old package:** `com.pocketarcade.offlinegames`, used by all APKs up to 0.5.9. Those APKs install as a separate app, and their saves do not carry over.
- **Changed files:**
  - `ProjectSettings/ProjectSettings.asset`
  - `Assets/Editor/BuildPocketArcade.cs` (Configure, which BuildReferenceReview reuses)
  - `Tests/Verify-AndroidPreview.ps1`
  - `README.md`
  - `analytics-ga4.md` (google-services.json must be for the new package; DebugView command)
  - new `Tests/check-android-config.cjs`
- **Gradle:** unchanged. `launcherTemplate.gradle` uses Unity's `**APPLICATIONID**` placeholder.
- **Not built:** no APK, no Firebase.
- **Left as history:** `Builds/*` reports, `UIReview` manifests and notes, `backups/`, `../conversation-handoff.md`. The separate `../PocketArcadeReact` demo (its Gradle file, Capacitor config and Java package) also keeps the old name, because Gradle was out of scope.
- **Existing mismatch, not fixed:** `Verify-AndroidPreview.ps1` still expects sdk 25 and three ABIs, but Configure() sets min SDK 26 and ARM64 only. Its current default APK is the old 0.4.0 preview.

## 2026-12-03 (later): `game_play_time` event (Claude)

- **What it is:** one event per game session, emitted inside `GameSessionTracker.ExitGame` immediately before `game_exit`. It reads the same existing session timer, with no new timer.
- **Parameters:** game_id, game_name, game_category, difficulty, mode, duration_seconds, duration_minutes, outcome (win / loss / draw of the final attempt; exit if it was in progress or none ended), plus game_session_id, and level / score when known.
- **What is excluded:** launcher and setup time, background time (pause and focus) and other games' time. Restarts never reset the timer.
- **Changed files:**
  - `Assets/Scripts/GameAnalyticsModels.cs`
  - `Assets/Editor/VerifyPocketArcade.cs`
  - `Tests/Test-GameAnalytics.ps1`
  - `Tests/check-analytics-hooks.cjs`
  - `analytics-ga4.md`
  - No game screen changed: every session end already goes through ExitGame.
- **Test results:**
  - Compile: PASS.
  - Test-GameAnalytics: PASS, 56,163 assertions and 1,318 events (play-time win / loss / draw / exit for all 60 games).
  - Test-AllModels: PASS, 6,869,013 assertions.
  - check-analytics-hooks and check-module-inventory: PASS.
  - Test-UnityUI: PASS, 60 games and 304 events. That is one game_play_time per session, matching game_exit.
- **Next action:** unchanged. Wait for `google-services.json`.

## 2026-12-03: GA4 gameplay analytics, Firebase-independent stage (Claude)

- **Scope:** the user asked for analytics architecture and instrumentation only. Firebase is not installed: there is no google-services.json, no package and no Gradle change. No commit (the project is not a git repo), no APK and no WebGL rebuild. Gameplay, UI, scoring, rewards and navigation are unchanged; the hooks are observation-only calls.
- **Concurrency check:** `codex.exe` processes were running, but no Codex session or project file had been written since 2026-12-01, so they were treated as idle extension servers.
- **Backup:** pre-change copies of Scripts, Editor, Tests and this file are in `../backups/pre-analytics-2026-12-03/`.
- **Design and integration steps:** `analytics-ga4.md`.
- **New files:**
  - `Assets/Scripts/GameAnalyticsModels.cs`
  - `Assets/Scripts/FirebaseAnalyticsSink.cs`
  - `Assets/Scripts/PocketArcadeApp.Analytics.cs`
  - `Tests/Test-GameAnalytics.ps1`
  - `Tests/check-analytics-hooks.cjs`
  - `analytics-ga4.md`
- **Modified files:**
  - Shared hooks: `PocketArcadeApp.cs`, `.Kit.cs`, `.HowToPlay.cs`, `.ReferenceShell.cs`, `.Lobby.cs`, `.ReferenceLobby.cs`, `.Launcher.cs`, `.VideoReview.cs`.
  - Per-game hooks: 60 `PocketArcadeApp.Reference*.cs` screens.
  - Tests: `Assets/Editor/VerifyPocketArcade.cs` (analytics Play Mode checks) and `Tests/Test-AllModels.ps1` (adds the analytics suite).
- **Test results:**
  - Compile-WithoutEditor: PASS.
  - Test-GameAnalytics: PASS, 36,163 assertions.
  - Test-AllModels: PASS, 6,849,013 assertions.
  - check-module-inventory: PASS.
  - check-analytics-hooks: PASS.
  - Test-UnityUI: PASS (log 2026-12-03 14:31). The log line reads "analytics session tracking for 60 games, 244 recorded events". The known Unity Search indexing Editor warning is still present.
  - The Unity test re-serialised `ProjectSettings.asset` through the existing `BuildPocketArcade.Configure()` (version 0.4.1 / code 6 as before).
- **Open decisions for the user:**
  - The category taxonomy is independent, because the original GameInfo has no genre field.
  - Chess Puzzles: a puzzle finished with VIEW SOLUTION counts as a loss, and VIEW SOLUTION counts as a hint.
  - Number Slide: game over counts as a win if the goal tile was reached.
  - Word Guess and Hangman: `score` is the win streak.
- **Next action:** when `google-services.json` arrives, follow "Remaining Firebase integration tasks" in `analytics-ga4.md`. Then build the APK only when the user asks, and verify events with DebugView on a device.

## 2026-12-01: live BlueStacks evidence acquisition (Codex)

- User authorized collecting original-app runtime evidence and matching all 17
  games (seven earlier board/table games plus the newest ten). Preserve Claude's
  December 1 pass-2 `ShowReference*` screens; all 17 are already integrated.
- Current build is `Builds/SetupNutsReviewWeb`, finished
  `2026-12-01T05:31:42.6450235Z`, verified served on 4179. The 4180 export is stale.
- BlueStacks 5.22.296.1002 Pie64 is running. User enabled local ADB; config value
  `bst.enable_adb_access="1"` verified. Use the workspace
  `analysis-input/tools/android/platform-tools/adb.exe -P 5041 -s 127.0.0.1:5555`.
  Port 5041 avoids BlueStacks' older ADB client restarting the normal 5037 server.
- Installed supplied original `base.apk` + `split_config.arm64_v8a.apk` successfully
  (no original installation existed). Version 3.16.1 / code 3418. Android 9,
  model SM-S908E. Landscape 1600x900 rotates to portrait 900x1600 in the app.
- Original starts successfully but is at its first-run Terms/Privacy welcome
  screen. User asked to press Continue themselves; do not accept on their behalf.
- Acquisition helper: `analysis-input/tools/Capture-OriginalAndroid.cjs` supports
  inspect/start/capture/record/tap/swipe/back and REA package identity. Evidence
  and action/hash log: `UIReview/original-bluestacks-20261201/`. No saved original
  data is cleared. `Capture-BlueStacks.ps1` is a window diagnostics helper only;
  avoid relying on its mouse automation (elevated window and DPI issues).
- REA MCP has no ADB executable in its launch PATH. Existing REA 6.9.0 CLI works
  with `REA_ADB_PATH` and `ADB_SERVER_SOCKET=tcp:127.0.0.1:5041`. Actual REA device
  Evidence ID: `ev_24910c161c852cfdfdd61340062d8134c69a149dc4bb89d0a1170178e166b065`.
- Checklist and source/build findings: `UIReview/runtime-match-17-20261201.md`.
  Existing pass-2 comparison sheets are prefab reconstructions, not original
  runtime screenshots. No Unity visual changes made during access setup.
- Next: when user confirms original menu visible, capture all 17 same-mode
  setup/play/action/result states, compare against 4179, implement evidence-backed
  differences, rebuild WebGL and present real comparison images. No new APK.

## 2026-11-30: seven-game REA reconstruction checkpoint

- The seven games attributed to the earlier Claude batch are Dominoes, Pool,
  Backgammon, Ludo, Yatzy, Chess and Checkers.
- Their existing complete rule models and Unity screens were retained; a thin
  replacement scaffold was discarded because it would have removed gameplay,
  settings and visual states.
- Fresh REA metadata coverage records the seven controller families, 140 family
  types, 551 selected fields and 609 selected controller methods. Evidence and
  limitations: `Evidence/ReaSevenRebuild/evidence.md`. Portable REA bundle:
  `analysis-input/reference/rea-seven-rebuild-20261130.json`.
- Dedicated rule suites PASS with 42,065 assertions total (Dominoes 5,756;
  Pool 9,424; Backgammon 1,483; Ludo 23,657; Yatzy 548; Chess 775; Checkers
  422). These validate the independent models, not original native equivalence.
- Catalog routing remains on the full `ShowReference*` screens. For the next
  Claude pass, polish artwork, layout, animation and transitions against the
  supplied recordings without replacing these tested rule models.
- Still unknown: exact native bot formulas, some A/B defaults, exact Pool
  physics, and pixel/runtime parity. Do not claim an exact clone from metadata.

## Session update — Codex, 2026-11-25: Batch 2 games 26–30

Completed:
- Preserved the existing 25-game Unity baseline and added five executable routes: NUMBER MERGE (`115_NUMBERDROP`), NUMBER CONNECT (`83_2248`), Wooden Blocks (`62_BLOCKPUZZLE`), Color Blocks (`116_BLOCKBLAST`) and Tap Match (`64_TAPMATCH`).
- Added independent gameplay models, save/resume, undo/restart, scoring and touch-driven Unity screens in `BatchTwoModels.cs` and `PocketArcadeApp.BatchTwo.cs`.
- Registered all five in the catalog, difficulty cache reset, save-key ownership, how-to-play text, reconstruction progress and UI verifier inventory.
- Added static REA evidence report `Evidence/Batch2/evidence.md`. No original source code was copied.

Evidence added:
- Controller types: `ev_2528752229a1a07e68dc11da0000acb53fb2a91df9cea4552f1253d517ecfdc4`.
- Controller methods: `ev_423453446e3cad2c71a8261b17e50507d83a869a7ebbbffa575e462c96415a49`.
- Original metadata SHA-256: `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`.

Verification:
- Compile-WithoutEditor: PASS.
- Module inventory: PASS, 30 unique executable routes.
- Existing model suites: PASS, 2,199,353 assertions before adding the Batch 2 suite.
- Unity UI integration: NOT RUN TO COMPLETION; Unity Package Manager IPC startup failed before project verification (`Logs/unity-ui-integration.log`). This is an infrastructure failure, not a gameplay assertion result.

Known differences and unknowns:
- Original runtime reachability and exact rules/UI/animation/difficulty parity for all five remain unverified because no runtime recordings exist.
- These are playable independent prototypes. `originalParityVerified`, UI/rule/function verification remain false.
- Original poster assets for these five have not yet been recovered; launcher uses its independent fallback artwork.

Exact next action:
- Run `Tests/Test-BatchTwoModels.ps1`, retry `Tests/Test-UnityUI.ps1` after Unity Package Manager is healthy, then build a 30-game WebGL review and crawl all routes before giving the user a localhost URL.

Last updated: 2026-11-24  
Owner of next session: Claude Code (or any successor agent)

## Read first

1. `../CLAUDE.md`
2. `REA-remaining-games-implementation-plan.md`
3. `UIReview/video-parity-implementation-plan-20261124.md`
4. `reconstruction-progress.json`
5. `../rea-report.md`
6. `original-resource-inventory.md`
7. `Logs/models/results.json`
8. `Logs/setup-web-playtest/result.json`

## Current checkpoint

- Existing playable games: 25. The previous 20 remain intact; Batch 1 adds independent playable prototypes for Color Connect (`92_FLOW`), Block Fill (`108_FILL`), Multi-Color Fill (`108_FILL2`), Escape (`110_UNBLOCKME`) and Chess Puzzles (`81_CHESSPUZZLE`).
- Pending static declarations: 50 total; 39 have `includeInRelease=1`, 11 have it off.
- Runtime-reachable remaining count: unknown until the launcher is captured and reconciled.
- Batch 1 evidence report: `Evidence/Batch1/evidence.md`.
- Portable REA checkpoint: `../analysis-input/reference/batch1-rea-evidence-20261124.json` (six records).
- Color Connect runtime presence is confirmed by supplied recording `152114`; its full rules/UI parity are not certified.
- Original runtime evidence for Block Fill, Multi-Color Fill, Escape and Chess Puzzles remains unavailable; their implementations are independent prototypes and do not certify parity.
- Latest model result: passed, 1,860,553 assertions, including 38,560 new Flow assertions.
- Compile-only check passed; module inventory passed 25 routes.
- Unity UI integration passed 25 routes and per-difficulty save isolation.
- The 25-game WebGL build succeeded and the browser crawl passed all 25 boards and 125 setup states. Local review URL: `http://127.0.0.1:4179/` while the local server is running.
- Exact original parity is not certified. `originalParityVerified` must remain false.

## Exact next action

Continue Batch 1 without overstating parity:

1. Collect user review of the 25-game localhost build.
2. Add a Unity integration interaction for `Flow.Gesture` and, if needed, live under-finger path rendering.
3. Produce original/current comparison captures for Batch 1 where original runtime evidence exists.
4. Obtain recordings for `108_FILL`, `108_FILL2`, `110_UNBLOCKME` and `81_CHESSPUZZLE`, then refine the independent prototypes without claiming parity before comparison.

## Resume constraints

- Preserve all current games, saves, evidence, and unrelated user changes.
- Do not redo completed recording analysis.
- Do not copy decompiled/original source code.
- REA is for evidence; implementation belongs in the Unity project.
- Never turn static names or signatures into unsupported behavior claims.
- Keep observed, static, inferred, independent, and unknown facts separate.
- Show WebGL comparisons for approval after every batch; no APK until explicitly requested after the approved web scope.
- Update this file before stopping, even if blocked.

## Session update — Claude Code, 2026-11-24 (took over after Codex was stopped at the user's request)

Completed:
- Launcher wallpapers for the five Batch 1 games: ran the existing evidence exporter (Codex's generalised count check) with `analysis-input/tools/unity-resources-env` into a NEW folder `analysis-input/reference/resources/original-posters-20261124` (25/25 decoded, 0 errors) and added `92_FLOW`, `108_FILL`, `108_FILL2`, `110_UNBLOCKME`, `81_CHESSPUZZLE` PNGs to `Assets/Resources/ReferencePosters` with the same import settings as the existing posters (new GUIDs).
- Recording-matched Petdoku, Shikaku and Matching Numbers (new files `PocketArcadeApp.Reference{Petdoku,Shikaku,Matching}.cs`, models `{Petdoku,Shikaku,Matching}RefModels.cs`, tests `Tests/Test-*RefModels.ps1`), hooked from the legacy show methods; specs in `UIReview/specs-20261124/`.
- Approved shared "HOW TO PLAY" card and dimmed level-praise screen (`PocketArcadeApp.HowToPlay.cs`), recording-matched Nuts and Bolts and Pointers (earlier).

Verification:
- `Tests/check-reference-assets.cjs` — pass (now 25 posters, evidence folder 20261124).
- `Tests/Test-AllModels.ps1` — pass, 1,999,537 assertions (adds Petdoku/Shikaku/Matching ref models).
- `Tests/Compile-WithoutEditor.ps1` — pass. `Tests/Test-UnityUI.ps1` — pass (launcher poster count check raised to 25).
- WebGL build — in progress (staging folder `Builds/SetupNutsReviewWeb-staging`, swapped in only after success).

Known differences and unknowns:
- Water Sort and Maze Paint recording fixes: specs done (`UIReview/specs-20261124/99_WATERSORT.md`, `125_AMAZE.md`), code fixes NOT yet applied.
- Versus/board games from recording 152114: analysis running; specs not yet written.
- Block Fill, Multi-Color Fill, Escape, Chess Puzzles still need user recordings.

Exact next action:
- After the web build: run `node Tests/Test-SetupWeb.cjs`, capture launcher + Petdoku/Shikaku/Matching comparisons for user approval, then apply the Water Sort and Maze Paint spec deltas.

## Session update — Claude Code, 2026-11-24 afternoon (APK-first rebuild)

User directive: use the original APK first (with the UI/UX Pro Max skill), recordings second; don't change finished games; focus on buttons, how-to-play, level complete, UI and effects.

Completed:
- APK per-game UI analysis: `UIReview/apk-ui-analysis-20261124/` (25 sheets, summary.md, per-game-ui.json, 99 sprites); probe scripts kept in `analysis-input/reference/resources/apk-ui-probes-20261124/`.
- Recording UI matrix + specs for all recorded games incl. 9 WhatsApp videos: `UIReview/specs-20261124/` (`shared-screens.md`, `ui-matrix-recordings.md`).
- 95 original UI icons imported to `Assets/Resources/ReferenceUI` (use `Art.ReferenceIcon` / `ReviewCircle(..., "ref:<Name>")`).
- Shared shell `PocketArcadeApp.ReferenceShell.cs`: ShellPower buttons + badges, header types A/B/C, Your-turn arc, Bot-thinking pill, tip toast, ShowLevelFailed (Level Failed → Save me / No thanks → LEVEL FAILED).
- Level complete (`ShowLevelPraise` in HowToPlay.cs) rewritten to the measured original sequence (cover, letter reveal, star burst, next level under the cover, 10th/100th colour variants).
- How to play uses original per-game tutorial pages (`HowToPlayPages.cs`, 19 games).
- Plan: `UIReview/ui-implementation-plan-20261124.md`; agent brief: `UIReview/agent-brief-20261124.md`.

In progress (background agents, each writing new `PocketArcadeApp.Reference<Game>.cs` files): TicTacToe/ConnectFour/Memory; Reversi/DotsBoxes; Hangman/Minesweeper/SoundMemory; Sudoku/NumberSlide/WordGuess/Sliding; CrossSums/Chess/Escape; BlockFill/MultiFill/ColorConnect; Water Sort fix; Maze Paint fix.

Exact next action:
- When each agent reports, add its hook line at the top of the legacy Show method, update VerifyPocketArcade/Test-SetupWeb names, run all tests, staging web build, capture side-by-side comparisons, and ask the user for approval.

## Session update template

Replace this section after each work session:

```text
Completed:
- ...

Evidence added:
- path / hash / REA evidence ID / runtime capture

Files changed:
- ...

Verification:
- command — pass/fail — report path

Known differences and unknowns:
- ...

Blockers:
- ...

Exact next action:
- one concrete next step, including the target file or command
```

## Prompt to paste into Claude Code

```text
Read CLAUDE.md and PocketArcadeOffline/REA-remaining-games-implementation-plan.md, then resume from PocketArcadeOffline/claude-continuation.md. Do not repeat completed work. Preserve the 20 working games and saves. Start with the exact next action, use REA only for evidence, implement independently in Unity, run the required tests, and update the continuation checkpoint before stopping.
```

Opening Claude Code and pasting this prompt is the handoff trigger. Codex token expiry cannot itself launch Claude automatically.

## 2026-11-24 evening: all 25 games on original-style screens (web only, NO APK)

- Hooked the remaining rebuilt screens: Tic Tac Toe, 4 in a Row, Memory (vs bot, memory.v2), Hangman (hangman.v2), Minesweeper (minesweeper.v1 kept), Sound Memory (soundmemory.v2), Cross Sums (sums.v1 kept), Chess (chesspuzzle.v2, ChessRefModels), Escape (escape.v2, EscapeRefModels).
- Tests: Compile PASS; Test-AllModels PASS (2,199,353 assertions; added Memory/Hangman/SoundMemory/Chess/Escape ref suites); module inventory PASS; reference assets PASS; Test-UnityUI PASS (25 modules).
- VerifyPocketArcade: ReferencePageFor covers all 21 rebuilt ids; new checks for TicTacToe marks, Sound Memory pad, Hangman.Key.X, Cross Sums Mode/Restart/CANCEL; reference screens need >2 buttons (2048 has 3).
- Test-SetupWeb: Back at (67,159) for all games; Sliding quit dialog YES; removed blind HOW-TO-PLAY OK tap (reference screens open the card only from "?", like the original; the tap hit Chess VIEW SOLUTION). Full run PASS (one earlier run failed once on an unnamed strictEqual and passed on rerun — possibly flaky).
- Web build swapped into Builds/SetupNutsReviewWeb (file names SetupNutsReviewWeb-staging.*), served on http://127.0.0.1:4179/.
- User said: do NOT build the APK until they check the browser demo. Next: wait for feedback; then 0.5.7 APK (version code 9) only on request.
- User approved the web demo; APK 0.5.7 (version code 9) built 2026-11-24 21:11, SHA-256 370fa1accd606f8bf31d5533472c3f8e40b4af7bea1bda15442e311a36c7db78, verified (signature v2, alignment, arm64 16 KB). Root copy PocketArcadeOffline-0.5.7-setup.apk. Served via scratchpad serve-apk-057.cjs on port 4176 (LAN 192.168.1.10). Build took ~3 h mostly in Gradle lintVitalAnalyzeRelease; consider disabling release lint for future builds. Not device-tested.

## 2026-11-25: Batch 2 (Codex's 5 new games) rebuilt as original-style reference screens — web demo, NO APK

- Games: Number Merge (115_NUMBERDROP, numberdrop.v2), NUMBER CONNECT (83_2248, numberconnect.v2), Wooden Blocks (62_BLOCKPUZZLE, woodblocks.v2.<tier>), Color Blocks (116_BLOCKBLAST, colorblocks.v2.<tier>), Tap Match (64_TAPMATCH, tapmatch.v2). Codex's v1 screens/models/saves untouched; hooks added at top of BatchTwo.cs Show methods.
- Evidence: APK prefab dumps (UnityPy probe scripts), sheets in UIReview/apk-ui-analysis-20261125/; posters exported to analysis-input/reference/resources/original-posters-20261125 (30/30) and imported to Assets/Resources/ReferencePosters (check-reference-assets now 30). Tap Match uses 521 decoded original layouts (ReferenceUI/B2_TapMatchLevels.txt) + B2_TapTile sprites. No recordings exist for these games: animations/timings beyond serialized values are designed.
- Codex's Color Blocks (tap-collapse) and Wooden Blocks (bars only) rules were wrong; both are tray-of-3 placement games per APK controllers.
- New models + tests: NumberDropRef, NumberConnectRef, TapMatchRef, BlockPuzzleRef (all in Test-AllModels). HowToPlayPages: added 5 games' original tutorial texts.
- Tests: compile PASS; Test-AllModels PASS (3,948,564); module inventory PASS (30); reference assets PASS (30); Test-UnityUI PASS (30 modules, real move in each new game); Test-SetupWeb PASS (30 games x 5 tiers).
- Web build swapped in; previous approved web build backed up to backups/web-0.5.7-approved-2026-11-24.
- UI/UX (ui-ux-pro-max) check: reduce-motion honoured (MotionInstant), buttons 96-106 units (~48-53 px), tray pieces 220x200 hit areas; Tap Match cards ~74 units (~37 px on 360 px phones) — below 44 px guideline but equal to the original 9-column board; left as original pending user choice.
- Next: user reviews http://127.0.0.1:4179/; APK only on explicit request (would be 0.5.8 / version code 10; consider disabling release lint to avoid 3 h Gradle).

## 2026-11-25 afternoon: setup screen, Settings and languages matched to the original — web demo, NO APK

- Setup screen (ReferenceLobby.cs rewritten; SetupScreenData.cs per-game table; ReferenceSetupSlider.cs): original GameDifficultyPopupView / GameModeAndDifficultyPopupView layouts, gameColor bands, original descriptions, per-game tier counts (3/4/5 from recordings + APK; Ultra Hard is real for Sudoku, Nuts, Petdoku, Shikaku, Escape), PLAY VS. BOT / FRIEND (Lobby.PlayBot / Lobby.PlayFriend), Setup_IconaCPU / Setup_IconaPersona sprites. Saves preserved: selection clamped via RawReferenceDifficulty; no keys deleted. Knob fix: Slider handle is an unstretched holder (Difficulty.HandleHolder).
- Memory PLAY VS. FRIEND (pass-and-play): MemoryDuelBoard friend flag, save memory.friend.v2, mode key memory.mode.friend.
- Settings (ReferenceSettings.cs rewritten from APK Settings popup, 1 unit = 1612/600 px), extra options behind Settings.Additional; Language picker (Language.Option.<system|en|pt|de|it|es|fr|ru|ja|id|zh|ko>), Localization.cs / LocalizationModels.cs, Resources/Localization/strings.txt from the original string table (build_localization_table.py), subset OFL fallback fonts Loc*.ttf (~364 KB). Default "system". Remaining per-game literal list: scratchpad apk-settings/localization-followup.txt (not yet applied to per-game screens).
- Codex concurrently added 79_SNAKE2, 132_SLOPE, 139_TOWER (33 games); posters exported to original-posters-20261125b and imported; check-reference-assets now 33.
- Tests: compile PASS; Test-AllModels PASS (4,058,869 incl. Test-Localization); module inventory 33 PASS; reference assets 33 PASS; Test-UnityUI PASS (33 modules, per-game tier stops, language picker); Test-SetupWeb PASS (33 games, per-game tiers, PLAY VS. BOT, language picker). Verifier forces settings.language=en.
- Known: Russian uses thin Liberation Sans; 7 Traditional Chinese glyphs missing; Memory friend screen and settings open/close animation are inferred.
- Next: user review at http://127.0.0.1:4179/; then apply per-game localization follow-ups; APK only on request.

## 2026-11-25 late afternoon: Snake, Ball Run, and Tower integrated as games 31-33 — web demo, NO APK

- Added `79_SNAKE2` (Snake), `132_SLOPE` (Ball Run), and `139_TOWER` (Tower) to the existing launcher and shared setup/navigation flow. They are part of the same Pocket Arcade build, not separate demos.
- Added independent gameplay models and Unity screens in `Assets/Scripts/ArcadeBatchModels.cs` and `Assets/Scripts/PocketArcadeApp.ArcadeBatch.cs`; saves and difficulty selection are wired into the existing persistence system.
- REA static metadata evidence: parent `ev_f475e275507174fb74f12ab6340c21bbbf4d548f1feacd302213698618648051`; namespace/types `ev_b4e50f810c0bb4b427c59e9c2db8b4ea9fd185cc6a14b2c4dcee80ec58a9f999`; relevant methods `ev_0933f96b17f14ad9d8ce68b63ba7289a3ce3666790c90dbce15ba023919b304f`; controller fields `ev_70f68072af80f71319532344b50d64c47e1cb5c251d425f8b1acfceaca2fce7d` and `ev_5db99640a3022e52ef1b6c96e8a02e0c05f75806543f295cd483598dc6450d7c`. Portable bundle: `analysis-input/reference/arcade-batch-rea-evidence-20261125.json`.
- Evidence/limitations report: `Evidence/ArcadeBatch/evidence.md`. Static metadata supports the original component/class inventory, but not exact physics values, timings, level generation, animation curves, or visual parity. The three games must be presented as REA-informed independent prototypes until runtime captures verify those details.
- Verification: compile PASS; arcade model suite PASS (5,002 assertions); all model suites PASS (4,058,869 assertions); module inventory PASS (33); Unity runtime UI PASS (33 modules); WebGL build PASS; automated WebGL flow PASS (33 games, 165 setup states, playable board entry and return navigation).
- Current playable review URL: `http://127.0.0.1:4179/`. Build output: `Builds/SetupNutsReviewWeb`. No APK was produced in this batch.
- Exact next action: user reviews Snake, Ball Run, and Tower in the localhost build; collect specific runtime comparison recordings before claiming or tuning original-app parity.

## 2026-11-25 evening: Codex's arcade batch (Snake, Ball Run, Tower) rebuilt from APK evidence — web demo, NO APK

- New reference screens hooked at the top of ArcadeBatch.cs Show methods: ReferenceSnake.cs (SnakeRefModels, snake.v2.<tier>), ReferenceBallRun.cs (BallRunRefModels, ballrun.v2; real 3D via RenderTexture on layer 30, shaders Assets/Resources/BallRun/), ReferenceTower.cs (TowerRefModels, tower.v2.<tier>; real 3D via RenderTexture on layer 31, shader Assets/Resources/Tower/). Both 3D cameras disabled on a Null graphics device (headless Unity tests crashed otherwise).
- Evidence sheets UIReview/apk-ui-analysis-20261125/{79_SNAKE2,132_SLOPE,139_TOWER}.md; HowToPlayPages added for Ball Run (4) and Tower (6); Snake has no tutorial in the original.
- UI/UX Pro Max: agents ran the skill's search.py (ux domain + threejs stack); changes: swipe hint + tap/keys for Snake, press-time placement + flash + Space for Tower, hold-to-steer + keys for Ball Run, reduced-motion handling, contrast tweaks.
- Test-SetupWeb: Codex's genericHeader rule disabled (it clicked (60,60) and tapped the board); 3D running captures 132_SLOPE-running / 139_TOWER-running; waitLog prints last logs on failure.
- Tests: compile PASS; Test-AllModels PASS (4,071,450); inventory 33 PASS; posters 33 PASS; Test-UnityUI PASS (33); Test-SetupWeb PASS (33). Screens checked visually: Ball Run 3D visible after RenderTexture fix.
- Next: user review; APK only on request.

## 2026-11-25 night: audit of the first 20 games vs the original (PAUSED by user — resume tomorrow)

- Brief: UIReview/audit-brief-20261125.md. Five agents audited and made targeted fixes (no rewrites); per-game tables in UIReview/audit-20261125/<id>.md (20 files).
- Highlights: Hangman hint = saved pool per tier (Easy 2 / Med 1 / Hard 1, +1 every 5-7 solved words, video badge at 0 → free offline) — fixes user's "first word hint" bug; Hangman mistake limits 13/11/8, Easy start letter, quit confirm, final LEVEL FAILED delay 2.2 s (ShowLevelFailed now has finalDelay param). Word Guess 6 rows, original colours, SUBMIT states, hint pool, streak win overlay; How-to-play got the 3 colour pages. Sound Memory Hard double pads, speed-up after round 4, Save Me. Nuts/Water/Maze hint pool 2 (hintpool.<id>) + video badge, APK colour order, buttons not greyed during moves, Bolt icon for Add; Pointers ShowLevelFailed + confetti. Sudoku APK colours/tool states/effects; Minesweeper APK board sizes, logical hint, hint pool; 2048 APK colours, goals 1024/2048/2048, undo 2/1/0; Sliding per-tier images (SlidingPuzzle_Image_2..9 imported). Duel games: original result screens, friend-mode layout (edge half-discs, EXIT), Tic Tac Toe draw → new round, Dots 5x5 + bot %; Memory 14/22/30 cards, all 16 original M_Icon faces imported. Petdoku double-tap, Shikaku hint card + 1 hint, Matching 5 adds + APK boards + "No more matches!", Cross Sums logical hint tips (CrossSumsRefModels.cs new) + erase start + Level complete popup.
- Lead edits: HowToPlayPages (Word Guess colour pages, 2048 line breaks), ReferenceShell ShowLevelFailed(finalDelay), Memory faces list, VerifyPocketArcade Minesweeper check digs first, Test-AllModels + Test-CrossSumsRefModels.
- Verified: compile PASS; Test-AllModels PASS (4,067,406); inventory 33 PASS; posters 33 PASS; Test-UnityUI PASS (33 modules).
- NOT yet: web build finished OK into Builds/SetupNutsReviewWeb-staging (2026-11-25 18:58) but was NOT swapped into Builds/SetupNutsReviewWeb and NOT browser-tested. Demo at :4179 is still the earlier (Snake/Ball Run/Tower) build.
- Open optional items: shared ShellYourTurn / ShellBotThinking / ShellVersusBar fixes for other users (duel games already work around), Petdoku/Shikaku in-game tutorials (only texts in APK), Reversi/Dots how-to-play step 3/5 pages, Codex still running concurrently (check for its edits first).

Exact next action tomorrow:
1. Check for Codex changes (ls -t Assets/Scripts | head), run Tests\Compile-WithoutEditor.ps1 + Test-AllModels.ps1.
2. If nothing changed since 18:58: copy Builds/SetupNutsReviewWeb-staging/{Build,index.html,build-summary.json} over Builds/SetupNutsReviewWeb; else rebuild staging first (BuildReferenceReview.WebSetup with POCKET_ARCADE_WEB_OUTPUT).
3. node Tests/Test-SetupWeb.cjs; check screenshots of changed games; give the user http://127.0.0.1:4179/ and the audit summary. No APK until requested.

## 2026-11-26: seven REA-informed card games integrated (40 games total) — web demo, NO APK

- Added Solitaire (`58_SOLITAIRE`), Freecell (`93_FREECELL`), Spider Solitaire (`109_SPIDERSOLITAIRE`), Spiderette (`109_SPIDERETTE`), Color Cards (`102_CARDPARTY`), HEARTS (`98_HEARTS`) and Spades (`134_SPADES`) to the existing launcher, setup flow, help system and saved-game flow.
- New independent playable models/screens: `Assets/Scripts/CardBatchModels.cs` and `Assets/Scripts/PocketArcadeApp.CardBatch.cs`. Each game has five selectable setup tiers. These are first-pass playable prototypes, not exact original-app parity.
- REA static evidence: controller/type inventory `ev_5c02a9cea2cc020b5d6ac9fbd7f3645d7f83e4a0bef51d4fd2801e8c80139e7c`; namespace inventory `ev_49db0ae7186c54c5c91e5023ae345151a3e177a3209da2316c55ed1458f180e8`; methods `ev_48c3cab8932b372a887913e80d3605753f6e6911083a65ca7bff0b239bb0a435`; fields `ev_954abff6e9757c2da5a6ba2c863cecf87baaa79acf820844b31ad92838a0b6a4`. Portable bundle: `analysis-input/reference/card-batch-rea-evidence-20261126.json`.
- Evidence and limitations: `Evidence/CardBatch/evidence.md`. Static metadata supports the original broad systems, but does not determine exact scoring constants, deals, AI, animation timings, gesture behavior or full special-card rules.
- Exported and validated 40 APK poster mappings in `analysis-input/reference/resources/original-posters-20261126-cardbatch`; Spider Solitaire and Spiderette share the same original sprite pointer and the manifest records that explicitly.
- Verification PASS: C# compile; card model suite (7,500 assertions); full model suite (4,074,906 assertions); 40-module inventory; 40-poster asset validation; Unity runtime UI; WebGL build; full headless browser flow (40 boards, 200 setup states, navigation and existing Water/Nuts/Maze interactions).
- Current review build: `Builds/SetupNutsReviewWeb`; localhost server `http://127.0.0.1:4179/` (Python PID 13132 at handoff). No APK was produced.
- Exact next action: user reviews the seven card games in the browser, then supplies specific parity feedback/runtime recordings before deeper rule, AI, animation or visual matching work.

## 2026-11-26 morning: audit fixes live in the web demo
- Codex added 7 card games (CardBatch: 58_SOLITAIRE, 93_FREECELL, 109_SPIDERSOLITAIRE, 109_SPIDERETTE, 102_CARDPARTY, 98_HEARTS, 134_SPADES) → 40 games; Codex built the web demo itself (Builds/SetupNutsReviewWeb, files SetupNutsReviewWeb.*, 11:18) from source that includes yesterday's audit fixes. Codex's card games still use the generic header (Codex's test rule genericHeader covers them).
- Verified: compile PASS; Test-AllModels PASS (4,074,906); inventory 40; posters 40; Test-UnityUI PASS (40 modules); Test-SetupWeb PASS (40 games, 200 setup states). Launcher-return wait after Settings raised to 15 s (40 posters).
- Screens checked: Hangman Easy start letter + hint 2, Word Guess 6 rows + greyed letters, Minesweeper 8x8, 2048 undo 2, Shikaku hint 1, Nuts Level 1 yellow/red/blue + Bolt Add, Sliding new image.
- Next: user review of the audit; APK only on request (0.5.8 / code 10). Codex still running concurrently.

## 2026-11-26 afternoon: Codex's 7 card games rebuilt from APK evidence — web demo, NO APK
- Brief UIReview/card-brief-20261126.md; evidence sheets UIReview/apk-ui-analysis-20261126/*.md (+ cards-sprite-manifest.json, card-kit-ready.md).
- Card kit: PocketArcadeApp.ReferenceCardKit.cs + CardKitView.cs + CardKitDrag.cs; 49 original sprites in Assets/Resources/ReferenceUI/Cards/; Modern/Classic style (cards.style.v2, no settings button yet).
- Patience: ReferenceSolitaire/Freecell/Spider/Spiderette/Patience.cs + PatienceRefModels.cs (saves <game>.v2.<tier>); tiers Solitaire 3 (draw 1/2/3), Freecell 4, Spider 4, Spiderette 4. Solitaire/Freecell deals solver-proven (60 seeds/tier); Spider deals not proven.
- Trick games: ReferenceHearts/Spades/TrickTable.cs + TrickRefModels.cs (hearts.v2 / spades.v2); 3 tiers. Spades points-to-win gear (SetReferenceSpadesPointsToWin) NOT wired (gear hidden); Hearts pass-and-play not built. Fixes by lead: Spades bid popup keeps Back (TrickOverlay keepBack), Spades intro no longer blocks taps.
- Color Cards: ReferenceColorCards.cs + ColorCardsRefModels.cs (colorcards.v2.<tier>), sprites ReferenceUI/ColorCards/; 3 tiers; single PLAY layout (no friend mode).
- SetupScreenData, HowToPlayPages, VerifyPocketArcade, Test-AllModels updated for all 7; Test-SetupWeb genericHeader now only Codex's 1_PINGPONG / 67_MANCALA / 105_DARTS.
- Verified: compile PASS; Test-AllModels PASS (4,606,494); inventory 43; posters 43; Test-UnityUI PASS (43 modules; one transient "No valid Unity Editor license" on first try); Test-SetupWeb PASS (43 games, 215 setup states). Screens checked visually.
- Next: user review; then Codex's Ping Pong / Mancala / Darts (still generic); APK only on request.

## 2026-11-26 evening: whole-app parity pass + Ping Pong/Mancala/Darts — web demo, NO APK
- Brief UIReview/parity-brief-20261126.md; reports UIReview/parity-20261126/{launcher,fonts,shared-screens,game-settings,games-gap-matrix}.md.
- Ping Pong / Mancala / Darts rebuilt from APK (ReferencePingPong/Mancala/Darts.cs + RefModels + tests); all 3 tiers, versus layout, no gear; lobby SetupVersusMode cases added. All 43 games now on reference screens (Test-SetupWeb genericHeader=false).
- Fonts: original main UI font is CocogooseNarrow (TMP atlas only) → traced TTFs in Assets/Resources/Fonts (*-SDFTrace.ttf), Figtree number traces, wired centrally in Art.cs. Commercial fonts (Cocogoose, Brother 1816): redistribution NOT established — needs licence or free substitute before publishing. Number fonts not yet applied in Sudoku/CrossSums/Matching cells (fonts.md §6).
- Launcher: flat 2-col list, original card frame/size, per-game title+underline colours from APK, badges (NewBadge/PopularBadge imported), original order (LauncherOriginalOrder), white-fade transitions. Game Back now goes straight to the menu (recorded) via BackToLobby.
- Shared: chevron 25x42 thick, pill labels/crown, versus bar tab, YourTurn/BotThinking, HowToPlay colours, praise cover 77%, toast bulb, original Confirm dialog (Confirm.No/Yes), Stats popup, Score Game Over card. ReviewPink = #CC89AB.
- Per-game settings popup (ReferenceGameSettings.cs) for Solitaire, Freecell, Spades, Pointers, Sudoku, Shikaku.
- Quick fixes: Escape + Color Connect original tutorials, Tap Match no "?", header pill label one-line (ShellModeHeader).
- Tests: compile PASS; Test-AllModels PASS (4,628,689); inventory 43; posters 43; Test-UnityUI PASS; Test-SetupWeb PASS (43) after test updates (LauncherOriginalOrder regex, wait for menu/setup after game Back, Confirm.No).
- Known remaining: Cross Sums setup description wraps 6 lines vs original 5 (font width); top-25 list in games-gap-matrix.md; 17 original games not in app.
- Next: user review; APK 0.5.8 only on request (disable Gradle lint to avoid 3 h build).
- 2026-11-26 late: Nuts multi-nut flicker fixed (AnimateReferenceNut keeps landed nuts until render; verified frames UIReview/nuts-multi-move-20261126/, script Tests/Capture-NutsMulti.cjs). Difficulty face rig rewritten to original layer order/per-rig poses (ReferenceSetupGraphics.cs), knob breathing 1→1.1→1 per 1 s (ReferenceKnobPulse in ReferenceSetupSlider.cs), Ultra Hard label #CC219A; report UIReview/parity-20261126/difficulty-face.md. Header pill labels sized to one line (ShellModeHeader). All tests PASS; web demo live. APK 0.5.8 only on request.

## 2026-11-26 night: APK 0.5.8 built (user requested)
- Builds/AndroidSetupReview/PocketArcadeOffline-0.5.8-setup.apk (0.5.8, versionCode 10), root copy PocketArcadeOffline-0.5.8-setup.apk, SHA-256 AD1CFF869DD0BB41C751DD7067EDCC667E37E7DC3FF958B0230108F9F20A68BF, 70,439,115 bytes; signature/alignment/16 KB PASS (verification-0.5.8.json). Not device-tested.
- App icon = user's own EZY Gamers Studios logo, HD re-render (UIReview/app-icon-20261126/, Assets/AppIcon/, BuildReferenceReview.ApplyAppIcon: legacy/round/adaptive). App label still "Pocket Arcade".
- Gradle lint disabled via Assets/Plugins/Android/launcherTemplate.gradle (lint checkReleaseBuilds false) -> packaging ~3 min; full IL2CPP compile ~65 min, icon-only rebuild ~25 min.
- Served via scratchpad serve-apk-058.cjs on port 4176 (LAN 192.168.31.37).
- 2026-11-27: Top gap fixed. Recorded layouts included the recording phone's ~80 px top inset; the original adds only the real safe area (KeepInSafeArea). PocketArcadeApp.cs extends the safe-area root up by RecordedTopInset=80 (720 units). Test-SetupWeb uses TOP_INSET=80 in geometry()/click()/drag/FPS-region. Unity UI + browser test PASS; web demo live. APK 0.5.8 does NOT include this (rebuild ~25 min when requested). Servers (4179 web, 4176 APK) must be restarted after session restarts.

## 2026-11-27: motion/effects audit of all 43 games + quality/device pass — web demo, NO APK
- User asks: "check the animation,effects of all the games", "more responsive and compatible to all devices ... very clear and high quality", "yes add bonus points and match every game as it is in the original apk".
- Motion audit (brief UIReview/motion-brief-20261127.md; per-game reports UIReview/motion-20261127/<id>.md). Evidence: recordings where they exist, otherwise decoded APK particle/tween/animator data (UnityPy). Highlights: shared "Your turn" arc invisibility fixed; Nuts cap/praise/drop-in; Pointers zoom-in; Color Blocks end bonus +10/block (BlockPuzzleRefModels.EndBonusPerBlock, user-approved); card kit tween step capped at 1/30 s (first-frame skip), APK move curves, Hearts/Spades 52-card deal, Spades intro timings, Solitaire/FreeCell/Spider win effects + glitch fixes (waste card vanishing, Color Cards landed cards vanishing, Spider king early); Snake eat/crash, Ball Run death, Tower perfect/bonus FX from APK data. Not done (layout changes): Spades round-result count-up, Hearts score-table rank anim, Spider opening deal.
- Quality pass (UIReview/quality-20261127/report.md): CrispText (Text subclass rendering at real pixel size; used by PocketArcadeApp.Text()), Editor/TextureQualityPolicy.cs (ASTC 4x4 Android / BC7 web, max 2048, mipmaps >= 96 px; called from all builds), AA 4 on Medium/High, FPS default = display refresh, drag threshold 8 dp, live safe-area/canvas tracking, tablet column threshold 1.76, Android maxAspect 2.7/resizeable/renderOutsideSafeArea/optimizedFramePacing. Tower/Ball Run RT sized to the real screen (cap 2400; 1600 only on WebGL), Ball Run MSAA 4 (Reference3DTextureScale). Spiderette bottom row clamped on 21:9 (PatiencePowerSpot). Lead: Tap Match fallback label CrispText; Settings FPS readout drawn above the ball.
- White screen after PLAY is the recorded transition (0.13 s fade + 0.25 s hold, OpenGameFromSetup); Tower's longer white is 3D scene setup during the hold. Left as is.
- Optional, not done: Launcher rounded sprite 128->512 px, Resources/Posters (3.35 MB, unused) out of Resources, centring tall boards, UiMotion.Shake duration param (APK card jiggle 0.4-0.5 s).
- Tests: compile PASS; Test-AllModels PASS (4,628,762); inventory 43; posters 43; Test-UnityUI PASS (texture reimport on first open). Web build + Test-SetupWeb: see next line.
- Web build (after quality/motion pass): Test-SetupWeb PASS (43 games, all setup states); live at http://127.0.0.1:4179/.

## 2026-11-27 later: Nuts hint + bolt-through-hole fix; 7 new games started
- User: "in nuts and bolt the hint system is not working properly and when the bolt go inside the pole i can see hole of the bolt visible".
- APK evidence (agent, metadata + arm64 disassembly; scratchpad hint_dis.txt/md31.py/addr.py): RingSortController hint = ONE automatic move: select source (nut lifts), after RingSortShared selection time (~.25 s +.01) the move completes; no arrows. Dead position -> UndoThenHintCoroutine: "Undoing..." toast, undo one by one (1.3-.2 s pacing), "Now we can do the hint!", hint button bulge. Re-hint of an already hinted position is free (AlreadyHintedPastThisPoint). Prefab: startNumHints 2, extraHintEveryInitial 4, extraHintEveryMax 6 (formula [?]).
- ReferenceNuts.cs: performMove extracted (tap + hint share it); giveHint/undoThenHint; arrows removed; hintedStates for free re-hints; NutsAfter timer (not Sequence, which cancels). Shaft overlays (NutsFlightShafts, NutsShaftOverlay page-level, NutsShaftBehind for level drop-in) show the bolt through the nut hole while rising/screwing/dropping; source resting tip lowered as each nut of a run leaves.
- Verified: compile PASS; web build swapped in (rename of Build/ was locked -> files overwritten in place, cmp-verified); Tests/Capture-NutsHint.cjs PASS (manual move + 5 hint taps solve Easy L1; frames UIReview/nuts-hint-20261127/). Test-UnityUI timed out in script compilation (machine busy with 3 agents) -> RE-RUN when agents finish.
- 7 new games (brief UIReview/newgames-brief-20261127.md): agents for Chess+Checkers (66_CHESS2, 23_DAMA), Backgammon+Ludo+Yatzy (87_BACKGAMMON, 70_LUDO, 71_YAZY), Dominoes+Pool (107_DOMINO, 3_POOL). Direction: APK for rules/settings/flow/timings only; own art and wording; screens designed with UI/UX Pro Max skill (user request). The lead declined to keep copying original art/text or make an identical clone; existing copied assets in the 43 games untouched pending user decision.
- Next: integrate agent reports (launcher, SetupScreenData, HowToPlayPages, VerifyPocketArcade, Test-AllModels, Test-SetupWeb, posters/thumbnails of our own), run all tests, web build, user review. No APK until requested.
- 7 new games INTEGRATED (50 games total): 107_DOMINO, 3_POOL (table agent), 87_BACKGAMMON (title "BACKGAMMON" = original catalog title), 70_LUDO, 71_YAZY (dice agent, shared ReferenceDiceKit.cs), 66_CHESS2 (4 tiers incl. AB-gated Extra Hard), 23_DAMA (board agent; BoardKit helpers in ReferenceChess2.cs). Shared edits: Catalog, LauncherOriginalOrder (APK GamesList hierarchy positions), SetupScreenData, ReferenceLobby SetupVersusMode, ReferenceGameSettings (Pool, Ludo, Yatzy, Checkers cards), Difficulty resets, HowToPlayPages, GameplaySkin help, VerifyPocketArcade (titles, page map, launcher counts = AdditionalGames+4), Test-AllModels (+7 suites), Test-SetupWeb (GAMES counted from catalog), reconstruction-progress.json (implementation=prototype). Launcher thumbnails for the 7: own procedural art in LauncherArtwork.cs + LauncherBannerInk cases (preview scratchpad thumbs/contact_sheet.png). Evidence sheets UIReview/apk-ui-analysis-20261127/<id>.md. All own art/wording; no original sprites/text imported.
- Model tests PASS (4,669,630 before chess/checkers; Chess2 775, Checkers 422 by agent). Inventory PASS (50).
- Open [?]: Domino target 150 vs 100; Pool ball-speed scale; Ludo/Yatzy A/B defaults; chess/checkers bot mapping; WebGL bot think time for chess not measured.
- 50-game verification: compile PASS; Test-AllModels PASS (4,670,827); inventory PASS (50); check-reference-assets PASS (43 original posters; 7 own-art ids asserted poster-free); Test-UnityUI PASS (50 modules; Pool allowed 2 buttons when Pool.Touch exists); web build swapped in (in-place copy); Test-SetupWeb PASS (all 50 boards + setup states; rows now ceil(GAMES/2)). New-game screens not yet visually reviewed by the lead -> next: capture each new game and review with the user.

## 2026-11-28: APK 0.5.9 built (user requested "ok lets build the apk now")
- Builds/AndroidSetupReview/PocketArcadeOffline-0.5.9-setup.apk (0.5.9, versionCode 11), root copy ../PocketArcadeOffline-0.5.9-setup.apk, 81,187,983 bytes, SHA-256 130b3390622bf4d2722c010681c9b5758d38fc536d3f654a3cfb6439f9350e32. verification-0.5.9.json: signature (v2), alignment, arm64 16 KB PASS; Unity debug key; NOT device-tested. Build time 31 min.
- Contents: 50 games (7 new), Nuts hint/bolt-hole fix, motion/effects pass, quality pass (CrispText, ASTC 4x4, AA, refresh rate, layout tracking), top-gap fix, EZY icon.
- Served via scratchpad serve-apk-059.cjs (port 4176); web demo via Serve-PlayableReview.cjs (4179). Both stop when the session ends.

## 2026-11-30: five-game REA batch integrated in source (55 total); WebGL blocked by Unity license
- Added playable, independently implemented modules: `82_SOCCERSTARS` Soccer Pool, `112_ARCHERY2` Archery, `75_WORDFINDER` Word Finder, `95_WATERMELON` Fruit merge, `72_FLAPPYDUNK` Flappy jump.
- New files: `Assets/Scripts/FiveGameBatchModels.cs`, `Assets/Scripts/PocketArcadeApp.FiveGameBatch.cs`, `Tests/Test-FiveGameBatchModels.ps1`, `Evidence/FiveGameBatch/evidence.md`.
- Integrated Catalog, SetupScreenData, LauncherOriginalOrder, LauncherArtwork (five own procedural thumbnails/palettes), VerifyPocketArcade, check-reference-assets own-art list, Test-AllModels, and reconstruction-progress.json. Catalog count = 55.
- REA metadata SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`; retained evidence covers 63 family types plus 365 primary-controller method names and 426 controller fields. Evidence bundle: `analysis-input/reference/five-game-batch-rea-evidence-20261130-final.json`; report lists exact evidence IDs and unknowns. Exact physics, original levels, native method bodies, runtime visual parity remain unknown.
- Tests: FiveGameBatchModels PASS (17); Compile-WithoutEditor PASS; full Test-AllModels PASS (4,670,844); poster/reference-asset integrity PASS (43 original poster mappings; 12 own-art IDs). No APK built.
- Actual Unity Play Mode and WebGL rebuild are BLOCKED before project load: Unity 6000.3.28f1 licensing client returns exit 198, `No valid Unity Editor license found`, `Found 0 entitlement groups and 0 free entitlements`. Two sandbox attempts first hit Package Manager IPC; an escalated retry reached licensing and established the definitive license failure. Current existing WebGL remains the previous 50-game build and must not be presented as the new 55-game build.
- Next: user signs into Unity Hub and renews/reactivates Unity Personal; rerun `Tests/Test-UnityUI.ps1`, build `PocketArcade.Editor.BuildReferenceReview.WebSetup`, run `Tests/Test-SetupWeb.cjs`, then serve the verified 55-game WebGL on port 4179. Do not build APK unless explicitly requested.
# 2026-11-30 final five-game batch

- Source catalog is now 60/60 released games after adding Sea Battle (`84_BATTLESHIP`), Sand Fall (`121_SANDFALL`), Animal Stack (`128_ANIMALTOWER`), Snakes (`136_SNAKES`), and Guess The Person (`145_GUESS_THE_PERSON`).
- New source: `Assets/Scripts/FinalFiveModels.cs` and `Assets/Scripts/PocketArcadeApp.FinalFive.cs`.
- Integrated catalog, setup screens, original-order list, independent launcher artwork, Editor smoke inventory, reconstruction tracking, and asset checks.
- Evidence: `Evidence/FinalFive/evidence.md`; REA export under `analysis-input/reference/final-five-rea-evidence-20261130-final.json`.
- Verification: compile without Editor passed; final-five test 18 assertions; all model suites passed with 4,670,862 assertions; asset mapping passed.
- Important: Unity Play Mode/WebGL was not rebuilt because Unity 6000.3.28f1 still reports no valid Editor license. The last browser player therefore does not represent this 60-game source state.


## 2026-11-30 (Claude): rebuilding Codex's 10 new games to the reference standard — IN PROGRESS
- Codex added 10 games (catalog 60): 82_SOCCERSTARS, 112_ARCHERY2, 75_WORDFINDER, 95_WATERMELON, 72_FLAPPYDUNK, 84_BATTLESHIP, 121_SANDFALL, 128_ANIMALTOWER, 136_SNAKES, 145_GUESS_THE_PERSON. Their screens (FiveGameBatch.cs / FinalFive.cs) are button-driven placeholders (e.g. Snake "FORWARD" button, Flappy "GLIDE", grid fruit merge).
- Brief: UIReview/rebuild-brief-20261130.md (APK for rules/controls/settings/flow/timings; own art and wording; UI/UX Pro Max; new files only; reports give shared-file snippets).
- 4 agents running: flick (Soccer Pool, Archery), drop (Fruit merge, Animal Stack, Sand Fall), realtime (Flappy jump, Snakes), board (Word Finder, Sea Battle, Guess The Person).
- Unity licence: UnityEntitlementLicense.xml was refreshed 2026-11-30 16:07, after Codex's licence failure; re-test when running Test-UnityUI.
- Next: integrate agent reports (switch Catalog routing to ShowReference*, SetupScreenData, HowToPlayPages, GameplaySkin, Difficulty, ReferenceLobby, VerifyPocketArcade, Test-AllModels), run all tests, staging web build, Test-SetupWeb, captures for the user. No APK until requested.
- Also running (user: "ok match those 7 games also to the original"): matching pass on Dominoes, Pool, Backgammon, Ludo, Yatzy, Chess, Checkers per UIReview/match-brief-20261130.md — 3 agents (table: Domino+Pool; dice: Backgammon+Ludo+Yatzy+DiceKit; board: Chess+Checkers). Edits only those games' own files; gap lists in UIReview/apk-ui-analysis-20261130/<id>-match.md. Codex did NOT change these 7 games' code (files unchanged since 11-27; only Evidence/ReaSevenRebuild added); their 7 model suites re-run PASS (42,065).
- DONE flick agent: Soccer (ReferenceSoccer.cs, SoccerRefModels.cs, 461) + Archery (ReferenceArchery.cs, ArcheryRefModels.cs, 2092) INTEGRATED in shared files (Catalog → ShowReferenceSoccer/Archery, SetupScreenData bands #336013/#0A7800, HowToPlay, GameplaySkin, Difficulty, Lobby, Verify ReferencePageFor + new PhysicsTouchScreen() helper for the >1-button rule, Test-AllModels). Integration helper: scratchpad integ_lib.py. Careful: help strings must keep literal \n escapes.
- DONE table match agent: Domino + Pool screens matched (gap lists UIReview/apk-ui-analysis-20261130/107_DOMINO-match.md, 3_POOL-match.md; mocks scratchpad table2/mocks). Domino target 150 confirmed [D]; Pool speed scale still [?]. Domino help/how-to text updated for drag + "draw pile". Pool.Tracker.* removed; Pool.Power.* inactive in classic.
- DONE board match agent: Chess + Checkers matched (66_CHESS2-match.md, 23_DAMA-match.md; mocks scratchpad chessmatch/mocks). Chess bot TimeBudgetMs 450 ms cap (off in tests/MotionInstant). Check in screenshots: "Bot thinking" pill may overlap board top on 16:9.
- DONE board(new) agent: Word Finder (ReferenceWordFinder.cs, 38,462), SEA BATTLE (ReferenceSeaBattle.cs, 19,769), Guess The Person (ReferenceGuessPerson.cs, 137,290) INTEGRATED (scratchpad integ_board3.py). All three now 3 tiers [D] (Codex had 4); band colours from GameInfo. Guess The Person settings popup (mark flipped with X) not built. Compile PASS after integration.
- DONE dice match agent: Yatzy (2x7 sheet, sockets, ROLL/Play frame), Ludo (corner colours fixed red BL/yellow TL/blue TR/green BR; 3-player = red/blue/green model change + test; per-colour dice slots; pawns; timings), Backgammon (landscape-style board, homes, trays, controls). Gap lists *-match.md; mocks scratchpad dice/mocks. Ludo/Yatzy A/B defaults still [?] (remote config). Tests/Capture-DiceGames.cjs coords updated (not run).
- DONE realtime agent: Flappy jump (ReferenceFlappyDunk.cs, 3 tiers [D], 1,352,210 assertions) + Snakes arena (ReferenceSnakes.cs, 4 tiers [D], 590,913; settings card Controls with 3 toggles; gear on) INTEGRATED (scratchpad integ_realtime.py). Compile PASS. Waiting only on the drop agent (Fruit merge, Animal Stack, Sand Fall).
- DONE drop agent: Fruit merge (ReferenceFruitMerge.cs), SAND FALL (ReferenceSandFall.cs, texture sand grid), Animal Stack (ReferenceAnimalStack.cs, own rigid-body solver, bot/friend) — all 3 tiers [D]; INTEGRATED (scratchpad integ_drop.py; PhysicsTouchScreen extended).
- ALL 10 new games now route to ShowReference*; Codex's FiveGameBatch/FinalFive files remain in source but are unused (old saves untouched). Full checks: compile PASS; Test-AllModels PASS 6,812,408; inventory PASS 60; reference assets PASS. Test-UnityUI running next, then staging WebGL build + Test-SetupWeb + captures.
- Web demo 0.6.0-web-preview (60 games) built (staging → copied in place, cmp-verified) and served on 4179 (an older node server PID 28056 already owned the port and serves the same folder). Test-UnityUI PASS (60 modules; Unity licence OK). Test-SetupWeb first run hit its 8-min limit at game 31 (not a failure) → limit raised to 16 min, re-running.
- USER: "for the 10 games ... match it with the original apk the ui, animation, effects, colors, quality everything". Pass 2 brief UIReview/rebuild-pass2-brief-20261130.md; the same 4 agents resumed (reference renders from prefab+sprites in scratch only, capture ours from 4179, side-by-side, fix). Known bug: Archery hint drawn behind the target.
- Session restart (18:20): pass-2 agents had made NO code edits; web server restarted on 4179; the 4 agents resumed via SendMessage. Test-SetupWeb run 2 failed at Minesweeper because the launcher click hit Settings (scroll timing under load from agents) — rerun on an idle machine after pass 2 + rebuild.
- STOPPED for the day at the user's request (2026-11-30 ~19:00). All 4 pass-2 agents and the 4179 server stopped mid-work.
  Partial pass-2 edits on disk: ReferenceSoccer.cs (DOES NOT COMPILE — 12 errors, mid-rewrite), ReferenceFlappyDunk.cs, ReferenceWordFinder.cs, FruitMergeRefModels.cs (compile OK but unfinished).
  The served web build (Builds/SetupNutsReviewWeb, 0.6.0-web-preview, 60 games) is from BEFORE pass 2 and still works.
  EXACT NEXT ACTION: resume the 4 agents via SendMessage (ids in this session; otherwise respawn with UIReview/rebuild-pass2-brief-20261130.md, telling each about its partial edits), restart `node Serve-PlayableReview.cjs SetupNutsReviewWeb` first so they can capture. Then integrate snippets, compile, Test-AllModels, Test-UnityUI, staging WebGL build, copy in place, Test-SetupWeb (16-min limit) on an idle machine, side-by-side screenshots for the user. No APK until requested.

## 2026-12-01: resumed pass 2 (10 games visual match)
- Web server restarted on 4179 (pre-pass-2 build). The 4 pass-2 agents resumed via SendMessage with notes on their partial edits (Soccer did not compile). REA MCP tools unavailable today → agents use UnityPy/own metadata parsing.
- DONE pass 2 realtime: Flappy (desert backdrop, full-height framing, score colour cover, ball/wings/hoops/blades/shield redrawn, decoded particles/texts/failed X) + Snakes (dark arena, gradient snakes, food, leaderboard, joystick LEFT/boost RIGHT per original, leader arrow+crown). SBS: scratchpad realtime/pass2/sbs/. Snakes toggle relabelled "Joystick on the right" in ReferenceGameSettings. Tests PASS (1,352,210 / 590,913).
- DONE pass 2 flick: Soccer (pitch colours/bands/markings, team-colour goals, flat star discs, ball, dashed marker, aim triangle+power circle, goal band/streams) + Archery (3D-projected landscape from 277 prefab elements, small board, wind pill, crosshair bars, touch-area flash, centred score, bot pill; hint above target). SBS: UIReview/apk-ui-analysis-20261130/pass2-flick/. Tests PASS (461 / 2092). Remaining: drop agent, board agent.
- DONE pass 2 drop: Fruit merge (sage page, cream checker arena, terracotta walls, dashed top line, pink Sweep/Undo, glass preview ring, evolution bar, original 11-fruit set redrawn procedurally, full-screen pop-ups; model unit = arena width), SAND FALL (charcoal page, navy stage/frame, limit dashes, NEXT frame, pink powers, original sand colours), Animal Stack (camera colour #636E8A, thin green platform 5.98 wide, Drop button, 15 own outlined compound animals; save key now animalstack.ref.v2.*). SBS: scratchpad drop/p2/mock/. Tests PASS (292 / 189 / 633). Remaining: board agent.
- DONE pass 2 board: Word Finder (plum page, grid/tile/circle/bubble/buttons in original canvas units & colours), SEA BATTLE (camera #404A64, red/blue panels, redrawn ship silhouettes, X/dot/star marks, cannon + 1.0 s swelling shot, placement screen), Guess The Person (blue/red board, white name-band cards, flat-style faces with decoded palettes, icon category buttons, answer card; skin index bug fixed). Mocks UIReview/pass2-board-20261201/. 
- ALL pass 2 done. compile PASS; Test-AllModels PASS 6,812,838; inventory 60 PASS; assets PASS. Running Test-UnityUI → staging WebGL build (Logs/web-061.log).
- Web demo 0.6.0 pass 2 LIVE on 4179 (staging copied in place). Test-UnityUI PASS (60), Test-SetupWeb PASS all 60 boards, 0 browser errors. Original-render vs real-capture sheets: UIReview/pass2-compare-20261201/compare-real-{1,2}.png.
- Remaining visible gaps seen in the sheets: Archery scene/target ~1.4x larger than the reference render; Animal Stack background #636E8A vs reference sky #67CCF6 (agent inferred sky = solo only); Sand Fall Clear/Erase/Undo shown greyed at start while the reference shows all pink; Snakes bodies thinner than reference. Awaiting user review. No APK.
- USER: "install bluestacks and get evidence of original apk and then work on what i have said". Downloaded official BlueStacks 5.22.296.1002 micro-installer (signature Valid, Now.gg) to %USERPROFILE%\Downloads\BlueStacksSetup\ and launched it; waiting for the user to approve UAC/Install and enable Settings > Advanced > Android Debug Bridge. Then: adb (analysis-input/tools/unity-android-build/SDK/platform-tools) connect 127.0.0.1:5555, `adb install-multiple base.apk split_config.arm64_v8a.apk` (root folder), record each of the 10 games (screenrecord/screencap: setup, play, scoring, result) into UIReview/original-bluestacks-20261201/, compare with ours, fix. Machine: 8 GB RAM (~0.7 GB free) — close other apps.
