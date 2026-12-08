# DasGoImp — Project Memory

## 1. Project & Stack
- **Purpose:** Dasmariñas, Cavite commuter & jeepney route-finding app featuring an interactive map, route setup, jeepney recommendations, LTFRB 2026 fare estimation, saved routes, and community Q&A.
- **Language & Framework:** C# / XAML on .NET 9 MAUI (`net9.0-android`, `net9.0-ios`, `net9.0-maccatalyst`, `net9.0-windows10.0.19041.0`; `Nullable=enable`, `ImplicitUsings=enable`, `RootNamespace=DasGoImp`).
- **Build & Run Commands:**
  - Windows: `dotnet build DasGoImp\DasGoImp.csproj -f net9.0-windows10.0.19041.0`
  - Android: `dotnet build DasGoImp\DasGoImp.csproj -f net9.0-android`
- **Key Dependencies:** `Microsoft.Maui.Controls`, `Microsoft.Extensions.Logging.Debug` (9.0.8); client-side `maplibre-gl@5.2.0` UMD (OpenFreeMap `liberty` style) with automatic `leaflet@1.9.4` 2D raster fallback (Carto Voyager / OpenStreetMap) inside `WebView`, OpenStreetMap Nominatim HTTP search, and MAUI `Geolocation` / `Permissions`.

## 2. Architecture & Data Shapes
### Directory Layout
- `DasGoImp.sln` — Solution root.
- `firestore.rules` — Cloud Firestore security rules for `users/{userId}`, `savedRoutes`, and `qaPosts`.
- `DasGoImp/` — Single-project MAUI app:
  - **Entry & Shell:** `App.xaml(.cs)` (starts at `NavigationPage(new LandingPage())` and switches root to `AppShell` via `NavigateToMainApp()` / `NavigateToLanding()`), `AppShell.xaml(.cs)` (4-tab `TabBar`: Home, Saved, Q&A, Profile + Shell route registrations), `MauiProgram.cs` (Firebase DI configuration, Android WebView + `AuthEntry` borderless handler), `GlobalXmlns.cs`, `MainPage.xaml(.cs)` (unused template).
  - **Auth Flow Pages:** `LandingPage.xaml(.cs)` (auto-restores persisted Firebase session + `hero.png`), `LoginPage.xaml(.cs)`, `SignUpPage.xaml(.cs)`.
  - **Services:** `Services/LocationService.cs`, `Services/PlaceSearchService.cs`, `Services/AuthModels.cs` (`UserAccount.Id`, `DisplayUsername`), `Services/AuthSessionStore.cs` (local `Preferences` token store & Firestore user profile sync), `Services/AuthService.cs` (Firebase Authentication + session lifecycle and `CurrentUserChanged`), `Services/ProfileService.cs` (display name & password updates), `Services/UserSettingsService.cs` (persisted default passenger classification, road snapping, and auto-locate preferences).
  - **Data Layer (`DasGoImp.Data` & `DasGoImp.Data.Firebase`):** `Data/{DataEntities,IRepositories,LocalSavedRouteRepository,LocalQaRepository,AppDataServices}.cs`, plus `Data/Firebase/{FirebaseException,FirebaseConfig,FirebaseAuthClient,FirebaseProfileClient,FirestoreDocumentMapper,FirestoreRestClient,FirebaseSavedRouteRepository,FirebaseQaRepository}.cs` (Cloud Firestore REST repositories for `users/{uid}/savedRoutes` and `qaPosts`).
  - **Route Flow Pages:** `HomePage.xaml(.cs)` -> `SetRoutePage.xaml(.cs)` -> `RecommendRoutePage.xaml(.cs)` (single persistent map + bottom-sheet pipeline hosting `RouteOverviewPanel` ↔ `RideDetailsPanel` ↔ `EstimatedFarePanel`; standalone `RideDetailsPage.xaml(.cs)` and `EstimatedFarePage.xaml(.cs)` kept for Shell route compatibility).
  - **Reusable UI Components:** `Views/Components/{AuthEntry.cs,AuthInputField.xaml(.cs),CurrentLocationButton.xaml(.cs),DraggableBottomSheet.xaml(.cs),RouteOverviewPanel.xaml(.cs),RideDetailsPanel.xaml(.cs),EstimatedFarePanel.xaml(.cs),RecommendationCardView.xaml(.cs),TripGuideTimelineView.xaml(.cs),FareClassificationSelectorView.xaml(.cs)}`, plus `Views/MapAssetLoader.cs` (cached dual-engine HTML assembler).
  - **Routing Engine (`DasGoImp.Routing`):** `Routing/{TransitModels,GeoMath,DasmarinasStopsData,DasmarinasLandmarksData,DasmarinasRoutesData,DasmarinasSecondaryRoutesData,TransitNetwork,McRaptorModels,McRaptorJourneyBuilder,McRaptorRouter,JourneyRecommendationMapper,RoadGeometryService,MapRouteBridge}.cs`.
  - **Other Pages:** `SavedRoutesPage.xaml(.cs)`, `QaPage.xaml(.cs)`, `QaPostThreadPage.xaml(.cs)`, `AddPostPage.xaml(.cs)` (modal), `ProfilePage.xaml(.cs)`, `EditProfilePage.xaml(.cs)`, `SettingsPage.xaml(.cs)`.
  - **Models & Data:** `RouteModels.cs`, `QaPost.cs`, `QaComment.cs`.
  - **Assets & Platforms:** `Resources/Raw/{firebase-config.json,home-map.html,map-maplibre.js,map-leaflet.js}` (Firebase project config + MapLibre GL UMD + Leaflet 2D fallback + JS bridge), `Resources/Images/{hero.png,*.svg}` (including `auth_{user,mail,lock,eye,eye_off}.svg`), `Resources/Styles/{Colors,Styles}.xaml`, `Platforms/{Android,iOS,MacCatalyst,Tizen,Windows}/`.

### Core Models & Data Contracts
- **`PlaceItem`** (`RouteModels.cs`): `Name`, `Address`, `Latitude`, `Longitude`, `IsSaved` (mutable).
- **`RouteSelection`** (`RouteModels.cs`): `StartingPoint` (`PlaceItem`), `Destination` (`PlaceItem`), optional `SavedRouteId`; computed `RouteTitle`, `DistanceKm` (Haversine via `Location.CalculateDistance`, min `0.5`), `DestinationSubtitleWithDistance`, `SummaryStatsText`.
- **`RideRecommendationOption`** (`RouteModels.cs`): `Name`, `DurationText`, `RideSummaryText`, `BaseFare`, `VehicleBadgeText`, `ViaText`, `BoardAtText`, `PlacardsInstruction`, `DropOffInstruction`, `WalkInstruction`, `FareBreakdownLabel`, `FormattedFare`, `TotalDistanceKm`, `TotalMinutes`, `TransferCount`, `OptimizationTag`, `Legs` (`IReadOnlyList<TransitLeg>`), `SummaryStatsText`.
- **`RouteDataStore`** (`RouteModels.cs`): `RecentPlaces`, `AllSearchablePlaces` (includes all 96 Dasmariñas stops), `SavedRoutes` (`ObservableCollection<RouteSelection>`, scoped to `AuthService.CurrentUser` via `AppDataServices.SavedRoutes`), `DefaultStartingPoint`, `DefaultDestination`, `RefreshSavedRoutesForCurrentUserAsync()`, `IsRouteSavedForCurrentUserAsync(RouteSelection)`, `TrySaveRouteAsync(RouteSelection)`, `GetRecommendationsForRoute(RouteSelection)` (backed by `McRaptorRouter`).
- **`QaPost`** (`QaPost.cs`): `INotifyPropertyChanged` model with `Id`, `AuthorUserId`, `Author`, `Title`, `Body`, `Age`, `CreatedAtUtc`, `Likes`, `IsLikedByCurrentUser`, `Comments`, `UpdateLikeState(...)`, `UpdateCommentsCount(...)`; computed `LikesText`, `LikeButtonColor`, `CommentsText`, `SearchText`.
- **`QaComment`** (`QaComment.cs`): `Id`, `PostId`, `AuthorUserId`, `Author`, `Body`, `Age`, `CreatedAtUtc`, computed `AuthorInitial`.
- **Map JS Bridge** (`Resources/Raw/home-map.html`, `map-maplibre.js`, `map-leaflet.js`, `Views/MapAssetLoader.cs`): `window.setMapCenter(lat, lon, zoom)`, `window.setUserLocation(lat, lon)`, `window.setRouteLocations(startLat, startLon, destLat, destLon)`, and `window.renderTransitRoute(payload)` (colored multi-leg polylines, dashed walk legs, stop markers & popups, `fitBounds`) backed by `window.pendingMapCommands` drained once either MapLibre GL (WebGL2) or Leaflet 2D fallback loads. Android `WebViewHandler` configures DOM storage, mixed content, and `WebChromeClient` in `MauiProgram.cs`.

## 3. Strict Coding Rules
- **Modularize files once they exceed 250–300 lines.** (`RideDetailsPage.xaml` and `EstimatedFarePage.xaml` were modularized into `Views/Components/`; all routing and UI files are ≤ 261 lines except `Styles.xaml`.)
- **Always output complete code when generating edits**—never use placeholder comments like `// your code here` or truncate existing working logic.
- **Preserve existing architecture and working features** unless explicitly asked to refactor.
- Maintain `Shell.NavBarIsVisible="False"` on custom-header pages, the `#F6A000` orange brand accent, and existing code-behind navigation patterns.

## 4. Status & Decisions Log
### Working
- Firebase Auth onboarding flow: `LandingPage` (`hero.png` + auto-restore persisted session + `Get Started` / `SIGN IN`), `LoginPage` (`Email`, `Password` toggle, `Forgot Password?` email reset flow), `SignUpPage` (`Full Name`, `Email`, `Password`, `Confirm Password`), backed by `AuthService` (`FirebaseAuthClient` REST API + `Preferences`-persisted refresh session) and wired to `ProfilePage` (initials, user details, `EditProfilePage`, `SettingsPage`, `Sign Out`).
- Functional `EditProfilePage` (live avatar/handle preview, Firebase Auth + Firestore display name update, verified password change, reset email trigger) and `SettingsPage` (default LTFRB 2026 passenger type synced to `FareClassificationSelectorView`, road-snapping toggle for `RoadGeometryService`, startup auto-locate toggle for `HomePage`, route cache & saved routes cleanup).
- 4-tab `AppShell` navigation (`Home`, `Saved`, `Q&A`, `Profile`).
- Interactive MapLibre GL map centered on Dasmariñas (`120.94, 14.33`) with GPS locate (`OnLocateClicked`), tap markers, and start/destination route pins.
- End-to-end route UI flow: `HomePage` search bar tap/focus -> `SetRoutePage` (Recent/Saved filter tabs, live search, active input border) -> `RecommendRoutePage` (single persistent map + `DraggableBottomSheet` stepping between `RouteOverviewPanel`, `RideDetailsPanel`, and `EstimatedFarePanel` without switching pages/activities on forward/back navigation).
- `SavedRoutesPage` bound to per-account `RouteDataStore.SavedRoutes` (persisted in Cloud Firestore under `users/{uid}/savedRoutes` via `FirebaseSavedRouteRepository`), opening `RecommendRoutePage` on tap.
- `QaPage` live post search, persistent like toggling (`FirebaseQaRepository` on `qaPosts`), modal `AddPostPage` (explicit dark-text input fields posting under the signed-in user's `DisplayUsername`), and `QaPostThreadPage` (centered post header with bottom-right metrics, chronological comments under `qaPosts/{postId}/comments`, and pinned comment composer auto-focused from feed comment buttons).
- **McRAPTOR Dasmariñas Transit Routing Engine:** 96 road-calibrated stops across 8 Dasmariñas corridors and 25 bidirectional route pairs (50 directed routes) inside the DC gray box; multi-criteria Pareto search across arrival time, LTFRB 2026 fare, and walking distance with 500m transfer footpaths, explicit walk legs for off-route/unreachable segments (and `Walk Direct` fallback when transit is unreachable or counterproductive), live road-aligned snapping via `RoadGeometryService` (OSRM Driving + OSM Foot with in-memory cache), and MapLibre GL multi-leg polylines + stop markers across `RecommendRoutePage`, `RideDetailsPage`, and `EstimatedFarePage`.
- Stops and landmarks are geo-verified against OSM/Nominatim and snapped to OSRM corridor roads; `SetRoutePage` has a live Nominatim fallback bounded to Dasmariñas; saved routes get their coordinates corrected on load via `DasmarinasLandmarksData.Correct`.
- Windows target (`net9.0-windows10.0.19041.0`) compiles cleanly with 0 warnings / 0 errors.

### Next Up
- Expand transit network beyond Dasmariñas (Bacoor, Imus, GMA, Trece Martires, Silang) when ready.

### Key Decisions
- **Firebase Authentication & Cloud Firestore via REST (`Data/Firebase/` + `Resources/Raw/firebase-config.json`):** Chosen over platform-specific native Firebase SDKs so authentication and Firestore persistence work identically across Windows (`net9.0-windows10.0.19041.0`) and Android (`net9.0-android`) without binding conflicts; session tokens persist in `Preferences.Default` (avoiding `SecureStorage` crashes on unpackaged Windows MAUI builds).
- **WebView + Dual-Engine Map (`home-map.html` + `map-maplibre.js` + `map-leaflet.js`):** Chosen over native map SDKs to avoid API keys and keep cross-platform rendering consistent; automatically falls back from MapLibre GL UMD (`5.2.0`) to Leaflet (`1.9.4`) raster tiles when WebGL2 or vector tiles fail (such as on Android emulators), with `MapAssetLoader` caching the assembled HTML and `window.pendingMapCommands` buffering early JS calls.
- **`HomePage` search bar opens `SetRoutePage`:** Focusing, tapping, or submitting `PlaceSearchBar` pushes `SetRoutePage` with an `_isNavigatingToSetRoute` re-entrancy guard to prevent double navigation (Nominatim `SearchPlaceAsync` remains in `HomePage.xaml.cs`).
- **In-memory `RouteDataStore` boundary:** Decouples route UI pages from routing computation so McRAPTOR can slot behind `RouteSelection` and `RideRecommendationOption` without rewriting XAML layouts.
- **Single-page bottom-sheet route pipeline (`RecommendRoutePage`):** Stepping between Route Overview, Ride Details, and Estimated Fare swaps panels inside `DraggableBottomSheet` with slide/fade transitions and intercepts `OnBackButtonPressed()` so forward and back navigation never reloads the map or changes the active page/activity.
- **Separate POI landmarks and transit stops (`DasmarinasLandmarksData` vs `DasmarinasStopsData`):** Landmarks store true building/POI coordinates while transit stops sit on road corridors; the routing engine walks from the true POI to the nearest stop rather than conflating landmarks with jeepney stops.
- **Navigation & Styling:** Bottom-sheet overlays on map pages, `Navigation.PushAsync`/`PopAsync` for the route flow, and `PushModalAsync` for `AddPostPage`.

