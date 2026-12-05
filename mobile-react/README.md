# Open Business Directory - mobile (pure React Native)

Same app as [../mobile](../mobile) but built with the plain React Native CLI (React Native 0.88, **no Expo**).

| Concern | Library |
|---|---|
| Navigation | `@react-navigation/native`, `native-stack`, `bottom-tabs`, `react-native-screens`, `react-native-safe-area-context` |
| Server state / client state | `@tanstack/react-query` (infinite queries), `zustand` |
| Localization | `i18next` + `react-i18next` (English + Myanmar; device language via `Intl`) |
| Secure storage (tokens, prefs) | `react-native-keychain` (Keychain / Keystore) |
| Icons | `@react-native-vector-icons/ionicons` (static font entry point) |
| Google / Facebook sign-in | `@react-native-google-signin/google-signin`, `react-native-fbsdk-next` |

Source layout (`@/` is an alias for `src/`, configured in `babel.config.js`, `tsconfig.json`, `jest.config.js`):

```
src/App.tsx               providers, hydration of stores, status bar
src/navigation/           root stack + bottom tabs, typed params, imperative navigationRef
src/screens/              Home, Explore, Favorites, Profile, Login, Register, BusinessDetail, BusinessForm, MyBusinesses, EditProfile
src/components/           AppText, Button, TextField, SelectSheet (slide-up drop-downs), PagedList (pull-to-refresh + lazy loading), ...
src/api/                  fetch client (token refresh, X-Screen-Name page-activity header, ApiError), endpoints, types
src/store/                auth (session) and preferences (language, theme) stores
src/i18n/                 en.ts / my.ts (my.ts is type-checked against en.ts)
```

## Run

Prerequisites: Node 22+, JDK 17, Android SDK (and Xcode + CocoaPods for iOS). See the React Native
[environment setup](https://reactnative.dev/docs/set-up-your-development-environment).

```bash
npm install
# iOS only: (cd ios && bundle install && bundle exec pod install)
npm start                 # Metro
npm run android           # in another terminal, with an emulator running (or: npm run ios)
```

The API URL is in [src/config.ts](src/config.ts) (`http://10.0.2.2:5555/api/v1` on the Android emulator,
`http://localhost:5555/api/v1` on iOS). For a physical device use your computer's LAN address. Start the API first
(see the root README); in Development it allows any CORS origin and seeds `demo@example.com` / `Demo1234!`.

Android debug builds allow cleartext HTTP; release builds do not, so use HTTPS in production.

## Social sign-in (optional)

Manual email/password sign-in works out of the box. Google and Facebook need credentials; until they are set the buttons
show "This sign-in method is not configured yet."

* **Google**: create an OAuth *web* client and Android/iOS clients in Google Cloud Console (register the debug/release SHA-1
  for Android), then set `googleWebClientId` in `src/config.ts`. Add the same web client id to the API setting
  `SocialAuth:GoogleClientIds`. On iOS also add the reversed client id URL scheme, see the
  [library docs](https://react-native-google-signin.github.io/docs/setting-up/ios).
* **Facebook**: create a Facebook app, then replace the placeholders in `android/app/src/main/res/values/strings.xml`
  (`facebook_app_id`, `facebook_client_token`), set `facebookAppId` in `src/config.ts`, and configure the API settings
  `SocialAuth:FacebookAppId` / `FacebookAppSecret`. iOS needs the `FacebookAppID` / `FacebookClientToken` keys, the URL
  scheme and the `AppDelegate` initialisation from the [fbsdk-next docs](https://github.com/thebergamo/react-native-fbsdk-next#ios).

## Quality checks

```bash
npm run lint       # ESLint (@react-native config)
npx tsc --noEmit   # strict type-check
npm test           # Jest + React Native Testing Library (43 tests)
```

## Notes on differences from the Expo app

* Routing is React Navigation instead of Expo Router (same screens and behaviour).
* Device language is read through `Intl.DateTimeFormat().resolvedOptions().locale`.
* Social sign-in uses the native Google/Facebook SDKs instead of a browser-based `expo-auth-session` flow.
* The icon font is bundled natively (Android assets / iOS `UIAppFonts`), not loaded through `expo-font`.
