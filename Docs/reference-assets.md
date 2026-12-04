# Single-file HTML source / native asset audit

**Authority:** `D:/ProjectUnity/Refrence/Astro-Space-v1.1.1.html` only. The HTML is parsed as data; the audit does not execute its JavaScript. Do not use the old editable source tree as an input. This task made no Unity Editor calls.

## Reproduce

Requires Python 3 and Pillow with WebP support (`py -3 -m pip install Pillow`). From the AstroSpace project root:

```powershell
py -3 Tools/import_source.py
```

This is read-only and exits nonzero on catalog, manifest, map-key, or decoded-image pixel drift. To regenerate Unity JSON/PNG resources from the HTML (leaves `.meta` files and their import settings untouched):

```powershell
py -3 Tools/import_source.py --write-native
```

For archival export of original encoded atlas payloads and the unflattened JavaScript catalog literals, outside both `Assets/` and the HTML folder:

```powershell
py -3 Tools/import_source.py --extract C:/AstroSpace-reference-extract
```

For an alternate explicitly supplied HTML file, append its path after the command. The HTML digest is printed so audit output identifies its exact input. Do not commit temporary raw extracts by accident.

## Audit result (2026-12-04)

Reference SHA-256: `aa9d8e721991cb2bdb055e5e549ad42cf281e2f0c67a312be4f6891a8b164786`.

- Catalog: 24/24 records and all fields/Indonesian strings match after normalizing source metric objects to the `string[]` Unity consumes.
- Atlas/manifest: 30/30 keys, hashes, dimensions and channel modes match.
- Native PNGs: 30/30 decoded pixel arrays exactly match the source atlas. This is a pixel-level comparison after lossless WebP decode and PNG import, not a claim that their encoded files have identical bytes.
- Procedural parity review (read-only; no `CosmosWorld` or shader edits): HTML particle fields use LCG `randomStream`; native code uses `System.Random`, so same seeds/counts do **not** reproduce point placement. Galaxy particle formulas/profiles, IDs, radius, counts (Milky Way 5,600; others 1,050), and seed values align. Native galaxy particle RGB generation differs from the HTML warm/cool/pale palettes and two random draws (native blend palette and brightness differ), so appearance is not parity. Sky field count/seed/distribution align (1,700/`88241`) but native omits per-star size variation and sets alpha `.92`; HTML sizes vary `0.9 + 2.8*r^5`. Native star halos are a simple generic glow rather than the HTML's 64px streamed canvas halo; sun halo is likewise a native approximation. Solar asteroid belt seed `53` and broad placement approach align but mesh generation, instance count (native 360 vs browser 510), shape/color sampling differ. The source HTML's baked sun/galaxy texture generation recipes cannot be independently reconstructed from the HTML: only the atlas outputs are available. No changes were made to procedural world or shaders due to task boundary.
- `earth_layers` is linear (`sRGBTexture: 0`) for packed channel sampling. Native texture compression is enabled globally; review this separately if exact packed-channel or thin ring gradients become visibly degraded. The audit verifies source pixels, not GPU texture-compression results.

## Drift corrected

Removed the unsupported `axialTilt: 5.16` value from the Moon catalog record. The HTML puts `moonPivot.rotation.z = 0.09` on the **orbit pivot**; that is not an axial body tilt (and is retained as `tilt: [0,0,0.09]`). Its displayed spin behavior is driven by the orbit pivot (`0.39`), not an independent body spin (`0.045`). The extractor now derives the Moon orbit radius, orbit rate, orbit tilt and solar spin from the HTML runtime statements rather than inventing metadata. `spin: 0` explicitly means no separately catalogued spin.

## Scope / limits

The audit covers catalog and textures. HTML UI SVGs are owned by the UI agent. Do not change `CosmosWorld` or shaders in this task. Procedural native runtime parity is audited descriptively only; no Unity project is opened or run. Editor builds, rendered image similarity, and device behavior require separate evidence.
