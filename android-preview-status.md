# Android preview packaging

The requested deliverable is the current Pocket Arcade Offline implementation, not a certified recreation of the original APK.

- 20 playable prototype modules; original-app parity remains unverified.
- Separate `Build-AndroidPreview.ps1`; the full-clone release gate in `Build-Android.ps1` remains unchanged.
- Single APK: ARMv7 and ARM64, Android 7.1 / API 25 minimum, API 36 target, OpenGL ES 3 capable hardware. Not compatible with iOS or Windows; not every Android device is supported.
- Unity development build and default debug signing for initial testing, not production-store signing.
- Local dependency installation: `Setup-AndroidModules.ps1 -ToolchainRoot <workspace>/analysis-input/tools/unity-android-build`. Archives are checked against Unity's exact-version official manifest before extraction.
- Output: `Builds/AndroidPreview/PocketArcadeOffline-Preview-universal.apk`.
- Verification: `Tests/Verify-AndroidPreview.ps1` checks signature, manifest, both CPU architectures, alignment and SHA-256. These checks do not establish on-device runtime correctness.

## Distribution

The user requested both an APK file and a public download link and selected GitHub Releases. The integration was offered, but its connection has not been confirmed. Public hosting is not yet deployed. A localhost URL is not a public download link. Only the finished APK, checksum/verification report and public-facing release notes may be uploaded; never upload the original third-party APK, extracted resources, keystores or the whole workspace.

## Current state

Android dependencies are installed and their archive hashes verified against the official exact-version Unity manifest. To avoid unnecessary platform installation, the remaining setup was narrowed to API 36 and command-line tools 16.0. An incomplete, unused API 34 extraction was preserved when the task's first installer process was stopped. The existing accepted SDK license record from this workspace's reference toolchain was reused.

The APK is built and verified: `Builds/AndroidPreview/PocketArcadeOffline-Preview-universal.apk` (102,100,954 bytes). Unity completed native compilation, but its initial Gradle invocation terminated before packaging finished. `Resume-AndroidPackage.ps1` completed the generated project with Gradle (`BUILD SUCCESSFUL`, 70 tasks: 23 executed, 47 up-to-date), using a 1536 MB heap and two workers. No gameplay source was changed for this recovery.

`Tests/Verify-AndroidPreview.ps1` passed signature, APK alignment, package/minimum SDK/both ARM architecture checks, and all packaged ARM64 ELF LOAD/RELRO 16 KB checks. Evidence: `Builds/AndroidPreview/verification.json`, `Logs/android-package-stdout.log`. SHA-256: `f44b8ee656e21d5728f6dfe3a68cedf1f06b3620f263599151c068e1f29e08dc`. Physical-device runtime testing and original-app parity remain unverified. The user's latest request is APK only; public hosting was not pursued.
