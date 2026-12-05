# HOWTO - build and run (mobile-react)

Pure React Native 0.88 app (no Expo). Commands run from this folder (`mobile-react/`) unless noted.
iOS builds need macOS + Xcode; Android builds work on Linux, macOS and Windows.

## 0. One-time setup

| Tool | Needed for | Notes |
|---|---|---|
| Node 22+, npm | everything | `npm install` once (and after pulling dependency changes) |
| JDK 17 | Android | `java -version` |
| Android Studio / SDK | Android | set `ANDROID_HOME` (e.g. `~/Android/Sdk`) and add `platform-tools` to `PATH`; Gradle downloads missing SDK platforms automatically |
| Xcode 16+, CocoaPods (via Bundler) | iOS | `cd ios && bundle install && bundle exec pod install` (repeat after adding native dependencies) |

Before running the app, start the API (see the root README) so the app has data:
`ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5555` in `api/src/OpenBusinessDirectory.Api`.
Demo login: `demo@example.com` / `Demo1234!`.

API address is set in [src/config.ts](src/config.ts): `http://10.0.2.2:5555/api/v1` (Android emulator), `http://localhost:5555/api/v1` (iOS simulator).
**For production set `apiUrl` to your HTTPS API address before building** (release builds block cleartext HTTP on Android and iOS).

## 1. Development builds

Development = debug build + Metro dev server (hot reload, dev menu).

```bash
npm start                 # terminal 1: Metro bundler (port 8081)
npm run android           # terminal 2: build + install + launch on the running emulator / connected device
npm run ios               # terminal 2 (macOS): build + launch in the iOS simulator
```

First Android build takes a long time (native C++ is compiled for 4 CPU architectures); later builds are incremental.
To build faster for one architecture: `npx react-native run-android --active-arch-only`.

Only the APK, no install: `cd android && ./gradlew assembleDebug` -> `android/app/build/outputs/apk/debug/app-debug.apk`.

## 2. Run on a simulator / emulator

**Android emulator**

1. Android Studio -> Device Manager -> create a device (e.g. Pixel 8, API 35/36 image) and start it
   (or `emulator -list-avds` then `emulator -avd <name>`).
2. `adb devices` must list it as `device`.
3. `npm start`, then `npm run android`. The emulator reaches the API on your computer through `10.0.2.2`, no extra config.

**iOS simulator (macOS)**

1. `xcrun simctl list devices available` to see simulators.
2. `npm start`, then `npm run ios` (or `npx react-native run-ios --simulator "iPhone 16"`).
3. The simulator uses `localhost`, so the default API URL works.

Useful: press `r` in the Metro terminal to reload, `d` for the dev menu; Android emulator `Ctrl+M`, iOS simulator `Cmd+D`.

## 3. Run on a real Android device

1. On the phone: Settings -> About phone -> tap *Build number* 7 times -> Settings -> Developer options -> enable **USB debugging**.
2. Connect via USB, accept the "Allow USB debugging" prompt. `adb devices` must show the device as `device` (not `unauthorized`).
3. Make the API reachable from the phone - pick one:
   * **Same Wi-Fi (simple):** run the API on all interfaces `dotnet run --urls http://0.0.0.0:5555`, allow port 5555 in your firewall,
     and set `apiUrl` in `src/config.ts` to `http://<your-computer-LAN-IP>:5555/api/v1`.
   * **USB tunnel (no config of IPs):** `adb reverse tcp:5555 tcp:5555` and change `apiUrl` to `http://localhost:5555/api/v1` for the device.
4. Run the app: `npm start`, then `npm run android` (the phone must be the only device, or pass `--deviceId <id from adb devices>`).
   Metro is reached over the USB tunnel automatically (`adb reverse tcp:8081 tcp:8081` is run by the CLI; run it yourself if the app
   shows "Unable to load script").
5. Wireless alternative (Android 11+): Developer options -> *Wireless debugging* -> pair with `adb pair <ip>:<port>`, then `adb connect <ip>:<port>`.

Install a debug APK manually: `adb install -r android/app/build/outputs/apk/debug/app-debug.apk` (needs Metro running) or build a
release APK (section 4) which runs without Metro.

**Real iPhone (macOS):** open `ios/OpenBusinessDirectory.xcworkspace` in Xcode, select the project -> *Signing & Capabilities* -> choose your
Team and a unique bundle identifier, connect the phone (enable Developer Mode on iOS 16+), select it as the run destination and press Run.
Use the LAN-IP option above for `apiUrl`.

## 4. Production builds

Always set `apiUrl` to the HTTPS production API first, and bump the version (below). The JS bundle is built into the app
(Hermes bytecode) - no Metro needed.

### Android

**a) Create an upload/release keystore once** (keep it and its passwords safe and out of git):

```bash
keytool -genkeypair -v -storetype PKCS12 -keystore android/app/release.keystore \
  -alias obd-release -keyalg RSA -keysize 2048 -validity 10000
```

**b) Configure signing.** The template signs release builds with the debug key, which Google Play rejects. In
`android/app/build.gradle` add a release config and use it:

```groovy
signingConfigs {
    release {
        storeFile file(System.getenv("OBD_KEYSTORE") ?: "release.keystore")
        storePassword System.getenv("OBD_KEYSTORE_PASSWORD")
        keyAlias "obd-release"
        keyPassword System.getenv("OBD_KEY_PASSWORD")
    }
}
buildTypes {
    release {
        signingConfig signingConfigs.release     // was: signingConfigs.debug
        minifyEnabled enableProguardInReleaseBuilds
    }
}
```

**c) Bump the version** in `android/app/build.gradle`: `versionCode` (integer, must increase for every upload) and `versionName`.
Optionally set a unique `applicationId` (currently `com.openbusinessdirectory`).

**d) Build:**

```bash
cd android
export OBD_KEYSTORE_PASSWORD='...' OBD_KEY_PASSWORD='...'
./gradlew assembleRelease     # APK  -> android/app/build/outputs/apk/release/app-release.apk  (direct install / testing)
./gradlew bundleRelease       # AAB  -> android/app/build/outputs/bundle/release/app-release.aab (Google Play upload)
```

Test the release APK on a device: `adb install -r android/app/build/outputs/apk/release/app-release.apk`.
Smaller APK for one CPU type: `./gradlew assembleRelease -PreactNativeArchitectures=arm64-v8a`.

### iOS (macOS only)

1. `cd ios && bundle exec pod install`.
2. Open `ios/OpenBusinessDirectory.xcworkspace` in Xcode (always the `.xcworkspace`, not `.xcodeproj`).
3. Target *OpenBusinessDirectory* -> *General*: set a unique **Bundle Identifier** (template default is `org.reactjs.native.example...`),
   **Version** (marketing version) and **Build** (must increase for every upload). *Signing & Capabilities*: select your Apple Developer Team
   (Automatic signing is fine).
4. Choose destination **Any iOS Device (arm64)** -> menu **Product -> Archive**. The build uses the *Release* configuration.
5. In the Organizer: **Distribute App** -> *App Store Connect* (TestFlight / App Store) or *Ad Hoc* / *Development* for direct installs.

Command-line equivalent:

```bash
cd ios
xcodebuild -workspace OpenBusinessDirectory.xcworkspace -scheme OpenBusinessDirectory \
  -configuration Release -destination 'generic/platform=iOS' \
  -archivePath build/OpenBusinessDirectory.xcarchive archive
xcodebuild -exportArchive -archivePath build/OpenBusinessDirectory.xcarchive \
  -exportOptionsPlist ExportOptions.plist -exportPath build/export
```

(`ExportOptions.plist` is created by you; Xcode's Organizer can generate one via *Distribute App*.)

Release build in a simulator for a quick check: `npx react-native run-ios --mode Release`.

## 5. Troubleshooting

| Problem | Fix |
|---|---|
| `SDK location not found` | set `ANDROID_HOME` or create `android/local.properties` with `sdk.dir=/path/to/Sdk` |
| App shows "Unable to load script" | Metro not running, or `adb reverse tcp:8081 tcp:8081` (device) |
| App opens but lists are empty / "Cannot reach the server" | API not running, wrong `apiUrl`, firewall, or (real device) API not bound to `0.0.0.0` |
| `adb devices` shows `unauthorized` | unplug/replug, accept the prompt on the phone, or `adb kill-server` |
| Stale JS or odd errors after changing config | `npx react-native start --reset-cache` |
| Android build errors after dependency changes | `cd android && ./gradlew clean`, then rebuild |
| iOS pod errors | `cd ios && bundle exec pod install --repo-update` |
| Port 8081 busy | `npm start -- --port 8082` and `npm run android -- --port 8082` |
