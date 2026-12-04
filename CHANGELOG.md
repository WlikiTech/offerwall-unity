# Changelog

All notable changes to the Rewardrail Offerwall Unity plugin.

## [0.1.2] - 2026-12-04

- Install from git: `https://github.com/WlikiTech/offerwall-unity.git#0.1.2`.
- Android: EDM4U takes `com.rewardrail:offerwall:0.1.1`, which checks the device with Google Play Integrity under
  Rewardrail's Google Cloud project. No change to the API.

## [0.1.1] - 2026-12-04

- Install from git: `https://github.com/WlikiTech/offerwall-unity.git#0.1.1`.
- Android: EDM4U takes `com.rewardrail:offerwall:0.1.0` from Rewardrail's Maven repository
  (`https://offer.trackopia.in/maven`), listed in `Editor/RewardrailDependencies.xml`. No change to the API.

## [0.1.0] - 2026-12-04

First release.

- `Rewardrail.Init`, `SetUser`, `ShowOfferwall`, and the events `OnOfferwallShowed`, `OnOfferStarted`,
  `OnOfferwallClosed` and `OnFailed`, all raised on Unity's main thread.
- Android: wraps the Android SDK `com.rewardrail:offerwall:0.1.0` (API 23+) through JNI. `SetAdvertisingIdConsent`.
- iOS: wraps the iOS SDK `RewardrailOfferwall` 0.1.0 (iOS 14+) through an Objective-C++ / Swift bridge.
  `SetAdvertisingId`.
- Unity Editor and other platforms: a stub that logs a warning and reports `UnsupportedPlatform`.
- External Dependency Manager (EDM4U) dependencies, an iOS build step (Podfile source, iOS 14, Swift settings) and
  R8 keep rules for Android.
- Basic sample.
