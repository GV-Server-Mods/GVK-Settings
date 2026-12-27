"""The radar's compass needle tip: a slim white triangle, tip up, on a baked black outline, tinted red (north) or
white (south) by the HUD. Drawn in the 64 x 100 shape of GvkRadarScale.NEEDLE_WIDTH x NEEDLE_LENGTH and saved
stretched to 64 x 128 RGBA, a power of two like the other HUD textures; the sprite's own shape undoes the stretch.

Usage: python tools/radar_needle.py [--preview preview.png]
Writes Content/Textures/HUD/radar_needle.dds (material radar_needle in Content/Data/Material.sbc).
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HUD = Path(__file__).resolve().parent.parent / 'Content' / 'Textures' / 'HUD'
SIZE = (64, 100)
SAVED = (64, 128)
SCALE = 4      # Drawn at 4x SIZE
OUTLINE = 8    # Outline width at SIZE: 1 px when drawn 8 px wide


def triangle_mask(width: int, height: int, inset: int) -> np.ndarray:
    m = Image.new('L', (width, height), 0)
    ImageDraw.Draw(m).polygon([(inset, height - inset), (width / 2, inset), (width - inset, height - inset)], fill=255)
    return np.asarray(m, np.float32) / 255


def needle() -> Image.Image:
    w, h = SIZE[0] * SCALE, SIZE[1] * SCALE
    body = triangle_mask(w, h, OUTLINE * SCALE)
    grown = Image.fromarray((body * 255).astype(np.uint8), 'L').filter(ImageFilter.MaxFilter(OUTLINE * SCALE * 2 + 1))
    alpha = np.asarray(grown, np.float32) / 255
    rgba = np.dstack([body, body, body, alpha])
    return Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), 'RGBA').resize(SIZE, Image.LANCZOS)


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument('--preview', type=Path, help='Also write a preview of both tints on the radar card colour')
    args = ap.parse_args()
    im = needle()
    im.resize(SAVED, Image.LANCZOS).save(HUD / 'radar_needle.dds')
    if args.preview:
        prev = Image.new('RGBA', (SIZE[0] * 2 + 24, SIZE[1] + 16), (41, 54, 62, 255))
        for k, tint in enumerate(((225, 45, 45), (255, 255, 255))):
            t = np.asarray(im, np.float32) * (np.array(tint + (255,), np.float32) / 255)
            prev.alpha_composite(Image.fromarray(t.astype(np.uint8), 'RGBA'), (8 + k * (SIZE[0] + 8), 8))
        prev.save(args.preview)
    print('wrote radar_needle.dds')


if __name__ == '__main__':
    main()
