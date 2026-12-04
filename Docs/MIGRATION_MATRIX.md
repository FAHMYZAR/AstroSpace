# Migration Matrix — Web (Three.js) → Unity

Target: Unity port under `D:\ProjectUnity\AstroSpace`. Web source is read-only reference; this table is the work plan. Priority: P0 must-have · P1 should-have · P2 nice-to-have.

## 1. Data & content

| Web source | Unity destination | Notes | Pri |
|---|---|---|---|
| `SOLAR_OBJECTS` + `moonData` (10) | ScriptableObjects / JSON (`SolarBody`: id, displayName, category, color, radius, orbitRadius, orbitSpeed, descID, metrics[4], approachDist, flags) | Keep Indonesian strings; convert `hex` → `Color`; orbit values are game-feel — re-tune to Unity units | P0 |
| `STAR_OBJECTS` (6), `GALAXY_OBJECTS` (8) | Same pipeline (`Star`, `Galaxy` + pos/tilt/scale/type) | Positions are authored-scene coords, not real parsecs — preserve composition | P0 |
| `lean / flattening / spinRates` tables | Fields on `SolarBody` (axial tilt°, oblate Y-scale, spin rad/s) | Direct copy | P0 |
| 30 textures (`assets/textures/`) | `Assets/Textures/...` (WebP→PNG/ASTC; `earth_layers` keep channels RGB) | Verify `ring.png` U = inner→outer; `gal_*` as Sprite + particle tint ref; `sky.webp` → skybox | P0 |
| `bake_procedural.py` outputs | **Do not port script** — import baked files | Seeds recorded in ASSET_INVENTORY if re-bake ever needed | P1 |
| UI strings / toasts / credits | Localization table (ID first) + persistent credits screen | CC BY 4.0 attribution legally required | P0 |

## 2. Rendering (custom shaders → URP/HLSL or Shader Graph)

| Web | Unity approach | Pri |
|---|---|---|
| Planet day/night + Earth pack (cloud/city/ocean/fresnel) | 1 Lit-based custom shader, `earth_layers` masks; cloud UV scroll uniform | P0 |
| Sun/star photosphere + limb darkening | Unlit shader w/ noise tex (`sun_small` R) + fresnel limb | P0 |
| Atmosphere shell (additive BackSide ×1.023) | Second inverted-hull material or fresnel pass | P0 |
| Canvas halos (sun/star/galaxy glows) | Billboard sprites w/ radial-gradient texture generated once | P0 |
| Saturn textured ring + Uranus analytic thin ring + planet shadow | Transparent ring shader, planet-shadow uniform | P0 |
| Point-field stars / galaxy particles (seeded distributions) | `ParticleSystem` or `Graphics.DrawProcedural`/VFX Graph; keep seeds/counts (MW 5600 / others 1050, sky 1700 desktop; ~40% fewer on mobile) | P0 |
| Galaxy disks (`gal_*` source-over) | Transparent quads, alpha from luminance peak | P0 |
| LOD spheres + `setInspectionMap` swap | LODGroup + `Addressables`/streaming mip swap on focus | P1 |
| Instanced belt (290/510 rocks) | `Graphics.DrawMeshInstanced` / instanced prefab | P1 |

## 3. Camera / interaction / AR

| Web | Unity approach | Pri |
|---|---|---|
| Ceiling portal (`anchorPos (0,58,0)` + quat, `cosmosContent` scale, `overviewScale` stops, focus framing) | World-space "CosmosRoot" empty + Cinemachine/FreeLook rig; port zoom-band tables, then re-tune distances | P0 |
| Drag-look / pinch / wheel / sliders / scale presets / fly-to easing | Input System (Touch + Mouse) + tween (e.g. DOTween or manual exp-damp) | P0 |
| Raycast tap picking + label buttons | Physics raycast vs WorldSpace UI / `TrackedPoseDriver`-independent | P0 |
| Label projection + collision culling | WorldSpace canvas or ScreenSpace overlay w/ ported rules (UI_UX_AUDIT §5); cap ~12–16 | P0 |
| Gyro world-lock + camera passthrough | `Input.gyro` attitude (+ compass) + `WebCamTexture` background or AR Foundation (gyro-only = no plane detection; AR Foundation/ARKit if true anchoring wanted) | P0 (gyro) / P1 (ARF) |
| Anchor-here / reset-to-zenith / guide overlay | Same UX: re-parent CosmosRoot along view ray; show guide when portal behind camera (dot ≤ 0.38) | P1 |
| Orbit play/pause, cloud drift, spins | Timeline/animator flag + per-body speeds | P0 |
| WebAudio drone + beeps | Looping synth clip or procedural `OnAudioFilterRead`; per-action blips | P2 |
| Theme (light/dark + persisted), fullscreen, bottom sheet, drawer, toasts | UGUI + ThemeManager (PlayerPrefs), responsive layouts for phone/desktop | P0 UI / P2 extras |

## 4. Non-goals / deltas

- Standalone single-HTML build has no Unity equivalent — ship platform builds instead.
- Real ephemeris, search, favourites, multiplayer: not in source; treat as new-feature requests, not migration.
- Science values are simplified game-feel — decide early whether Unity port stays "exploration toy" or upgrades to real scale (affects every number above).

## 5. Suggested milestone order

1. **M1 Data+scene**: import textures + data tables; sun + 8 planets + moon orbiting with LOD spheres. 2. **M2 Look**: planet/sun/atmosphere/ring shaders + sky + labels + info cards. 3. **M3 Depth**: stars, galaxies, zoom bands, catalog, fly-to. 4. **M4 Feel**: theme, sheet/drawer/toasts, sound, gyro + camera background, anchor UX. 5. **M5 Ship**: mobile perf pass (counts in FEATURE_INVENTORY §4 F25), credits/legal, builds.
