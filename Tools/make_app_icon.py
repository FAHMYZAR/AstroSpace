"""Generate the Astro Space Android adaptive launcher icon layers.

The glyph is the same Lucide-style orbit mark used by the in-app brand bar
(Assets/AstroSpace/UI/Icons/orbit.svg): two broken orbit arcs, two satellites
and a central body on a 24-unit grid, stroke width 2, round caps.

Outputs (Assets/AstroSpace/UI/AppIcon):
  background-<size>.png  full-bleed brand blue gradient
  foreground-<size>.png  white orbit mark on transparent, kept inside the
                         Android adaptive icon 66/108 safe zone
Sizes match Unity's Android adaptive icon slots: 432, 324, 216, 162, 108, 81.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw

SIZES = (432, 324, 216, 162, 108, 81)
OUT = Path(__file__).resolve().parent.parent / "Assets/AstroSpace/UI/AppIcon"
MASTER = 1728  # 4x the largest requested layer, supersampled before downscale
VIEWBOX_DP = 62.0  # mark box inside the 108 dp adaptive canvas (66 dp safe zone)


def gradient_image(size):
    # Top-left sky blue -> brand blue -> deep blue bottom-right.
    c0 = np.array((14, 165, 233), dtype=np.float32)    # #0EA5E9
    c1 = np.array((2, 132, 199), dtype=np.float32)     # #0284C7 (in-app brand tint)
    c2 = np.array((3, 105, 161), dtype=np.float32)     # #0369A1
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    t = (x + y) / (2.0 * (size - 1))
    lo = np.clip(t * 2.0, 0.0, 1.0)[..., None]
    hi = np.clip((t - 0.5) * 2.0, 0.0, 1.0)[..., None]
    rgb = np.where(t[..., None] < 0.5, c0 + (c1 - c0) * lo, c1 + (c2 - c1) * hi)
    return Image.fromarray(np.uint8(np.clip(rgb + 0.5, 0, 255)), "RGB")


def glyph_mask(canvas):
    """Distance-field render of orbit.svg at canvas x canvas (boolean, supersampled later)."""
    s = canvas
    unit = s / 108.0 * (VIEWBOX_DP / 24.0)
    coords = (np.arange(s, dtype=np.float32) + 0.5 - s / 2.0) / unit + 12.0
    gx, gy = np.meshgrid(coords, coords)
    dx, dy = gx - 12.0, gy - 12.0
    r = np.hypot(dx, dy)
    mask = np.abs(r - 3.0) <= 1.0  # central body outline (r=3, stroke 2)
    for cx, cy, rad in ((19.0, 5.0, 2.0), (5.0, 19.0, 2.0)):  # satellites
        mask |= np.abs(np.hypot(gx - cx, gy - cy) - rad) <= 1.0
    ang = np.degrees(np.arctan2(dy, dx))
    # orbit.svg: M10.4 21.9 a10 10 0 0 0 9.941-15.416  (angles 99.18 -> -33.47)
    arc1 = (ang <= 99.1836) & (ang >= -33.4730)
    # orbit.svg: M13.5 2.1 a10 10 0 0 0 -9.841 15.416  (angles -81.38 -> -213.48 / 146.52)
    arc2 = (ang <= -81.3781) | (ang >= 146.5212)
    mask |= (np.abs(r - 10.0) <= 1.0) & (arc1 | arc2)
    # Round caps at the four arc endpoints.
    for px, py in ((10.4, 21.9), (20.341, 6.484), (13.5, 2.1), (3.659, 17.516)):
        mask |= np.hypot(gx - px, gy - py) <= 1.0
    return mask


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    mask = glyph_mask(MASTER)
    master_img = Image.fromarray(np.where(mask, 255, 0).astype(np.uint8), "L")
    for size in SIZES:
        bg = gradient_image(size)
        bg.save(OUT / f"background-{size}.png", optimize=True)
        alpha = master_img.resize((size, size), Image.LANCZOS)
        fg = Image.new("RGBA", (size, size), (255, 255, 255, 0))
        fg.putalpha(alpha)
        fg.save(OUT / f"foreground-{size}.png", optimize=True)
    # Circle-masked composite for docs (not a Unity asset).
    docs = Path(__file__).resolve().parent.parent / "Docs" / "Android"
    docs.mkdir(parents=True, exist_ok=True)
    bg = Image.open(OUT / "background-432.png").convert("RGBA")
    fg = Image.open(OUT / "foreground-432.png").convert("RGBA")
    composite = Image.alpha_composite(bg, fg)
    mask_circle = Image.new("L", (432, 432), 0)
    ImageDraw.Draw(mask_circle).ellipse((24, 24, 408, 408), fill=255)
    out = Image.new("RGBA", (432, 432), (0, 0, 0, 0))
    out.paste(composite, (0, 0), mask_circle)
    out.save(docs / "android-release-launcher-icon-preview.png", optimize=True)
    print("generated", len(SIZES) * 2, "layers in", OUT)


if __name__ == "__main__":
    main()
