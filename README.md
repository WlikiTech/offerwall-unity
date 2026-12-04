# Rewardrail Offerwall — Unity plugin

Opens the Rewardrail offerwall in your Android and iOS games. It is a thin C# wrapper over the native Rewardrail
SDKs (Android `com.rewardrail:offerwall`, iOS `RewardrailOfferwall`): the same checks and the same events, raised on
Unity's main thread. Unity 2021.3 or later. Full documentation: https://offer.trackopia.in/docs

## 1. Add it

**The plugin.** In Unity, open Window › Package Manager › **+**, then do one of these:

- **Add package from git URL…**: `https://github.com/WlikiTech/offerwall-unity.git#0.1.0`
  (if the plugin sits in a sub-folder of the repository, add `?path=/sdk/unity` before `#0.1.0`)
- **Add package from tarball…**: the `com.rewardrail.offerwall-0.1.0.tgz` file Rewardrail gives you

Or add it to `Packages/manifest.json`:

```json
"dependencies": {
  "com.rewardrail.offerwall": "https://github.com/WlikiTech/offerwall-unity.git#0.1.0"
}
```

**The native SDKs.** Install the [External Dependency Manager for Unity](https://github.com/googlesamples/unity-jar-resolver)
(EDM4U, `com.google.external-dependency-manager`, for example from OpenUPM). It reads the plugin's
`Editor/RewardrailDependencies.xml` and adds:

- Android: `com.rewardrail:offerwall:0.1.0` from Maven Central, with its dependencies (kotlin-stdlib, Play Integrity).
  In Project Settings › Player › Android › Publishing Settings, turn on **Custom Main Gradle Template** and **Custom
  Gradle Settings Template** so EDM4U writes the dependency into Gradle; then run Assets › External Dependency Manager ›
  Android Resolver › Resolve.
- iOS: the `RewardrailOfferwall` pod. It is not on the CocoaPods trunk, so the plugin's build step points the Podfile
  line at `https://github.com/WlikiTech/offerwall-ios.git`, tag `0.1.0`, before EDM4U runs `pod install`. You need
  CocoaPods on the Mac that builds the game. Open the generated `.xcworkspace`, not the `.xcodeproj`.

### Without EDM4U

- Android: in `Assets/Plugins/Android/mainTemplate.gradle` (Custom Main Gradle Template), add
  `implementation 'com.rewardrail:offerwall:0.1.0'` to `dependencies`, and make sure `mavenCentral()` and `google()`
  are in the repositories of `settingsTemplate.gradle`. To use the file Rewardrail gives you instead of Maven Central,
  put `offerwall-0.1.0.aar` in `Assets/Plugins/Android/` and add its dependencies to `mainTemplate.gradle` yourself:
  `org.jetbrains.kotlin:kotlin-stdlib:2.0.21`, `com.google.android.play:integrity:1.6.0` and
  `com.google.android.gms:play-services-tasks:18.4.1`.
- iOS: after building the Xcode project, add a `Podfile` next to it:

  ```ruby
  platform :ios, '14.0'
  use_frameworks! :linkage => :static
  target 'UnityFramework' do
    pod 'RewardrailOfferwall', :git => 'https://github.com/WlikiTech/offerwall-ios.git', :tag => '0.1.0'
  end
  target 'Unity-iPhone' do
  end
  ```

  Then run `pod install` and open the `.xcworkspace`.

## 2. Start it once

```csharp
using RewardrailOfferwall;

void Awake()   // your first scene
{
    Rewardrail.Init("pk_…", new RewardrailOptions          // Apps & pages › your app › Keys
    {
        Fullscreen = false,
        LoaderBackgroundColor = new Color32(0x10, 0x18, 0x28, 0xFF),
    });
}
```

Use the placement key of the matching app in the panel: the Android app's key in Android builds, the iOS app's key in
iOS builds (`#if UNITY_ANDROID` / `#if UNITY_IOS`) if they differ.

## 3. Open the offerwall

Your server signs the user (the app secret must never be inside the game):

```
signature = HMAC-SHA256( placementKey + "|" + userId + "|" + timestamp , appSecret )   // lowercase hex
```

`timestamp` is Unix time in **seconds**. A signature is good for 15 minutes, so ask your server for a fresh one when
the user taps "Earn coins":

```csharp
using RewardrailOfferwall;
using UnityEngine;

public class EarnCoins : MonoBehaviour
{
    void OnEnable()
    {
        Rewardrail.OnOfferwallShowed += OnShowed;
        Rewardrail.OnOfferStarted   += OnOfferStarted;
        Rewardrail.OnOfferwallClosed += OnClosed;
        Rewardrail.OnFailed         += OnFailed;
    }

    void OnDisable()
    {
        Rewardrail.OnOfferwallShowed -= OnShowed;
        Rewardrail.OnOfferStarted   -= OnOfferStarted;
        Rewardrail.OnOfferwallClosed -= OnClosed;
        Rewardrail.OnFailed         -= OnFailed;
    }

    // link = { userId, timestamp, signature } from your server, for the signed-in player
    public void Open(string userId, long timestamp, string signature)
    {
        Rewardrail.SetUser(userId, timestamp, signature);
        Rewardrail.ShowOfferwall();
    }

    void OnShowed() { }
    void OnOfferStarted(string offerId) { }
    void OnClosed() { RefreshCoinsFromServer(); }
    void OnFailed(RewardrailError error) { Debug.LogWarning(error); }   // error.Code, error.Message

    void RefreshCoinsFromServer() { /* ask your server for the balance */ }
}
```

A server-side example (Node.js):

```js
const crypto = require('crypto');
const timestamp = Math.floor(Date.now() / 1000);
const signature = crypto.createHmac('sha256', process.env.REWARDRAIL_APP_SECRET)
  .update(`${placementKey}|${userId}|${timestamp}`).digest('hex');
// respond { userId, timestamp, signature }
```

PHP: `hash_hmac('sha256', "$placementKey|$userId|$timestamp", $appSecret)`.

Every event arrives on Unity's main thread. Problems come back in `OnFailed`, never as exceptions: `NotInitialized`,
`InvalidConfig`, `NoUser`, `InvalidUserLink`, `BadSignature` (wrong secret, or older than 15 minutes), `NotLive`,
`Network`, `RateLimited`, `Server`, `WebViewUnavailable` (Android), and `UnsupportedPlatform` (the Editor and other
platforms). `SetUser` also returns `false` and logs why when the link is malformed.

On Android the offerwall is its own activity and Unity pauses while it is open, so `OnOfferwallShowed` and
`OnOfferStarted` reach your scripts when the game comes back, just before `OnOfferwallClosed`. On iOS the offerwall
is presented over Unity's view controller and the game keeps running: pause it in `OnOfferwallShowed` if needed.

## 4. Rewards

Rewards go **to your server**, by the reward callback you set in the panel (Apps & pages › your app › Callback).
Add coins there, never in the game. Refresh the user's balance in `OnOfferwallClosed`.

## Advertising ID (optional)

- **Android.** The SDK never adds the `AD_ID` permission. To send the Advertising ID (better fraud checks, higher
  payouts on some offers), add `com.google.android.gms:play-services-ads-identifier` to your game (for example in an
  EDM4U `*Dependencies.xml` of your own), and after the user agrees on your consent screen call
  `Rewardrail.SetAdvertisingIdConsent(true)`, or pass `AdvertisingIdConsent = true` in `RewardrailOptions`.
- **iOS.** The SDK never reads the IDFA. After your App Tracking Transparency prompt returns "authorized", pass it with
  `Rewardrail.SetAdvertisingId(idfa)` (a UUID string); pass `null` if the user takes it back.

Each call has no effect on the other platform. Rewardrail's server keeps only a hash of the ID.

## What the SDK sends

Exactly what the native SDKs send, nothing more: the plugin adds no data collection of its own. See "What the SDK
sends" in the Android SDK and iOS SDK documentation at https://offer.trackopia.in/docs (device model, OS version,
language, time zone, screen size, yes/no integrity checks, Play Integrity on Android, App Attest on iOS; never IMEI,
serial number, MAC address, phone number, Android ID, IDFV, location or the list of installed apps). Use those lists
for your Play Store Data safety form and App Store privacy details. The iOS SDK ships its own privacy manifest.

## Build settings

- **Android:** Minimum API Level **23** (Android 6.0) or higher; the build stops with a clear message otherwise.
  Permissions added: `INTERNET` and `ACCESS_NETWORK_STATE` only. If you minify (R8), the plugin adds the keep rules it
  needs to Unity's `proguard-unity.txt`. If you replace that file, keep these:
  `-keep class com.rewardrail.offerwall.** { public *; }` and `-keep interface com.rewardrail.offerwall.** { *; }`.
- **iOS:** iOS **14** or later. The plugin's build step raises the Xcode deployment target to 14.0 if needed (set
  Player › iOS › Target minimum iOS Version to 14.0 to match), sets `SWIFT_VERSION` for the Swift bridge in
  UnityFramework and `ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES` on the app target. Optional but recommended: in Xcode,
  Signing & Capabilities › **+ Capability › App Attest** on the Unity-iPhone target (see the iOS README).
- **Editor and other platforms:** the plugin compiles and runs as a stub. It logs a warning, and `ShowOfferwall` reports
  `UnsupportedPlatform`. Test the offerwall on a device.

## Working on the plugin

```
sdk/unity/
  package.json                       UPM manifest (com.rewardrail.offerwall)
  Runtime/                           C# API (namespace RewardrailOfferwall) and platform code
    Internal/AndroidPlatform.cs      JNI calls to the Kotlin SDK, OfferwallListener via AndroidJavaProxy
    Internal/IosPlatform.cs          [DllImport("__Internal")] calls to Plugins/iOS
    Internal/UnsupportedPlatform.cs  Editor and other platforms
    Internal/RewardrailDispatcher.cs main-thread queue and UnitySendMessage target ("RewardrailCallbacks")
  Plugins/iOS/                       RewardrailUnityBridge.mm (C entry points, root view controller, UnitySendMessage)
                                     RewardrailUnityBridge.swift (@_cdecl functions over the Swift SDK)
  Editor/                            RewardrailDependencies.xml (EDM4U), iOS and Android build steps, build checks
  Samples~/Basic/                    sample MonoBehaviour (Package Manager › Rewardrail Offerwall › Samples)
```

- Try it from disk: Package Manager › **+ › Add package from disk…** › `sdk/unity/package.json`.
- Build against local native SDKs: for Android, run `./gradlew :offerwall:publishReleasePublicationToLocalRepository`
  in `sdk/android` and add `sdk/android/offerwall/build/repo` as a Maven repository in your game's
  `settingsTemplate.gradle`. For iOS, set the environment variable `REWARDRAIL_IOS_POD_PATH` to the absolute path of
  `sdk/ios` before starting Unity: the build step then writes `:path =>` instead of the git source.
- The `.meta` files are part of the package and must stay: Unity ignores files without one in packages installed from
  a git URL or a tarball (those are read-only). Give every new file a `.meta` with a new GUID, or add it from a copy
  of the package opened in Unity, which writes one.
- Make the tarball with `npm pack` in `sdk/unity`.
- Before a release: bump `version` in `package.json`, `Rewardrail.Version` in `Runtime/Rewardrail.cs`, the native
  versions in `Editor/RewardrailDependencies.xml` and `RewardrailIosBuild.PodTag`, and add a `CHANGELOG.md` entry.
