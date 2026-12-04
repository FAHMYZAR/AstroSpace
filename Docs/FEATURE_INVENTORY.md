# Feature Inventory — Astro-Space v1.1.1

Source of truth: `src/app.js` (§1–§13), `index.html`, `src/*.js`. All features client-side, Indonesian UI.

## 1. Entry & modes

| # | Feature | Where | Behaviour |
|---|---|---|---|
| F1 | Landing page | `index.html` #landing, `app.js` §7b | Header (brand + theme toggle), live 3D hero (`previewScene`, Earth+Moon, 30 fps cap, reduced-motion aware), H1 + lede, two mode buttons, `#landing-msg` status line, footer credits |
| F2 | Visualisasi 3D (Sim) mode | `enterSimMode()` | Moves canvas fullscreen, wireframe room visible, drag-look + pinch/wheel zoom, no camera permission |
| F3 | Mode AR (camera passthrough) | `toggleArCamera()`, §8 | `getUserMedia({facingMode: environment})` → `<video>` backdrop; canvas transparent (`body.ar-mode`); iOS gyro permission requested synchronously in tap handler; graceful fallback toast if denied |
| F4 | Gyro world-lock | §6 | `deviceorientation` → Euler YXZ + back-camera fix + screen-orientation compensation → smoothed (`slerp`) camera quaternion; galaxy stays fixed while phone rotates |

## 2. Exploration & navigation

| # | Feature | Detail |
|---|---|---|
| F5 | Ceiling portal anchor | Cosmos lives under `portalRoot` at `(0, CEILING_Y=58, 0)`; `anchorPortalToCurrentAim()` re-pins portal along current view ray; `resetAnchorToOverheadCeiling()` returns to zenith; "Atas 90°" / "Tempel di sini" buttons + ceiling-guide overlay when looking away |
| F6 | Zoom / cosmic scale | `zoomNorm/targetZoomNorm` 0–100 via slider, wheel (±5), pinch, +/− buttons (±12). `updateScaleReadout()`: 0–38 Tata Surya, 38–68 Bima Sakti, 68–100 Antar Galaksi. `overviewScale()` maps zoom to content scale from camera FOV; separate `getContentScaleFromZoom()` when focused |
| F7 | Scale jump buttons | Bottom-sheet segmented `Tata Surya / Bima Sakti / Galaksi Lain` → `jumpToScale()` presets zoom 26 / 54 / 84 |
| F8 | Fly-to / approach | `selectAndFlyTo(id, extraClose?)`: per-layer zoom preset (solar 16/6, star 42/25, galaxy 68/48), camera eases (`1-exp(-8dt)`) to computed offset, info card opens. Solar targets get cinematic inspection yaw/pitch (Earth/Jupiter/Saturn specials); galaxies framed from below-front; stars use `approachDist` stop |
| F9 | Reset view | Floating + info-card "Kembali": clears selection, zoom back to layer default (26/54/84), pitch 84°, yaw 0 |
| F10 | Object picking | Raycast on tap (drag threshold 3 px) against `clickableMeshes` (planet meshes, moon, star globes, invisible galaxy hit-spheres); labels are also buttons |
| F11 | Orbit playing | `isOrbitPlaying` toggles planet pivots/spins, moon, belt, Milky Way rotation + Earth cloud drift (`cloudOffset += dt*0.00075`); play/pause button with `aria-pressed` |
| F12 | Pitch slider | −20°…90° vertical look (sim only); HUD `+72°` chip + slider readout update live from camera forward vector |

## 3. Catalog & info

| # | Feature | Detail |
|---|---|---|
| F13 | Cosmic catalog drawer | Right-side panel; 3 tabs (`solar` 10 incl. Moon / `stars` 6 / `galaxies` 8); each row: color dot, name, category, "Dekati" CTA → fly-to + close. Slide/fade transition |
| F14 | Object inspector card | Dot, name, category, Indonesian description, 4-metric 2×2 grid, actions [Dekati → extra-close] [Kembali → reset]. Collapsible to one line (auto-collapsed <640 px); header tap also toggles |
| F15 | Floating labels | One `<button>` per object projected each frame; hidden while an object is selected; click flies to object |
| F16 | Status HUD | Top bar: `portalStatusText` (Visualisasi 3D / Tertempel di langit-langit / Mode AR · Tertempel / Portal ada di atas + warn dot), scale chip, pitch chip |

## 4. Presentation & system

| # | Feature | Detail |
|---|---|---|
| F17 | Light/dark theme | `data-theme` + `localStorage("astro-theme")`; two toggles (landing + overflow menu); sun/moon icon swap |
| F18 | Bottom sheet controls | Grabber, scale segmented, play + labels + collapse quick buttons, zoom + pitch sliders; collapsed by default <640 px; info card lifts when expanded |
| F19 | Overflow menu | Sound, anchor-here, lock-portal, theme; outside-click + Escape to close |
| F20 | Fullscreen | `documentElement.requestFullscreen()` toggle; floating button swaps maximize/minimize icon; toast on failure |
| F21 | Sound | WebAudio: dual-oscillator ambient drone (55 Hz sine + 82.4 Hz triangle → lowpass 180 Hz, gain 0→0.05) + sine-sweep HUD beeps per action; toggle in overflow menu, icon swaps volume-x/2 |
| F22 | Toasts | Single `#toast-box`, 3.2 s fade, used for ~10 events (mode changes, anchor, permission, fullscreen, sound) |
| F23 | Ceiling guide overlay | Appears when portal is behind camera (`forward·toPortal ≤ 0.38`): "Galaksi tertempel di langit-langit" + [point up → pitch 78°] [anchor here] |
| F24 | Responsive + a11y | 640 px breakpoint (labels hidden on small phones resolved via collapse, drawer/sheet repositioning); `prefers-reduced-motion` kills transitions and landing spin; aria labels/pressed/expanded, focus-visible ring, safe-area insets, Escape hierarchy (menu → catalog → selection) |
| F25 | Performance tactics | Pixel-ratio clamp (1.5 compact / 1.8 else), landing 30 fps cap + `document.hidden` skip, LOD spheres (28×18 overview / 64×40 inspection), single inspection texture resident, instanced belt, merged point clouds, `dt` clamp 0.075 s |

## 5. Content counts

- 10 solar entries (Sun, Mercury–Neptune, Moon) · 6 stars (Proxima, Sirius, Vega, Polaris, Betelgeuse, Rigel) · 8 galaxies (Milky Way, LMC, Andromeda, Triangulum, Pinwheel, Whirlpool, Sombrero, M87) = **24 selectable objects**, each with 4 metrics.
- 22 Lucide glyphs vendored as inline `<symbol>`s (orbit, globe, camera, moon, sun, zoom ±, play/pause, tag, pin, compass, …).

## 6. Explicitly out of scope (not in source)

No search, no favourites/bookmarks, no realistic ephemeris or date control, no multi-language (ID only), no persistence beyond theme, no analytics, no SLAM/plane detection, no multiplayer, no backend.
