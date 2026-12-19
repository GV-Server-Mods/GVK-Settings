---
title: Starter Baserunner paint (S'jet palette)
covers:
  - Content/Data/Prefabs/Baserunner.sbc
  - tools/Update-PrefabPaint.py
checked: 2026-12-19
---

# Starter Baserunner paint (S'jet palette)

The respawn rover (`RespawnRover` in `RespawnShips.sbc`, prefab id `Baserunner`, display name "Starter Baserunner") wears the same COALITION colors as the NPC and store grids (hub GVK-Settings#823). Palette, mask math and the in-game calibration: GVK_Derelicts `Docs/design/prefab-paint.md` and the se-dev-kharak skill's `references/faction-palette.md`.

## What it does
`tools/Update-PrefabPaint.py` is the GVK_Derelicts script with its file list cut to `Baserunner`. It changes `ColorMaskHSV` only, never `SkinSubtypeId`.

| Before (blocks) | After |
| --- | --- |
| Pale yellow `0.108333334, -0.21, 0.55` (338) | Ochre Yellow `0.090, -0.120, 0.414` |
| Near-black `0, -0.8, -0.3` (122) | Dark Charcoal `0.583, -0.715, -0.266` |
| Black `0, -0.8, -0.45` under `Battered_Armor` (4) | Dark Charcoal |
| Black `0, -0.8, -0.45` under `Dust_Armor` (96, running gear) | unchanged |
| Red `0, 0.15, 0.25` and blue `0.575, 0.15, 0.2` (4) | unchanged |

Run `python tools/Update-PrefabPaint.py` after re-exporting the prefab; `--check` lists what is off the palette without writing.

## Known limits
- `Content/Textures/GUI/Prefabs/StarterBaserunner.dds` (the spawn screen icon) still shows the old yellow until the owner takes a new screenshot.
- Other prefabs in this repo (`KASSPOD 2`) and in GVK_Derelicts keep their old yellow until the owner decides (hub #823).
