# Unity architecture

## Locked toolchain
- Unity: **6000.6.11f1**, existing user install under `D:\UnityHubEditor\6000.6.11f1`.
- Target: native Unity app, Android as shipping target; Windows Editor for dev/tests.
- URP only; C# / UI Toolkit + responsive UXML/USS; UI rendering via UIDocument. No WebView.
- Mount project in Editor interactively for MCP/scene validation only after batch imports finish; do not run multiple Editors on the same project.

## Module boundaries
- `Scripts/Camera`: reads input and AR state; owns first-person camera quaternion/look and portal/focus transforms.
- `Scripts/Astronomy`: complete solar + deep-sky world, materials/shaders/points/textures, selection targets, oscillation/animation.
- `Scripts/UI`: UI Toolkit layout, labels, catalog, info card, controls, sounds/theme and controller synchronization.
- `Scripts/Core`: data assets, app coordination/controller, logging, build automation.
- `Scripts/Settings`: options, quality, Android/AR bootstrap conditions.
- `Scripts/Tests`: runtime checks and assertions.

## Data flow
1. Original records imported once as `CelestialBodies.asset`.
2. `CosmosWorld` constructs bodies and registers `CelestialBody` selection targets.
3. `AstroController` exposes camera/input and world state to `AstroUI`.
4. UI input changes controller/world; frames read deterministic state for status/label/catalog/info.

## Coordinate/API conventions
- `AstroSpace` namespace.
- `CosmosWorld.Bodies`, `Portal`, `Content`, `SetView()`, `Playing`, `Pick()`.
- `AstroController` owns `World`, `ViewCamera`, home/AR/label/playing/portal state, zoom/pitch/selected/status, `Preview`, input/navigation/action API listed in the implementation documents.
- UI initializes with `UIDocument` and a controller, and owns pointer input for the transparent viewport.

## Android and AR
- ARM64, package and camera permissions handled through Unity APIs/settings.
- Orientation-only camera overlay for direct web parity; ARCore/AR Foundation spatial tracking only as a separate, hardware-tested optional route.
- Quality presets change resolution/texture/label/point systems measurably; build output remains `Builds/Android/AstroSpace-Unity-v1.0.0-debug.apk`.
