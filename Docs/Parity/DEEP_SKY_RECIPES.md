# Deep-sky procedural recipe parity

Reference: `D:/ProjectUnity/Refrence/Astro-Space-v1.1.1.html`, especially `randomStream` (around line 1320), `profiles` / `galaxyParticles` (1748-1812), and the sky field recipe (1897-1918). This change is limited to native procedural galaxy generation in `CosmosWorld.DeepSky.cs`.

## Implemented

- Galaxy particle streams now use the source's unsigned 32-bit LCG: `state = state * 1664525 + 1013904223`, returning `state / 2^32`, instead of `System.Random`. Source seeds remain 645 for Milky Way and 876 plus external galaxy catalog index for others.
- Existing galaxy profile-based spiral, core/bulge, LMC, M87, and Sombrero shape branches use that source-compatible stream and preserve their draw order.
- Galaxy particle tint/brightness now follows the source's core-warm, 59%-cool, otherwise-pale distribution and brightness range.
- The source galaxy populations remain 5,600 Milky Way and 1,050 per external galaxy.

## Known limitations

- Native galaxy particles are expanded to camera-facing quads by shared `ParticleMesh`, with one `_PointSize` for a whole field. The source assigns per-particle diameter (radius-scaled `0.005 + 0.014 * rand^4`) and perspective scaling through a custom point shader. This file-only change cannot reproduce that rendering behavior without changes to shared mesh/shader infrastructure, which is outside its ownership scope.
- Source compact-device population reductions (3,200/600) are not applied; native populations remain full size.
- The distant sky field is built in `CosmosWorld.Stars.cs`, outside this pass. Its seeded position/color recipe already resembles the source, but source per-star diameter variation is not represented by the native shared particle renderer.
- This is source-recipe parity, not pixel parity: source disk shader, sky rotation/material tint, point blending, and rendering pipelines differ.

No Unity Editor, bake, APK, or runtime validation was performed. Compilation/runtime appearance remain unverified; let the active Editor import the file and check its console before relying on it.
