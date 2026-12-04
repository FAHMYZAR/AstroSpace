# Astro-Space v1.1.1 — Source Audit (Read-Only)

> Source: `D:\www\Astro-Space-v1.1.1-Project_8_pd40\Astro-Space` — audited read-only, no changes made.
> Target docs live under `D:\ProjectUnity\AstroSpace\Docs\`. This file is the entry point; detail lives in the sibling docs.

## 1. What this project is

Indonesian-language ("Jelajahi alam semesta") browser 3D/AR space explorer built on **global-script Three.js** (vendored `three.min.js`, ~590 KB) + 5 small ES modules. No npm, no build step for dev — served via `python -m http.server`. Optional `python build_html.py` inlines Three.js + CSS + base64 textures into one portable `dist/Astro-Space-v1.1.1.html` for offline/file-manager use.

Core concept: the astronaut sits at room origin `(0,0,0)`; the entire cosmos hangs on a **world-locked ceiling portal at `(0, 58, 0)`**. Phone gyro rotates the first-person camera — the galaxy never moves with the screen. Sim mode replaces gyro with drag-look + a wireframe room.

## 2. File map (44 files)

| Path | Lines / size | Role |
|---|---|---|
| `index.html` | ~348 lines | Landing (header, hero preview, mode buttons, credits) + explorer (video feed, labels layer, top bar, floating controls, ceiling guide, catalog drawer, info card, bottom sheet, toast) + inline Lucide SVG symbols |
| `src/app.js` | ~1830 lines | Everything behavioural: data tables, state, audio, scene/camera, gyro, zoom/fly-to, catalog, picking, UI wiring, main loop |
| `src/solar-system.js` | 246 lines | Sun + 8 planets + Moon, orbit lines, instanced asteroid belt, LOD + inspection-texture swap |
| `src/surfaces.js` | 244 lines | Texture cache + all custom ShaderMaterials (planet day/night, sun, atmosphere, halo, rings) |
| `src/deep-sky.js` | 280 lines | Star points, 8 galaxy assemblies, sky dome/field, landing preview scene |
| `src/labels.js` | 160 lines | Per-frame HTML label projection with overlap + chrome-occlusion culling |
| `src/texture-url.js` | 4 lines | `assets/textures/<key>[.webp\|.png]` resolver (dev mode) |
| `src/styles.css` | 830 lines | Light/dark design tokens + all layout (landing, header, drawer, card, sheet, toast) |
| `vendor/three.min.js` | ~589 KB | Only JS dependency (global `THREE`) |
| `licenses/` | 2× `.txt` | three.js MIT + Lucide ISC notices (also inlined in HTML head) |
| `assets/textures/` | 30 files | Planets + `_small` LODs, `earth_layers`, `ring.png`, 8× `gal_*`, `sky.webp` (see ASSET_INVENTORY) |
| `tools/bake_procedural.py` | ~61 lines | Regenerates `sun*.webp` + `gal_*.webp` (needs NumPy/SciPy/Pillow) |
| `build_html.py` | 48 lines | Bundles modules + base64 atlas into single HTML |
| `README.md` | 53 lines | Run/edit/credit notes (ID language) |

## 3. Runtime architecture (one page)

```
Landing (body.landing-active)
 └─ #webgl-container = hero preview (previewScene: Earth+Moon+sky clone, 30 fps cap)
      [Visualisasi 3D] → enterSimMode() → fullscreen explorer
      [Mode AR]        → enterArMode() → getUserMedia + gyro perm → fullscreen explorer
Explorer
 ├─ scene: simRoomGroup + portalRoot(anchorPos/quat) → cosmosContent → solarGroup / milkyWayGroup / starsGroup / universeGroup
 ├─ camera: first-person at camPos, quaternion from gyro (AR) or yaw/pitch Euler (sim)
 ├─ labels-layer: HTML buttons projected each frame (labels.js)
 └─ UI: top bar / floating controls / catalog drawer / info card / bottom sheet / toast
```

Key state (`app.js` §2): `mode, gyroActive, elevationDeg, scaleMode, selectedId, isOrbitPlaying, showLabels, soundEnabled, catalogOpen/Tab, lookYaw/Pitch (+targets), zoomNorm (+target 0–100), camPos (+target), anchorPos/Quat`.

## 4. Data model worth extracting

- `SOLAR_OBJECTS` (9: Sun + 8 planets) — `id, name, category, color/hex, radius, orbitRadius, orbitSpeed, desc, metrics[4], approachDist` + flags `hasMoon/hasRings/hasThinRing`. Moon is separate `moonData`.
- `STAR_OBJECTS` (6) — same core + `pos[3], size`.
- `GALAXY_OBJECTS` (8) — same core + `pos[3], tilt[3], type (milkyway/spiral/irregular/whirlpool/sombrero/elliptical), scale`.
- Visual tuning scattered in code: `lean` (axial tilt), `flattening`, `spinRates`, orbit radii/speeds (game-feel, **not** real AU), galaxy `profiles` (arms/spin/bulge), seed constants.
- All display strings are hardcoded Indonesian — extraction = copy the three arrays + Moon verbatim.

## 5. Things Unity must reimplement (not copy)

Custom GLSL in `surfaces.js` (planet day/night + Earth cloud/city/ocean/fresnel, sun limb-darkened photosphere, additive atmosphere shell, canvas-generated corona/star halos, Saturn textured ring + Uranus procedural ring with planet-shadow), `deep-sky.js` point-shader star/galaxy particles, and the ceiling-portal camera math (anchor, fly-to offsets, `overviewScale` stops, view-shift for portrait). Three.js r1xx global API — pin version if reusing, or port shaders to URP/HLSL.

## 6. Constraints & risks

- No tests, no CI, no package manifest; Three.js version unlabelled (check `vendor/three.min.js` header before porting API calls).
- AR is **not** SLAM — gyro-only world lock + optional camera passthrough; HTTPS + `DeviceOrientationEvent.requestPermission` (iOS) required.
- Procedural textures are baked artifacts; the generator needs a Python science stack and won't run in Unity — treat outputs as static imports.
- Licenses: Solar System Scope textures **CC BY 4.0 (attribution required, preserved in UI credits)**; Three.js MIT; Lucide ISC. Keep the credits screen in the Unity port.
- Simplified science (distances, sizes, speeds, static clouds/city lights) — fine for exploration, not for education-grade accuracy claims.

## 7. Key extraction checklist (for migration)

1. Copy `SOLAR_OBJECTS`, `moonData`, `STAR_OBJECTS`, `GALAXY_OBJECTS` → Unity data (ScriptableObjects/JSON), preserving Indonesian text.
2. Export `assets/textures/` (30 files) as-is; note `earth_layers` channel packing (R clouds / G city / B ocean) and Saturn ring radial mapping (inner→outer edge = U 0→1).
3. Record numeric tuning: orbit radii, speeds, lean/flattening/spin tables, galaxy pos/tilt/scale/profiles, `CEILING_Y=58`, zoom-stop tables, approach distances.
4. Port shaders (see SYSTEM_ARCHITECTURE_WEB §4) and label-collision rules (see UI_UX_AUDIT §5).
5. Reproduce licensing/credit strings.

## 8. Single-file source verification

For the delivered standalone HTML (the sole source of truth for atlas and catalog), see [`reference-assets.md`](reference-assets.md). `Tools/import_source.py` parses the HTML without executing JavaScript and verifies all 24 catalog records, all 30 atlas keys/manifest hashes, and native decoded PNG pixels. It also supports explicit lossless atlas/literal archival export. The recorded 2026-12-04 run found one Moon metadata drift, corrected in `Catalog.json`; procedural runtime parity findings and verification limitations are recorded in that report.

Related docs: FEATURE_INVENTORY · ASSET_INVENTORY · SYSTEM_ARCHITECTURE_WEB · UI_UX_AUDIT · MIGRATION_MATRIX.
