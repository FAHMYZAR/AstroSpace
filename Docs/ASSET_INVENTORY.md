# Asset Inventory — Astro-Space v1.1.1

All paths relative to source root. `key` = the `imageUrl()` / atlas key Unity must reproduce.

## 1. Texture manifest (30 files, `assets/textures/`)

| Key | File | Approx. role / size class | Used by |
|---|---|---|---|
| `earth` | `earth.webp` | **2048×1024 RGB, 157 KB** base map (Blue Marble composite, no `_small` — always full res) | `surfaceMaterial("earth")` — near + preview |
| `earth_layers` | `earth_layers.webp` | **1024×512 RGB, 132 KB** packed FX: **R = clouds, G = city lights, B = ocean mask** | Earth shader (`layers`, `cloudShift`) |
| `moon`, `moon_small` | `moon.webp`, `moon_small.webp` | Near **1024×512 RGB, 118 KB** / far **256×128, 5 KB** | Moon mesh + preview Moon |
| Planet maps | `mercury`, `venus`, `mars`, `jupiter`, `saturn`, `uranus`, `neptune` + `_small` | Full maps **512–1024×256–512**, small maps **256×128** (WebP, RGB); Uranus is 512×256, others mostly 1024×512 | `surfaceMaterial(id)` starts on `_small`; `setInspectionMap()` lazily upgrades selected planet (except Earth) to full then disposes back |
| `sun`, `sun_small` | `sun.webp`, `sun_small.webp` | **1024×512, 229 KB** / **256×128, 5 KB** procedural granulation + spot groups (baked by `bake_procedural.py`) | Sun uses `luminousSurface`; stars use the red channel as generic photosphere noise |
| `ring` | `ring.png` | **1024×4 RGBA, 3.5 KB** Saturn ring alpha/color strip, **read inner→outer edge = U 0→1** | `ringSystem("saturn")`, brightened ×1.45 |
| `sky` | `sky.webp` | **2048×1024 RGB, 57 KB** equirect star background | `skyDome` (800-radius, BackSide, tint `0x949cab`, rotated) |
| `gal_milkyway` | `gal_milkyway.webp` | **512×512 RGB, 4.3 KB** face-on light map | Milky Way disk (radius 112 units) |
| `gal_andromeda`, `gal_triangulum`, `gal_pinwheel`, `gal_whirlpool`, `gal_sombrero`, `gal_m87`, `gal_lmc` | 7× `gal_*.webp` | Each **256×256 RGB, 0.8–1.7 KB** face-on light map | External galaxy disks (`40 × scale`) |

Texture directory is **~920 KB total on disk** (30 files). Planet `_small` files are all 256×128 WebP, 0.2–5 KB; full planetary maps are 512–1024×256–512 WebP RGB.

Naming rule (`texture-url.js`): `"assets/textures/" + key + (key === "ring" ? ".png" : ".webp")`. Standalone build (`build_html.py`) replaces this with a base64 `atlas[key]` map — Unity should just import the 30 files directly.

## 2. Procedural sources (`tools/bake_procedural.py`)

- **Sun**: 1024×512 spherical Voronoi-ish granulation (98000 fine + 5500 coarse cells) minus 5 spot clusters; resized to 1024×512 + 256×128 `_small`. RNG seed 27.
- **Galaxies**: per-target arm/spin/bulge recipe + Gaussian noise + dust lanes + core glow; Milky Way gets a bar boost, Sombrero a ring band, M87 pure elliptical falloff, Whirlpool a companion glow, LMC an irregular blob. Size 512 (MW) / 256 (rest), quality 81.
- Regeneration requires **NumPy + SciPy + Pillow**; outputs are deterministic given seeds. Unity does **not** need to port this script — import the baked `.webp`s (convert to PNG/ASTC as needed).

## 3. Code / vendor assets

| Asset | Notes for Unity |
|---|---|
| `vendor/three.min.js` (~589 KB) | Only code dependency. No Unity equivalent — delete; port shader math to URP Shader Graph/HLSL |
| 22 Lucide glyphs (inline SVG in `index.html`) | ISC-licensed. Redraw as Unity vector/UGUI sprites or use an icon font; keep names (`orbit, globe, camera, moon, sun, zoom-in/out, play, pause, tag, pin, crosshair, compass, maximize/minimize, rotate-ccw, x, chevron-down/up, arrow-up, arrow-up-to-line, more-vertical, volume-2/x`) |
| `licenses/three.txt` (MIT), `licenses/lucide.txt` (ISC) | Keep notices; add Solar System Scope **CC BY 4.0** attribution (currently in landing footer + credits `<details>`) |

## 4. Audio (no files — synthesized)

WebAudio graph in `app.js` §3: ambient = sine 55 Hz + triangle 82.4 Hz → lowpass 180 Hz → gain 0/0.05; beeps = sine sweep `f → 1.25f` over 0.05–0.12 s at per-action pitch (520–940 Hz). Unity: recreate with AudioSource/oscillator or short clips; no audio files to extract.

## 5. Extraction checklist (priority order)

1. **Must extract**: all 30 textures (watch `earth_layers` channel packing + `ring.png` radial orientation); the 3 data arrays + `moonData` (FEATURE_INVENTORY §5); galaxy `profiles` + seeds if re-baking.
2. **Recreate, don't copy**: halo sprite canvases (`makeHalo` 256/64 px — trivially reproducible), galaxy particle distributions (seeded RNG in `deep-sky.js`), icon SVGs.
3. **Convert**: WebP → Unity-readable (PNG/ASTC); equirect `sky.webp` → skybox/cubemap; `gal_*` → transparent disk sprites + particle tint reference.
4. **Keep legal**: CC BY 4.0 credit to Solar System Scope with link; MIT/ISC notices; NASA Blue Marble + Oxford Uranus/Neptune colour notes from README.
