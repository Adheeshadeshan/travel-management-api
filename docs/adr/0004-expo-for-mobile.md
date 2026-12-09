# ADR-0004: Expo for the React Native app

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The mobile app must run on Android and iOS from one TypeScript codebase. Development happens on Windows, without a Mac and with no budget for paid developer services.

## Decision

Use **Expo** with:
- **Expo Router** for file-based navigation.
- **Development builds** when native modules are needed, and **Expo Go** for quick testing on real devices.
- **EAS Build** (free tier) for Android APK and app bundle builds in the cloud.
- Expo SDK libraries for secure storage (`expo-secure-store`), camera and document picking, and notifications.

## Consequences

**Positive**
- The approach recommended by the React Native team for new apps.
- iOS can be tested from Windows using Expo Go on an iPhone; EAS can build iOS in the cloud.
- Managed native configuration and upgrades; fewer Android Studio and Xcode problems.
- Over-the-air updates (EAS Update) are available later.

**Negative / trade-offs**
- EAS free tier has a monthly build limit.
- Publishing to the App Store or TestFlight still needs the Apple Developer Program ($99/year), which is outside the budget. The Android APK is the public demo.
- A few uncommon native libraries need a development build instead of Expo Go.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Bare React Native CLI | More native setup; iOS builds need a Mac |
| Flutter | Different language (Dart); doesn't share TypeScript skills with the web app |
| .NET MAUI | Smaller ecosystem for this kind of app; doesn't match the requested stack |
