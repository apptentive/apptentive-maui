# Apptentive Maui Plugin Changelog

This document lets you know what has changed in the Xamarin.iOS package. For changes in each version of the native SDK, please see:

- [iOS Changelog](https://github.com/apptentive/apptentive-kit-ios/blob/main/CHANGELOG.md)
- [Android Changelog](https://github.com/apptentive/apptentive-kit-android/blob/main/CHANGELOG.md)

# 2026-12-02 - v7.4.0

- Apptentive iOS SDK 7.4.0
- Apptentive Android SDK 7.4.0

#### Requirements

- .NET 10 (`net10.0-ios`, `net10.0-android`)
- iOS 15.0 or later (required by ApptentiveKit 7.x). Set `SupportedOSPlatformVersion` for iOS to 15.0 in your app's project file.
- Apps built with the iOS 27 SDK (Xcode 27) must adopt the UIKit scene lifecycle: add a `UIApplicationSceneManifest` to `Platforms/iOS/Info.plist` and a `SceneDelegate` class deriving from `MauiUISceneDelegate`. Otherwise the build fails with error MT7199, and the app crashes at launch on iOS 27.
  - With the scene lifecycle, .NET MAUI 10.0.x (up to and including 10.0.130) crashes when the app is closed (`InvalidOperationException: Window was already destroyed` from `applicationWillTerminate:`). This is a MAUI bug, fixed upstream but not yet released. Until a fixed MAUI version is available, add this override to your `AppDelegate`:

    ```csharp
    public override void WillTerminate(UIApplication application)
    {
        // The window was already destroyed in SceneDidDisconnect.
        if (Microsoft.Maui.Platform.UIApplicationExtensions.GetWindow(application) is { Handler: null })
            return;

        base.WillTerminate(application);
    }
    ```

#### New & Improved

- Updated ApptentiveKit for iOS to 7.4.0 (from the official release `ApptentiveKit.xcframework`)
- Updated ApptentiveKit for Android to 7.4.0 (consolidated monolithic `apptentive-kit-android-7.4.0.aar`)
- Region (including EU and CA) and override base URL support
- The SDK can now be remotely disabled, and interaction throttling is configured from the server

#### Bugs Fixed

- iOS: plugin methods can now be called from any thread. ApptentiveKit 7.4 requires calls on the main thread, so the plugin now dispatches every call to the main thread. Previously, calling the plugin from a background thread (for example, `UnreadMessageCount` from `Task.Run`) crashed the app.
- iOS: fixed a crash on `LogOut()` after Message Center had been opened and closed (`Index out of range` in `MessageCenterViewModel`).

# 2024-04-24 - v6.7.0

- Apptentive iOS SDK 6.7.0
- Apptentive Android SDK 6.7.0