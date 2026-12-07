'use strict';
// Static Android configuration check (added 2026-12-03) for the official
// application id. It needs no APK; Tests/Verify-AndroidPreview.ps1 checks a
// built APK. Firebase is not installed yet: when google-services.json is
// added, it must be registered for the same package.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const project = path.resolve(__dirname, '..');
const read = rel => fs.readFileSync(path.join(project, rel), 'utf8');

const PACKAGE = 'com.ezygamers.offlinegame';
const OLD = ['com', 'pocketarcade', 'offlinegames'].join('.');

assert.match(PACKAGE, /^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$/, 'Invalid Android application id');

// Unity project settings and the build configuration that every APK route
// (BuildPocketArcade and BuildReferenceReview) applies.
const settings = read('ProjectSettings/ProjectSettings.asset');
const ids = settings.match(/applicationIdentifier:\s*\n((?:\s{4}\w+: .*\n)+)/);
assert(ids, 'applicationIdentifier block missing');
assert.match(ids[1], new RegExp(`^\\s{4}Android: ${PACKAGE.replace(/\./g, '\\.')}\\s*$`, 'm'), 'ProjectSettings Android id');
const build = read('Assets/Editor/BuildPocketArcade.cs');
const setters = [...build.matchAll(/SetApplicationIdentifier\(NamedBuildTarget\.Android, "([^"]+)"\)/g)].map(m => m[1]);
assert.deepEqual(setters, [PACKAGE], 'BuildPocketArcade.Configure must set the official id once');
assert.match(read('Assets/Editor/BuildReferenceReview.cs'), /BuildPocketArcade\.Configure\(\)/, 'Reference builds must reuse Configure()');
assert(read('Tests/Verify-AndroidPreview.ps1').includes(`package: name='${PACKAGE}'`), 'APK verifier must expect the official id');

// Gradle: the launcher template keeps Unity's placeholders (no hard-coded
// id) and has no Firebase / google-services plugin yet.
const gradle = read('Assets/Plugins/Android/launcherTemplate.gradle');
assert(gradle.includes("applicationId '**APPLICATIONID**'") && gradle.includes('namespace "**NAMESPACE**"'), 'Gradle template must use Unity placeholders');
// Firebase dependencies are added by the official External Dependency
// Manager, never by hand-edited Gradle files.
assert(!/firebase|google-services|com\.google\.gms/i.test(gradle), 'Gradle template must not be hand-edited for Firebase');

// Official Firebase Unity SDK 14.2.0 + EDM4U 1.2.190 tarballs from
// https://dl.google.com/games/registry/unity/ (installed 2026-12-03).
const crypto = require('node:crypto');
const OFFICIAL = {
  'com.google.firebase.app': ['14.2.0', '94b713e94514e3ef1c17143be64009ed9e8c7c9221b4c6078b33e7a3c381372b'],
  'com.google.firebase.analytics': ['14.2.0', '8ed0720f18de9413e8c36dffbec9f57da3d253c55e884a80e83456e8d351e4f2'],
  'com.google.external-dependency-manager': ['1.2.190', '9a326599dab4e6bcaf13cd267689cec9e302abe213929335b3d0f93083b998de'],
};
const manifestDeps = JSON.parse(read('Packages/manifest.json')).dependencies;
const googlePackages = Object.keys(manifestDeps).filter(name => name.startsWith('com.google.'));
assert.deepEqual(googlePackages.sort(), Object.keys(OFFICIAL).sort(), 'Exactly Firebase App, Firebase Analytics and EDM4U');
for (const [name, [version, sha]] of Object.entries(OFFICIAL)) {
  const tarball = `GoogleUnityPackages/${name}-${version}.tgz`;
  assert.equal(manifestDeps[name], `file:${tarball}`, `${name} must use the official ${version} tarball`);
  const hash = crypto.createHash('sha256').update(fs.readFileSync(path.join(project, 'Packages', tarball))).digest('hex');
  assert.equal(hash, sha, `${name} ${version} tarball hash changed`);
}
for (const duplicate of ['Assets/Firebase', 'Assets/ExternalDependencyManager', 'Assets/PlayServicesResolver'])
  assert(!fs.existsSync(path.join(project, duplicate)), `Duplicate .unitypackage installation: ${duplicate}`);
const sdkInstalled = true;

// EDM4U-generated templates: Unity placeholders intact, Firebase only inside
// the resolver's marked sections, the expected official dependencies.
const strip = (text, start, end) => text.replace(new RegExp(`// Android Resolver ${start} Start[\\s\\S]*?// Android Resolver ${end} End`, 'g'), '');
const main = read('Assets/Plugins/Android/mainTemplate.gradle');
for (const placeholder of ['**DEPS**', '**APIVERSION**', '**MINSDK**', '**NDKPATH**']) assert(main.includes(placeholder), `mainTemplate lost ${placeholder}`);
for (const dep of ['com.google.firebase:firebase-analytics:24.0.0', 'com.google.firebase:firebase-analytics-unity:14.2.0', 'com.google.firebase:firebase-app-unity:14.2.0', 'com.google.firebase:firebase-common:23.0.0', 'com.google.android.gms:play-services-base:18.11.1'])
  assert(main.includes(`implementation '${dep}'`), `mainTemplate missing resolved ${dep}`);
assert(!/firebase|com\.google\.gms/i.test(strip(strip(main, 'Dependencies', 'Dependencies'), 'Exclusions', 'Exclusions')), 'Firebase outside EDM sections of mainTemplate');
const settingsGradle = read('Assets/Plugins/Android/settingsTemplate.gradle');
assert(settingsGradle.includes('**INCLUDES**') && !/firebase/i.test(strip(settingsGradle, 'Repos', 'Repos')), 'settingsTemplate: placeholders and EDM-only Firebase repo');
const gradleProps = read('Assets/Plugins/Android/gradleTemplate.properties');
assert(/android\.useAndroidX=true/.test(gradleProps) && gradleProps.includes('**ADDITIONAL_PROPERTIES**'), 'gradleTemplate.properties: AndroidX and placeholders');
// Google Mobile Ads Unity plugin 11.7.0 (official .unitypackage from
// github.com/googleads/googleads-mobile-unity, imported 2026-12-04). It must
// use the project's single EDM (Google's 1.2.190, required by Firebase): the
// plugin's Unity-EDM installer is opted out and no second EDM may exist.
const gma = read('Assets/GoogleMobileAds/GoogleMobileAds_version-11.7.0_manifest.txt');
assert(gma.length > 0, 'Google Mobile Ads 11.7.0 manifest missing');
assert(!/"com\.unity\.external-dependency-manager"/.test(read('Packages/manifest.json')), "Unity's EDM must not be added next to Google's EDM");
assert(!fs.existsSync(path.join(project, 'Assets/ExternalDependencyManager')), 'No second EDM copy in Assets');
const gmaSettings = read('Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset');
assert(/enableExternalDependencyManager: 0/.test(gmaSettings), 'AdMob EDM installer must stay opted out');
const gmaAppId = (gmaSettings.match(/adMobAndroidAppId: (\S+)/) || [])[1];
assert(/^ca-app-pub-\d{16}~\d{10}$/.test(gmaAppId || ''), 'AdMob Android App ID must be set');
const usingSampleAdMobId = gmaAppId === 'ca-app-pub-3940256099942544~3347511713';
for (const dep of ['com.google.android.gms:play-services-ads:25.5.0', 'com.google.android.ump:user-messaging-platform:4.0.0'])
  assert(main.includes(`implementation '${dep}'`), `mainTemplate missing resolved ${dep}`);
// Release version (user decision 2026-12-03): 1.0.0, version code 12.
const releaseRoute = read('Assets/Editor/BuildReferenceReview.cs');
assert.match(releaseRoute, /PlayerSettings\.bundleVersion = "1\.0\.0";/, 'Release version must be 1.0.0');
assert.match(releaseRoute, /PlayerSettings\.Android\.bundleVersionCode = 12;/, 'Release version code must be 12');
assert(releaseRoute.includes('"/PocketArcadeOffline-1.0.0.apk"'), 'Release output name must match the version');
// Advertising ID (2026-12-03 opt-out; 2026-12-04 user option A): AdMob builds
// keep Google Mobile Ads' AD_ID permission; the launcher manifest (highest merge
// priority) still removes the Privacy Sandbox permissions and Firebase
// Analytics' own ad-ID collection.
const launcherManifest = read('Assets/Plugins/Android/LauncherManifest.xml');
assert(!/AD_ID" tools:node="remove"/.test(launcherManifest.replace(/ACCESS_ADSERVICES_AD_ID/g, '')), 'AD_ID must not be removed while AdMob ads are on (option A)');
for (const permission of ['android.permission.ACCESS_ADSERVICES_AD_ID', 'android.permission.ACCESS_ADSERVICES_ATTRIBUTION', 'android.permission.ACCESS_ADSERVICES_TOPICS'])
  assert(launcherManifest.includes(`<uses-permission android:name="${permission}" tools:node="remove"/>`), `LauncherManifest must remove ${permission}`);
assert(launcherManifest.includes('<meta-data android:name="google_analytics_adid_collection_enabled" android:value="false"/>'), 'Analytics ad-ID collection must be disabled');
assert(launcherManifest.includes('android:label="@string/app_name"') && launcherManifest.includes('android:icon="@mipmap/app_icon"'), 'LauncherManifest must keep Unity defaults');
// The in-app disclosure matches the build: ads in AdMob builds, none elsewhere.
const settingsScreen = read('Assets/Scripts/PocketArcadeApp.ReferenceSettings.cs');
assert(settingsScreen.includes('AdsEnabled ? "ads and usage analytics" : "usage analytics, no ad tracking"') && settingsScreen.includes('· plays offline · " + disclosure'), 'Settings footer must disclose ads and usage analytics');
// Firebase editor output from google-services.json (values not printed).
const xml = read('Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml');
for (const key of ['google_app_id', 'google_api_key', 'project_id']) assert(xml.includes(`name="${key}"`), `google-services.xml missing ${key}`);
assert(xml.includes('>pocket-arcade-52420<'), 'google-services.xml generated for another project');
// Every Android build route enables the bridge through the shared helper.
const buildBase = read('Assets/Editor/BuildPocketArcade.cs');
assert.equal((buildBase.match(/extraScriptingDefines = AndroidDefines\(false\)/g) || []).length, 2, 'BuildAndroid and BuildAndroidPreview must use AndroidDefines(false)');
assert(/AndroidDefines\(bool liveAds\)[\s\S]*FirebaseAndroidDefines\(\)[\s\S]*AdMobAndroidDefines\(liveAds\)/.test(buildBase), 'AndroidDefines must combine Firebase and AdMob');
assert(read('Assets/Editor/BuildReferenceReview.cs').includes('extraScriptingDefines = BuildPocketArcade.AndroidDefines(Environment.GetEnvironmentVariable("POCKET_ARCADE_ADS_LIVE") == "1")'), 'Reference APK: live ads only on explicit request');
assert(read('Assets/Editor/FirebaseAndroidSetup.cs').includes('BuildPocketArcade.AndroidDefines(false)'), 'Test APK must use test ads');
// Ad units: real units only behind POCKET_ARCADE_ADS_LIVE, Google test units otherwise.
const admob = read('Assets/Scripts/PocketArcadeApp.AdMob.cs');
assert(admob.startsWith('#if POCKET_ARCADE_ADMOB && UNITY_ANDROID && !UNITY_EDITOR'), 'AdMob bridge must be guarded');
const live = admob.slice(admob.indexOf('#if POCKET_ARCADE_ADS_LIVE'), admob.indexOf('#else', admob.indexOf('#if POCKET_ARCADE_ADS_LIVE')));
assert(live.includes('"ca-app-pub-8036107250917300/6140850901"') && live.includes('"ca-app-pub-8036107250917300/9154027055"'), 'Live ad units');
assert((admob.match(/ca-app-pub-8036107250917300\//g) || []).length === 2, 'Live ad units appear only in the live block');
assert(admob.includes('"ca-app-pub-3940256099942544/5224354917"') && admob.includes('"ca-app-pub-3940256099942544/1033173712"'), 'Google test ad units');
for (const dir of ['Assets/Scripts']) for (const f of fs.readdirSync(path.join(project, dir))) {
  if (!f.endsWith('.cs') || f === 'PocketArcadeApp.AdMob.cs') continue;
  assert(!/GoogleMobileAds/.test(read(path.join(dir, f)).replace(/\/\/.*$/gm, '')), `Google Mobile Ads types only in the guarded bridge: ${f}`);
}

// The old id may remain only in comments (history notes) of active code.
let scanned = 0;
const scan = dir => {
  for (const entry of fs.readdirSync(path.join(project, dir), { withFileTypes: true })) {
    const rel = path.join(dir, entry.name);
    if (entry.isDirectory()) { scan(rel); continue; }
    if (!/\.(cs|ps1|cjs|js|json|asset|gradle|xml|txt)$/.test(entry.name)) continue;
    scanned++;
    read(rel).split(/\r?\n/).forEach((line, i) => {
      if (!line.includes(OLD)) return;
      assert(/^\s*(\/\/|#)/.test(line), `Old package outside a comment: ${rel}:${i + 1}`);
    });
  }
};
for (const dir of ['Assets/Scripts', 'Assets/Editor', 'Assets/Plugins', 'ProjectSettings', 'Packages', 'Tests']) scan(dir);

// Supplied Firebase configuration: project and package must match. Only
// non-secret fields are read or printed.
const FIREBASE_PROJECT = 'pocket-arcade-52420';
const configPath = path.join(project, 'Assets/google-services.json');
assert(fs.existsSync(configPath), 'Assets/google-services.json is required');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));
assert.equal(config.project_info && config.project_info.project_id, FIREBASE_PROJECT, 'google-services.json project');
const clients = (config.client || []).filter(c => c.client_info && c.client_info.android_client_info && c.client_info.android_client_info.package_name === PACKAGE);
assert.equal(clients.length, 1, `google-services.json must hold one Android client for ${PACKAGE}`);
assert(clients[0].client_info.mobilesdk_app_id && (clients[0].api_key || []).length > 0, 'Android client needs an app id and API key');
assert(!fs.existsSync(path.join(project, 'Assets/StreamingAssets/google-services.json')), 'Only one google-services.json');

console.log(`PASS: Android application id ${PACKAGE} in ProjectSettings, Configure() and the APK verifier; Gradle template uses placeholders; ${scanned} active files free of the old id outside comments; google-services.json for ${FIREBASE_PROJECT}/${PACKAGE}; all 3 Android routes gate Firebase and AdMob on their SDKs (test ad units unless POCKET_ARCADE_ADS_LIVE=1); Firebase Unity SDK ${sdkInstalled ? 'INSTALLED (App/Analytics 14.2.0, EDM4U 1.2.190, hashes verified; EDM Gradle sections only)' : 'NOT INSTALLED'}; Google Mobile Ads 11.7.0 on the same EDM (Unity-EDM installer opted out), App ID ${usingSampleAdMobId ? "= Google's SAMPLE id (test ads only)" : 'set'}. No APK built.`);
