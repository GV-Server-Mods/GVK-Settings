"""Move the starter Baserunner's paint onto the S'jet palette (GVK-Settings#823).

Same rules as GVK_Derelicts tools/Update-PrefabPaint.py (palette in se-dev-kharak references/faction-palette.md), run on
this repo's prefabs. Each ColorMaskHSV becomes real HSV first (h = x, s = clamp(y + 0.8), v = clamp(z + 0.45);
MyColorPickerConstants), then the first matching rule applies:
- Yellow (hue 0.09 to 0.16, s >= 0.45, v >= 0.6) -> Ochre Yellow
- Orange (hue 0.03 to under 0.09, s >= 0.6, v >= 0.6) -> Coalition Orange
- Near-black grey (s <= 0.05, v 0.14 to 0.21) -> Dark Charcoal
- Black (s <= 0.05, v under 0.14) under Battered_Armor -> Dark Charcoal (it renders as trim grey with that skin)
- White (s <= 0.05, v >= 0.8) -> Off-White
Anything else stays: black running gear under other skins, reds, blues. Only ColorMaskHSV changes, never SkinSubtypeId.

Usage (from the repo root): python tools/Update-PrefabPaint.py [--check]
--check lists what it would change and exits 1 if anything is left, without writing. Files keep their BOM and line
endings.
"""
import argparse
import re
import sys
from collections import Counter
from pathlib import Path
from typing import Iterator, Optional

ROOT = Path(__file__).resolve().parents[1]
PREFABS = ("Baserunner",)

Mask = tuple[str, str, str]
OCHRE: Mask = ("0.090", "-0.120", "0.414")
ORANGE: Mask = ("0.053", "0.074", "0.389")
CHARCOAL: Mask = ("0.583", "-0.715", "-0.266")
OFF_WHITE: Mask = ("0.13", "-0.761", "0.452")
NAMES = {OCHRE: "Ochre Yellow", ORANGE: "Coalition Orange", CHARCOAL: "Dark Charcoal", OFF_WHITE: "Off-White"}

MASK = re.compile(r'<ColorMaskHSV x="([^"]*)" y="([^"]*)" z="([^"]*)" />(\s*<SkinSubtypeId>([^<]*)</SkinSubtypeId>)?')


def target(x: float, y: float, z: float, skin: str) -> Optional[Mask]:
    """Return the palette mask for a block's paint, or None to leave it alone."""
    s = min(1.0, max(0.0, y + 0.8))
    v = min(1.0, max(0.0, z + 0.45))
    if 0.09 <= x <= 0.16 and s >= 0.45 and v >= 0.6:
        return OCHRE
    if 0.03 <= x < 0.09 and s >= 0.6 and v >= 0.6:
        return ORANGE
    if s <= 0.05 and 0.14 <= v <= 0.21:
        return CHARCOAL
    if s <= 0.05 and v < 0.14 and skin == "Battered_Armor":
        return CHARCOAL
    if s <= 0.05 and v >= 0.8:
        return OFF_WHITE
    return None


def same(a: Mask, b: Mask) -> bool:
    return all(abs(float(p) - float(q)) < 1e-4 for p, q in zip(a, b))


def prefab_files() -> Iterator[Path]:
    for name in PREFABS:
        yield ROOT / "Content/Data/Prefabs" / (name + ".sbc")


def repaint(text: str, changed: Counter) -> str:
    def fix(m: re.Match) -> str:
        old: Mask = (m.group(1), m.group(2), m.group(3))
        new = target(float(old[0]), float(old[1]), float(old[2]), m.group(5) or "")
        if new is None or same(old, new):
            return m.group(0)
        changed[new] += 1
        return '<ColorMaskHSV x="%s" y="%s" z="%s" />%s' % (new + (m.group(4) or "",))

    return MASK.sub(fix, text)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check

    left = 0
    totals: Counter = Counter()
    for path in prefab_files():
        raw = path.read_bytes()
        bom = raw.startswith(b"\xef\xbb\xbf")
        text = raw[3:].decode("utf-8") if bom else raw.decode("utf-8")
        changed: Counter = Counter()
        out = repaint(text, changed)
        count = sum(changed.values())
        if not count:
            continue
        left += count
        totals.update(changed)
        print("%s: %d block(s) to repaint" % (path.relative_to(ROOT).as_posix(), count))
        if not check:
            path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + out.encode("utf-8"))
    for mask, count in totals.items():
        print("  %s: %d" % (NAMES[mask], count))
    if check and left:
        print("%d block(s) off the S'jet palette; run python tools/Update-PrefabPaint.py" % left)
        return 1
    print("%d block(s) %s." % (left, "repainted" if left else "off the palette: none"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
