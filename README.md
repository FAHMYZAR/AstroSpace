# Astro Space

Native Unity migration of Astro-Space v1.1.1: an Indonesian-language 3D space explorer built with C#, URP, and UI Toolkit.

## Requirements

- Unity **6000.6.11f1** (project version is locked)
- Open this folder as a Unity project

## Project layout

- `Assets/AstroSpace/` — runtime code, UI, shaders, scenes, and source assets
- `Packages/` — Unity package manifest and lockfile
- `ProjectSettings/` — Unity project configuration
- `Docs/` — migration notes, audits, and runtime/parity evidence

## Status

The native landing screen, explorer, catalog, and 24 selectable catalog entries have Editor Play Mode evidence. Full visual parity is not claimed. Android build and physical-device AR/camera/orientation behavior remain unverified; AR is orientation-based passthrough, not SLAM.

See [`Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md`](Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md) for the latest checks and limitations.
