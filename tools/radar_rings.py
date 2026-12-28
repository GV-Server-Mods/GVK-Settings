"""The radar's ring and signal-dot textures, with mipmaps so the game's trilinear filter keeps them smooth when drawn small.

radar_dot: a white disc on a dark rim (alpha 230), the rim GvkRadarScale.SIGNAL_DOT_EDGE times the disc, tinted grey
by the HUD. radar_ring_64/128/256: a white circle line 4, 2 and 2 texels thick in 256, 256 and 512 px, which is 1 px
wide when the ring is drawn 64, 128 and 256 px across; GvkRadarScale.RingTexture picks one by the ring's size and
RING_INSET there must match the line's distance from the border here.

Usage: python tools/radar_rings.py
Writes Content/Textures/HUD/radar_dot.dds and radar_ring_*.dds (materials of the same names in Content/Data/Material.sbc).
"""
import struct
from dataclasses import dataclass
from pathlib import Path

import numpy as np

HUD = Path(__file__).resolve().parent.parent / 'Content' / 'Textures' / 'HUD'
DOT_SIZE = 32
DOT_EDGE = 1.75       # GvkRadarScale.SIGNAL_DOT_EDGE
DOT_RIM_ALPHA = 230 / 255
RING_INSET = 2.0      # Texels between the line's outer edge and the border: GvkRadarScale.RING_INSET
SUPERSAMPLE = 8


@dataclass(frozen=True)
class RingTexture:
    name: str
    size: int
    line: int


RINGS = (RingTexture('radar_ring_64', 256, 4), RingTexture('radar_ring_128', 256, 2), RingTexture('radar_ring_256', 512, 2))


def radius_grid(n: int) -> np.ndarray:
    """Each supersample's distance from the middle, in texels."""
    g = (np.arange(n * SUPERSAMPLE) + 0.5) / SUPERSAMPLE - n / 2
    return np.hypot(*np.meshgrid(g, g))


def downsample(a: np.ndarray, factor: int) -> np.ndarray:
    n = a.shape[0] // factor
    return a.reshape(n, factor, n, factor, a.shape[2]).mean(axis=(1, 3))


def dot() -> np.ndarray:
    """Premultiplied RGBA floats."""
    r = radius_grid(DOT_SIZE)
    outer = DOT_SIZE / 2 - 1.0
    core = (r <= outer / DOT_EDGE).astype(np.float32)
    rim = ((r > outer / DOT_EDGE) & (r <= outer)).astype(np.float32) * DOT_RIM_ALPHA
    return downsample(np.dstack([core, core, core, core + rim]), SUPERSAMPLE)


def ring(tex: RingTexture) -> np.ndarray:
    """Premultiplied RGBA floats."""
    centre = tex.size / 2 - tex.line / 2 - RING_INSET
    a = (np.abs(radius_grid(tex.size) - centre) <= tex.line / 2).astype(np.float32)
    return downsample(np.dstack([a, a, a, a]), SUPERSAMPLE)


def mip_chain(level0: np.ndarray) -> list[np.ndarray]:
    """Box-filtered halvings down to 1 x 1, filtered premultiplied so dark edges don't bleed into clear texels."""
    levels = [level0]
    while levels[-1].shape[0] > 1:
        levels.append(downsample(levels[-1], 2))
    return levels


def to_bgra(premultiplied: np.ndarray) -> bytes:
    """Straight-alpha BGRA bytes: the sprite shader premultiplies the texture itself."""
    alpha = premultiplied[..., 3:4]
    rgb = np.where(alpha > 1e-6, premultiplied[..., :3] / np.maximum(alpha, 1e-6), 1.0)
    rgba = np.clip(np.dstack([rgb, alpha]) * 255 + 0.5, 0, 255).astype(np.uint8)
    return rgba[..., [2, 1, 0, 3]].tobytes()


def write_dds(path: Path, levels: list[np.ndarray]) -> None:
    """Uncompressed 32-bit A8R8G8B8 DDS with a full mip chain, the format the other HUD textures use."""
    n = levels[0].shape[0]
    flags = 0x1 | 0x2 | 0x4 | 0x8 | 0x1000 | 0x20000  # caps, height, width, pitch, pixel format, mip count
    pixel_format = struct.pack('<8I', 32, 0x41, 0, 32, 0x00FF0000, 0x0000FF00, 0x000000FF, 0xFF000000)
    caps = struct.pack('<4I', 0x1000 | 0x8 | 0x400000, 0, 0, 0)  # texture, complex, mipmap
    header = struct.pack('<4s7I', b'DDS ', 124, flags, n, n, n * 4, 0, len(levels)) + b'\0' * 44
    with path.open('wb') as f:
        f.write(header + pixel_format + caps + b'\0' * 4)
        for level in levels:
            f.write(to_bgra(level))


def main() -> None:
    write_dds(HUD / 'radar_dot.dds', mip_chain(dot()))
    for tex in RINGS:
        write_dds(HUD / f'{tex.name}.dds', mip_chain(ring(tex)))
    print('wrote radar_dot.dds and', ', '.join(f'{t.name}.dds' for t in RINGS))


if __name__ == '__main__':
    main()
