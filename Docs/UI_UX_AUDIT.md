# UI/UX Audit — Astro-Space v1.1.1

Language: Indonesian. Theme: minimal scientific — one sky accent (`--accent #0284c7` light / `#38bdf8` dark), flat panels, no neon/glass. Font: Inter/system. All touch targets ≥40 px.

## 1. Screen map

```
LANDING (body.landing-active, scrollable, max-width 720)
 header: brand(orbit icon + "Astro Space") | theme toggle
 hero #webgl-container (280–560 px, rounded 14, caption "Bumi dan Bulan")
 h1 "Jelajahi alam semesta." + lede + [Visualisasi 3D primary][Mode AR secondary] + #landing-msg
 footer: version + <details> visual credits (CC BY 4.0 links)
EXPLORER (fixed chrome over fullscreen canvas)
 #app-header: brand | status (dot + mode + scale chip + pitch chip) | [Kamera AR][Katalog][⋮]
 #floating-controls (right-center): zoom-in / zoom-out / fullscreen / reset-view
 #ceiling-guide-overlay (top-center, conditional): icon + text + [point-up][anchor-here]
 #catalog-drawer (right): head + 3 tabs + scroll list
 #info-card (left-bottom): dot+name+category | collapse+close | desc | 2×2 metrics | [Dekati][Kembali]
 #control-dock > #bottom-sheet: grabber | scale segmented + play + labels + sheet-toggle | zoom slider + pitch slider
 #labels-layer (HTML buttons over canvas) · #toast-box (top-center) · <video> (AR only)
```

Landing hides all explorer chrome via `body.landing-active` CSS.

## 2. Flows

- **First run**: landing → hero animates (Earth rotates 0.024 rad/s) → choose mode → canvas relocates to body fullscreen → toast hints ("Seret untuk melihat…", AR: "Dongakkan HP…").
- **Browse**: drag look / wheel-pinch zoom / sliders / scale presets; labels tap-to-fly; orbit lines + guide ring orient.
- **Focus**: catalog row / label / canvas tap → `selectAndFlyTo` → card opens (collapsed if <640 px), labels+orbits hide, camera eases in; [Dekati] goes extra-close; [Kembali]/×/Escape resets.
- **AR**: toggle camera → feed fades in, room hides → gyro steers, portal pinned overhead → look away triggers guide overlay → [⤒ Atas 90°] resets anchor, [📌] re-pins to current wall/ceiling.
- **System**: ⋮ menu (sound/anchor/lock/theme), theme persists, fullscreen toggle, Escape closes menu → catalog → selection in that order.

## 3. Component notes (Unity-relevant)

- **Catalog drawer**: fixed right, 320 px, slides 200 ms; tabs re-render list from data arrays (Moon injected after first 4 solar items). Rows: 10 px dot + 2-line text + accent "Dekati".
- **Info card**: 340 px, lifts when sheet expands; metrics grid `label 11px / value 13px semibold`; collapse hides desc+metrics+actions.
- **Bottom sheet**: 640 px max, 2 sliders (zoom 0–100, pitch −20–90°); collapsed default on phones; `sheet-expanded` body class shifts info card.
- **Labels**: pill buttons (dot + name, 12 px), `visibility` (not display) toggling to keep measured boxes; hover/selected accent states.
- **HUD copy** (keep tone in port): statuses "Visualisasi 3D / Tertempel di langit-langit / Mode AR · Tertempel / Portal ada di atas", guide "Galaksi tertempel di langit-langit — Dongakkan kamera ke atas…", scale names "Tata Surya / Bima Sakti / Alam semesta(Antar Galaksi)".

## 4. Responsive / motion / a11y

- Breakpoints: 480 (status hidden), 640 (labels collapse, drawer/sheet stack, sheet head wraps), 1024 (hero taller).
- `prefers-reduced-motion`: transitions ~0, hero spin off. Safe-area insets throughout. Focus-visible outline, aria-pressed/expanded/labels on all toggles, `role=status` toasts.
- Weak spots to fix in Unity: status bar truncates on narrow screens (currently hidden <480 px — consider compact chip); no label for colour-blind users (dots only — add shapes); guide overlay can cover small screens; no haptic or audio-caption alternative.

## 5. Label layout rules (port these)

`labels.js`: project world pos → clip; reject if behind camera, outside 8 px margin, layer hidden, Moon at zoom ≥9, or colliding (8 px gap) with header/sheet/controls/open menu+drawer; sort by (layer priority solar<star<galaxy, then screen-center distance with stickiness bonus); greedy accept with 6 px inter-label gap; round to 0.001 px to avoid jitter; `ResizeObserver` invalidates on chrome changes. Cap visible labels (~12–16) in Unity for mobile perf.

## 6. Visual tokens for Unity theming

`--bg #fff/#101211 · --surface #f5f5f4/#191c1a · --panel #fff/#191c1a · --border #e2e2df/#343934 · --text #191c19/#f4f5f3 · --text-2 #666/#a5ada7 · --accent #0284c7/#38bdf8 · radius 8/10/12/14 · shadow 2-layer · ease 180–200 ms.` Scene bg always `#0b0e13`.
