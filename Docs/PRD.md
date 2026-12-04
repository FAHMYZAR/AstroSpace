# Astro Space — Product Requirements

## Product
Native Unity Android/Desktop recreation of Astro Space v1.1.1. Bahasa antarmuka utama: Indonesia. Unity project directory `D:\ProjectUnity\AstroSpace`; displayed app name remains **Astro Space**.

## Users and core journey
1. Launch a calm landing screen and choose 3D exploration or camera/AR mode.
2. Explore the Sun, planets, Moon, named stars, Milky Way, and nearby galaxies.
3. Navigate with touch/mouse drag, pinch/zoom, scale presets, catalog, labels, object picking, and object information.
4. Inspect the actual limitations of orientation-based camera overlay versus spatially tracked AR.

## Functional scope from audited source
- Landing preview and 3D/AR entry.
- 10 solar-system catalog entries (Sun, 8 planets, Moon), 6 named stars, 8 named galaxies (24 selectable bodies).
- Textured bodies, axial tilts, rotations/revolutions, Moon, asteroid belt, Saturn/Uranus rings, Milky Way and galaxy distributions, star sky.
- Scale bands (Solar System, Milky Way, Other Galaxies), smooth zoom and focus/approach/reset.
- Labels, object selection, four metrics, catalog tabs, info cards.
- Orbit pause, label toggle, zoom and pitch controls, sound, theme, fullscreen where platform supports it.
- Ceiling portal anchor/pin-here/zenith reset and guide retained in 3D simulation; original web AR is camera passthrough + orientation sensor, not SLAM.
- Preserve attribution and simplified-science disclosure.

## Non-goals (not in original)
Search, bookmarks, multiplayer, real-time ephemeris, analytics, backend, education-grade scale accuracy.

## Quality requirements
Responsive portrait/landscape/tablet/desktop; accessible touch targets; light/dark themes; mobile-safe URP rendering; no WebView. Spatial AR only claimed when ARCore tracking verified on device. No FPS or performance claims absent measurements.
