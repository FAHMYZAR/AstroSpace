# System Architecture (Web) — Astro-Space v1.1.1

## 1. Runtime shape

Single-page, no framework, no router. `startApp()` in `src/app.js` owns everything; the four other modules are pure builders returning handles:

| Module | Export | Owns |
|---|---|---|
| `surfaces.js` | `createSurfaces(renderer)` | Texture cache (`mapFor`), shared uniforms (`solarLightPosition`, `cloudOffset`), geometries, all ShaderMaterials, halo/ring factories, seeded RNG |
| `solar-system.js` | `createSolarSystem(...)` | `solarGroup`, planet pivots/holders, orbit lines, instanced belt, `objectRegistry` + `register()`, `setInspectionMap()` LOD swap |
| `deep-sky.js` | `createDeepSky(...)` | `milkyWayGroup / starsGroup / universeGroup`, sky dome + field, galaxy assemblies, landing `previewScene` |
| `labels.js` | `createLabelTracker(...)` | Label projection + occlusion/collision, `update(camera)` / `invalidate()` |
| `texture-url.js` | `imageUrl(key)` | Dev path resolver (replaced by base64 atlas in standalone build) |

No state manager, no events bus — direct DOM + closure state.

## 2. Scene graph

```
scene
├─ ambientLight (0xe0e4ea, 0.5)
├─ simRoomGroup (wire box 140×90×140, floor GridHelper y=-32, ceiling grid y=+59; hidden in AR)
├─ portalRoot (position = anchorPos, quaternion = anchorQuat)
│  ├─ portalRingGroup (ring 52–54.2 + 72-pt tick loop; visible only when z<40, no selection)
│  ├─ cosmosContent (scaled by zoom each frame)
│  │  ├─ sunPointLight (0xfff3d6, 2.5, dist 260, decay 0.7)
│  │  ├─ solarGroup (sun mesh + 8 pivot→holder→axis→mesh chains + orbit LineLoops + belt InstancedMesh)
│  │  ├─ milkyWayGroup → milkyWayDisk @ y=10 (disk + particles + glow + guide ring r=59)
│  │  ├─ starsGroup (6 tinted photosphere globes + halo sprites)
│  │  └─ universeGroup (7 external galaxy nodes)
│  ├─ skyDome (r=800, BackSide) + skyField points — attached to scene, NOT portal
previewScene (landing hero only): previewEarth + atmosphere, previewMoon, cloned skyDome/skyField
```

Camera: `PerspectiveCamera(62°, aspect, 0.1, 2400)`, positioned at `state.camPos` each frame (origin when browsing, offset when focused).

## 3. Frame loop (`animate()`)

1. Throttle: landing 30 fps; skip when `document.hidden`.
2. Advance: cloud drift, planet pivots (`speed*0.14*dt`) + spins, sun, moon (`0.39*dt`), belt, Milky Way — all gated on `isOrbitPlaying`. `dt` clamped 0.075.
3. Ease `zoomNorm → targetZoomNorm` (`1-exp(-8dt)`), `lookYaw/Pitch` (`1-exp(-10dt)`), gyro slerp (`1-exp(-10dt)`).
4. Set `cosmosContent.scale` from `overviewScale()` (browsing) or `getContentScaleFromZoom()` (focused).
5. `solarLightPosition ← portalRoot.position` (feeds every lit shader); `setInspectionMap()` swaps LOD.
6. Compute `targetCamPos` by focus class (solar orbit-inspect / galaxy below-front / star stop-distance), lerp `camPos`, apply gyro-or-Euler quaternion, portrait view-shift.
7. Derive HUD (elevation, portal status, guide overlay), toggle group visibility by zoom band (§5), `renderer.render`, `labelTracker.update`.

## 4. Shaders (all custom GLSL, `surfaces.js` + `deep-sky.js`)

- **Planet** (`surfaceMaterial`): `pow(max(dot,0),0.62)` diffuse over `surfaceMap`; Earth adds cloud layer (R channel, scrolling `cloudShift`, shadowed), night city lights (G × warm tint on dark side), ocean sun-glint (`pow(reflect,30)` × B mask), fresnel rim.
- **Sun/star** (`luminousSurface`): red-channel granulation → tint ramp + limb darkening `0.60+0.40·μ^0.58`.
- **Atmosphere**: BackSide additive shell ×1.023, rim `pow(1-|dot|,10)` × day mask.
- **Halos**: CPU canvas radial falloff w/ angular streamers (sun) → additive Sprite (sun Ø4.05·R, stars 7.0, galaxies 0.84–1.45·R).
- **Rings**: Saturn samples `ring.png` along radius (×1.45 clamp); Uranus/Neptune thin-ring = 3 analytic Gaussians; planet shadow darkens 76%.
- **Points** (`pointField`): size-attenuated additive round sprites; SKY variant for fixed-pixel background stars.
- **Galaxy disk**: samples `gal_*` light map, alpha = peak brightness, source-over over transparent (keeps AR video visible through dust gaps).

Geometry: shared `overviewSphere` (28×18) vs `sphereGeometry` (64×40); Earth atmosphere child swaps with parent; rings `RingGeometry(inner,outer,128)`.

## 5. Visibility bands (zoom-driven)

| Band | `zoomNorm` | Visible |
|---|---|---|
| Solar | <40 | `solarGroup`, room, portal ring; belt while unfocused |
| Milky Way | 38–69 | `milkyWayGroup` (+`starsGroup` 39–69) |
| Deep field | >66 | `universeGroup` |
| Focused | any | Only the selected object's group (+ sky) |

Orbit/label lines hidden while focused or when labels off; `skyDome` hidden in AR (camera feed is the background).

## 6. Scale & units

World units ≈ game-feel, **not** SI: sun R=4, planets 0.65–2.5, orbits 8–48.5, galaxies at |pos| ≤ ~200, sky r=740–800, camera far 2400. Time likewise compressed (orbits 0.16–1.55 speed factors). Port numbers as authored feel, then re-tune for Unity room scale (see MIGRATION_MATRIX).

## 7. Build & tooling

- Dev: static files + `python -m http.server` (ES modules require HTTP).
- `build_html.py`: strips import/export, concatenates modules, inlines Three.js + CSS, embeds textures as base64 `atlas` (~tens of MB single HTML) → `dist/Astro-Space-v1.1.1.html`.
- `tools/bake_procedural.py`: deterministic texture oven (seeds 27 / 710+i); not part of runtime.
