# Implementation plan

1. **M0 Bootstrap** — valid Unity 6000.6.11f1 project, packages, Android modules, source audit, credits and checkpoints. (In progress)
2. **M1 World & data** — all 24 source records, original textures, solar objects/orbits/moon/rings, star/galaxy populations.
3. **M2 Native interaction/UI** — landing, responsive explorer, catalog/inspector, labels, zoom/pitch/scales, selection/focus, pause/reset, theme, audio, status and credits.
4. **M3 Camera/AR** — touch/mouse interaction, camera lifecycle and background behavior, orientation overlay parity and documented optional spatial AR path.
5. **M4 Editor validation** — stable scene, compilation, play-mode run, console check, visual screenshot, tests and migration matrix status.
6. **M5 Android** — ARM64 debug APK, inspect exit status/log/size, device smoke test if hardware available.

Progress is tracked in `PROGRESS.md`, with known limitations and evidence in `TEST_REPORT.md` and `BUILD_REPORT.md`. Features remain PARTIAL/BLOCKED until genuinely exercised; no arbitrary performance claims.
