# Scene bake and Editor test evidence

Date: 2026-12-03. Unity **6000.6.11f1**, active Editor connected through MCP for Unity 3.4.12. Scene: `Assets/AstroSpace/Scenes/AstroSpace.unity`.

## Permanent scene objects

Ran the Editor menu `Astro Space/Scene 3D/Simpan Objek ke Scene`. Unity Console reported: `Astro Space: saved 24 catalog objects to Assets/AstroSpace/Scenes/AstroSpace.unity.` The scene was saved.

Inspected the saved scene on disk and in the active Editor:

- Scene YAML: 445,859 bytes; 109 GameObject records, 56 MeshFilter records, none with a null mesh.
- `Assets/AstroSpace/SceneAssets`: 23 `.asset` meshes and 56 `.mat` materials at inspection.
- Hierarchy includes `AstroSpace Runtime/Portal/Cosmos Content` with `Solar System`, `Milky Way`, `Nearby Stars`, and `Other Galaxies`. The sky, distant stars, simulation room, and portal guide roots are saved as inactive authoring-hidden roots, not runtime-only preview objects.
- The serialized `sceneObjects.bodies` array contains all 24 catalog IDs.

## Play Mode smoke test

Through the active Editor, entered Play Mode and inspected the live component through Unity MCP. Verified `HasBakedScene == true`, `Bodies.Count == 24`, and all 24 bodies had non-null targets. Solar-system bodies were active at overview; stellar and galaxy targets become active at their respective scale levels.

A scripted controller smoke test exited Home, selected Earth and checked the high-detail mesh, switched to stellar and galaxy scale states, and confirmed a nonempty UI Toolkit tree. Assertions returned `earthDetail=True`, `stellarScale=True`, `galaxyScale=True`, `uiTree=True`, and `homeDismissed=True`. Console error query returned zero. Then exited Play Mode and inspected the still-saved content hierarchy with the four groups and children.

## Reference parity follow-up (2026-12-04)

Source scope remains the standalone reference at `D:/ProjectUnity/Refrence/Astro-Space-v1.1.1.html`; web site and original source project were not modified. Visual parity updates were applied to native shaders and procedural galaxy/star/ring generation by a separate implementation pass. Unity 6000.6.11f1 imported and compiled those edits. The Editor smoke check in Play Mode confirmed 24 bodies and 24 targets; Earth inspection mesh detail; Milky Way visibility at stellar scale; other galaxies at intergalactic scale; cube room visibility. A subsequent Edit Mode check confirmed 14 room meshes, portal Y=58 and 24 serialized body references. 

An EditMode test run was requested while the Editor was entering/playing; the Test Framework could not initialize its bootstrap scene (`CreateBootstrapSceneTask` / `RestoreSceneSetupTask` InvalidOperationException). This is a test harness failure, not an application defect or passing test. After stopping Play Mode, direct Edit Mode checks passed for room persistence, portal position, and catalog refs. No visual screenshot comparison, Android build, or hardware AR test has been established. Thus full pixel-perfect/end-to-end parity is not yet claimed.

## Cube room and ceiling portal

Saved `Simulation Room/Cube Interior` into the main scene. It contains 14 mesh objects, including a floor, four walls and four ceiling panels surrounding the portal opening. Edit Mode inspection after stopping Play confirmed the room was active, the portal and its guide were at local Y=58, and all 24 catalog references remained saved. A Play Mode check confirmed the room meshes, 24 live targets, Earth detail, stellar and galaxy scales, and the UI tree. The final Console query returned zero errors. This checked scene structure and runtime state, not a visual comparison or an Android device.

## Limits / follow-up

This is an Editor Play Mode smoke test, not a device test. The pick test ray hit the Sun; body picking was not comprehensively tested. APK build, Android hardware behavior, camera permission/passthrough, and orientation sensor behavior remain unverified. AR is orientation-based passthrough, not ARCore/SLAM positional tracking. Scene View framing is Editor UI state; select `Cosmos Content` and press **F** to frame it.

After the editor-safety changes to `CosmosWorld.cs`, explicitly requested a Unity script refresh/compile. The Editor's compile timestamps advanced; Console error query returned zero. Repeated the Play Mode smoke test against that compiled version: `playing=True`, `bodies=24`, `targets=24`, `earthDetail=True`, `stellarScale=True`, `galaxyScale=True`, `uiTree=True`, and `homeDismissed=True`; Console again returned zero errors. Exited Play Mode, ran the save menu again, and confirmed Edit Mode has four content groups and all 24 serialized body references. APK and device tests were not run in that pass.

## Native UI and catalog retest (2026-12-04)

- Unity **6000.6.11f1**, same active Editor. The baked scene restored 24 catalog records and 24 live targets on entering Play Mode. The UI Toolkit document had one root child and a nonzero layout for the landing 3D button.
- A scripted runtime smoke check verified the Earth mesh switched from 693 to 2,665 vertices on selection, the Milky Way and other galaxies became active at their respective scale presets, and the cube interior was active in overview.
- Invoked UI Toolkit button callbacks in Play Mode: `enter3d`, `scale0`, `scale1`, `scale2`, `play`, `toggleLabels`, `homeButton`. They resulted in 3D entry, zoom presets `26/54/84`, paused animation, disabled labels, and return to the landing screen. This exercises button bindings, not pointer/touch hit-testing. Unity Console returned zero errors/warnings in the final query.
- Reran Unity Test Framework in confirmed Edit Mode. It completed without the earlier bootstrap exception but discovered **0 tests**, so this is not an automated test pass for the app.
- Screenshot comparison with the HTML and testing on an Android device remain outstanding. Pinch input and camera/gyro behavior were not verified on hardware.

## Runtime control, catalog, and landing parity evidence (2026-12-04)

- Active Editor, Unity **6000.6.11f1**, Play Mode at 452×687. Refreshed current edits and queried Console: zero compiler errors/warnings (one transient MCP WebSocket-not-initialised notice appeared in an earlier refresh query; it was not a Unity compilation diagnostic).
- Captured `Docs/Parity/unity-home-452x687-current-1.png` and compared with `html-home-452x687.png`. Measured key bounds in the live UI Toolkit tree: preview `(16,80,405,289)` vs HTML `(16,80,405,288.53)`; title y=393 vs 392.53; lede y=447 h=45 vs 446.5 h=45; 3D button y=508 h=69 vs 507.5 h=68.69; AR button y=589 h=69 vs 588.19 h=68.69; footer y=678 h=57 vs 676.88 h=57.75. This is close geometric parity, not pixel-identical rendering. The native Earth/Moon preview was also sampled with Earth's rotation reset and paused in `Docs/Parity/unity-home-reference-rotation-paused.png` to distinguish spin timing from a texture-orientation mismatch. Framing and initial orientation are close, but star brightness and density, atmosphere edges, text, and scrollbar style still differ visibly.
- UI Toolkit `Clickable.SimulateSingleClick` exercised the three catalog tabs: 10 solar, 6 star, 8 galaxy rows. Clicking each generated row selected 24/24 distinct catalog IDs. Tested menu sound and zenith commands, portal pin position, light/dark theme toggle, credits disclosure, and reset-to-home. Results: sound toggled on, zenith returned camera to origin, portal pin was 58 units along view direction, theme class toggled, and credits body expanded. These are Editor runtime callback checks, not physical pointer/touch tests.
- Controller checks returned scale presets 26/54/84, label visibility toggled, animation pause/resume toggled, and a generated ambient AudioSource on sound activation. `Docs/Parity/unity-explorer-earth-catalog-closed.png` shows the native viewport, Earth label, collapsed inspector and control sheet; `Docs/Parity/unity-explorer-earth-inspector.png` shows the same controls with the menu open. `Docs/Parity/unity-catalog-452x687-runtime.png` shows the tabbed native catalog.
- One direct inspector `closeInfo` simulation returned `Selected == null`, with the info card `hidden` on the later frame; this was verified by scripted callback simulation, not physical pointer/touch timing. The Earth-selected screenshot above was taken before closing the inspector.
- `Docs/Parity/unity-home-452x687-current-3.png` is the latest controlled comparison (Earth reset to its source orientation, spin paused). Both screenshots show mainland Asia and a Moon at approximately the same screen position. The free-running capture can show different continents because its spin time is not synchronized with the reference. Visual differences remain in the star field, atmosphere, typography, and scrollbar. Drag/pinch/touch hit-testing, gyro/camera passthrough on physical Android, APK, and automated tests remain outstanding. AR remains explicitly unverified.
- An Android APK build was requested after the Play Mode checks, but the Unity MCP server/editor connection restarted before build status or output could be confirmed. No APK was found at the expected `Builds/Android/AstroSpace.apk` path; treat Android build as **unverified/not completed**.

## Android device build and AR smoke test (2026-12-22)

- Built a debug APK from the Android target with the single `AstroSpace` scene (ARM64, IL2CPP, minSdk 26, Vulkan) and Android application id `com.fahmyzzar.astrospace`. Build succeeded with 0 errors (1m06s; APK ~32.9 MB at `Builds/Android/AstroSpace.apk`, git-ignored). Installed with `adb install -r` on a physical **realme RMX3301 (Realme GT 2 Pro), Android 15 (SDK 35), arm64-v8a, 1080×2412**.
- Device sensor inventory (`dumpsys sensorservice`): BOSCH BMI26x gyroscope and accelerometer present. `AndroidManifest` in the APK declares `android.permission.CAMERA`.
- Cold launch: landing screen with the Bumi–Bulan preview, "Jelajahi alam semesta.", **Visualisasi 3D** and **Mode AR** appeared (`Docs/Android/android-02-landing.png`). The 3D explorer rendered the Solar System with labels on device (`android-01-launch.png`).
- The first AR attempt on device exposed three build-only defects, all fixed afterwards: `GameObject.CreatePrimitive` needed a stripped `MeshCollider` physics component (replaced by a generated quad mesh with `MeshFilter`/`MeshRenderer`); `Shader.Find("AstroSpace/CameraFeed")` returned null because the shader was not included in the player (added to Always Included Shaders in `GraphicsSettings.asset`); legacy `Application.RequestUserAuthorization` was not sufficient for the Android camera permission (Android now uses `UnityEngine.Android.Permission`; the legacy path remains for Editor/other platforms).
- Rebuilt and reinstalled. Tapping **Mode AR** on the landing screen produced live rear-camera passthrough with the Solar System overlay and status "Mode AR · Tertempel · Tata Surya" (`Docs/Android/android-03-ar-passthrough.png`, `android-04-ar-menu.png`). On the re-tested build Android reported `android.permission.CAMERA: granted=true`.
- Sensor activity: while AR was active, `dumpsys sensorservice` showed process `com.fahmyzzar.astrospace` (as `com.unity3d.player.H`) registered for the Rotation Vector sensor at 20 ms (50 Hz), with gyroscope/accelerometer handles active. Tapping **Mode Simulasi** returned to the 3D space view (`android-05-back-to-3d.png`) and the gyroscope/Rotation Vector registrations were released (gyroscope connections 3 → 2).
- Remaining device log findings: one non-fatal engine entry at startup, `java.lang.ClassNotFoundException: com.google.android.play.core.assetpacks.AssetPackManager` (Play Asset Delivery is not packaged in this debug build). Unity Console still reports the Input Manager deprecation notice and missing-script notices on leftover `Assets/XR` simulation settings assets after switching to Android. No script error, crash, or rendering error was logged during the device run.
- Limits: this is a **debug** APK signed with the debug key, tested on one physical device. Release signing/AAB, other devices, touch/pinch ergonomics on hardware, long AR sessions, and full visual parity were not validated here. AR remains rotation-only camera passthrough (3DoF), not SLAM/plane tracking.
