---
title: Full-color icons for the remaining GVK and Workshop mods
covers:
  - Content/Data/ModAdjuster/ModAdjusterFiles.txt
  - Content/Data/ModAdjuster/CubeBlocks/CubeBlocks_ExtraReinforcedConveyors.xml
  - Content/Data/ModAdjuster/CubeBlocks/CubeBlocks_Thrusters.xml
  - tools/icon_inventory.py
  - tools/models/mwm_upgrade.py
  - tools/models/build_render.py
checked: 2026-12-28
---

# Full-color icons for the remaining GVK and Workshop mods

Block, item and group icons in the GVK and server mods are full color instead of the old flat blue (hub #766). Default tool: Keen's Icon Studio; Blender only where Icon Studio gets an icon wrong or can't load the model (gvk-wiki `wiki/decisions/2026-11-18-icons-from-icon-studio.md`).

![Large-grid large atmospheric thruster](atmo-thruster-icons/AtmosphericThrusterLargeLarge_K.png) ![Large-grid small atmospheric thruster](atmo-thruster-icons/AtmosphericThrusterSmall_K.png) ![Small-grid large atmospheric thruster](atmo-thruster-icons/SmallAtmosphericThrusterLargeLarge_K.png) ![Small-grid small atmospheric thruster](atmo-thruster-icons/SmallAtmosphericThrusterSmall_K.png)

The reviewed renders of the four vanilla atmospheric thruster icons.

## Where icons live

| Icons for | Files | How they apply |
| --- | --- | --- |
| GVK mods | In each mod's own repo, under the original name and format | No SBC change |
| GVK_Settings' own blocks | `Content/Textures/GUI/Icons/`, `Content/Textures/Icons/` | Its own SBC |
| Workshop mods | `Content/Textures/GUI/Icons/<Mod>/` (`MABuster`, `AQDConveyorExpansion`, `WaterTank`, `CowboyHats`, `MES`, `POMXL`, `CargoScanner`) | ModAdjuster `<Icon>` overrides in `Content/Data/ModAdjuster/`, each file listed in `ModAdjusterFiles.txt`; ModAdjuster reads the paths from GVK_Settings |
| Vanilla atmospheric thrusters | `Content/Textures/GUI/Icons/Vanilla/<Keen's file name>.dds` | `<Icon>` lines on the four subtypes in `CubeBlocks_Thrusters.xml` (also covers GVK's small-grid definitions of them) |

- 128 px; DDS as BC7 sRGB, PNG stays PNG. The game draws icons with premultiplied alpha, so a clear but white background shows as a white box. Icons with a baked-on logo or symbol are built from Keen's own file and stored like it (premultiplied, `BC7_UNORM_SRGB`, full mips).
- **Workshop mods not overridden**: Extra Reinforced Conveyors' own icons are already full color (its XML has no `<Icon>` lines). SC Blockers was replaced by GVK's blockers ([admin blockers](admin-blockers.md)). Blue by design and left alone: AQD research blueprints and chips, Build Info's multitool, HydrogenThing's Plasma text (owner).
- Keen's ion and hydrogen thruster icons are Keen's own.
- A game update that redraws the atmospheric thrusters won't show while the `<Icon>` lines are there.

## Looks and decisions

- **Thruster camera**: Keen's own thruster angle (Icon Studio 155 around, 20 up; `build_render.py` yaw 205, pitch 20), nozzle forward, so they line up with Keen's ion and hydrogen icons. Grey paint, model at 75% of the frame. A closer head-on angle looked out of line with the set.
- **Hover engines**: Blender renders with the green glow of `emissive10` lit (`EMISSIVE_TINT='0,1,0,5'`, `EMISSIVE='^emissive10'`; `emissive11` reads grey, so unlit), chrome `SHINY_ROUGH=0.3`, `REFLECT=<Blender>\datafiles\studiolights\world\studio.exr`, `REFLECT_STRENGTH=0.6`, camera yaw 225, pitch 35, no text labels.
- **Resource node drills**: drill heads, tubes and other parts are loaded by the block scripts, not the model, so Icon Studio misses them; the Blender render places them where the scripts do.
- **GV_DrillBlocker and GV_MnM**: Keen's ore detector and projector icons with the GV logo and crown baked in.
- **Overlays**: `Textures/Icons/GV_Icon_Overlay.dds` (GV logo, lower right) is a second `<Icon>` layer on the Limited Prod Zone, Turbo Encabulator and admin blockers. The Core Beacons G menu group uses `Core_Light.dds`.
- **P.O.M XL**: each icon carries "XL" lower left in the blocker label style (Bahnschrift Bold 26 px, white, dark outline). The GV logo lower right is reserved for GVK's own XL blocks.
- **Cargo Scanner**: Keen's beacon icon plus Keen's grid-broadcasting HUD symbol bottom right (white, 2 px dark outline), so it no longer looks like a beacon.
- **AQD**: `AQD_LG_ConveyorStraight5x1` was re-captured with the port end toward the camera (20 up, 155 around). ModAdjuster replaces the whole icon list, so the AQD override lists the icon and the `AQD_Logo.dds` layer (copied into GVK_Settings), on the T, Vent and small-grid adapter too.
- **GVK_Weapons camera**: one fixed camera left long guns tiny, so every weapon block and long magazine has its own. Blocks: 155 around, raised from 20 to at most 35 up only where that fills at least 10% more of the tile. Long guns: 160 around, 20 up. Missiles point down to the right. A subtype with no entry falls back to Keen's entry for its TypeId, so give every block one (`tools/icon_tilt.py --frame` writes them).

## Redoing or adding icons

1. `tools/icon_inventory.py` on a mod folder lists its blue icons and writes a contact sheet. `tools/icon_tilt.py` finds flat models that need a steeper camera.
2. Icon Studio: Mod Directory = the deployed mod or the Workshop folder, Load Mod, batch render. Renders land in `%APPDATA%\Godot\app_userdata\SE Icon Studio\temp\renders`; copy them out before the next launch.
3. Ship per the table above, build, and check the deployed copy.

**Icon Studio traps:**
- With "update definition icons on export" on, an export writes to each definition's icon path: it **overwrites Keen's files** in the game's `Content` for vanilla blocks a mod redefines, writes DDS files into the loaded mod and rewrites its `<Icon>` lines. It must be on to render a block whose icon already exists. So: back up the mod's Workshop folder, turn it on with Icon Studio closed, batch only what you need, copy the PNGs, restore the folder, turn it off, and run Steam's Verify integrity if anything under `Content` changed (an MDK rebuild cleans a GVK mod).
- Keep `delete_original_definition_icons_on_export` off.
- It crashes (memory error, or freezes the PC) on old `.mwm` models (`01097001`). `tools/models/mwm_upgrade.py` converts a scratch copy, but it stays unstable: render those in Blender.

**Blender** (`tools/models/build_render.py`, then `frame_icon.py`): `ALIAS` links mod materials to SEUT materials with textures, `TURN` poses a subpart. `mwm_mesh.py` follows the `GeometryDataAsset` tag to `_LOD0.mwm` stubs. A decal wrapped on a curved face renders garbled; `tools/models/mwm_hide_faces.py` zeroes those faces.

```powershell
# From the repo root; $w = one scratch folder per block. Other three: Large\AtmosphericThrusterSmall, Small\AtmosphericThruster{Large,Small}
python tools\models\mwm_mesh.py "<Content>\Models\Cubes\Large\AtmosphericThrusterLarge.mwm" "$w\AtmosphericThrusterLarge.json"
python tools\models\mwm_mesh.py "<Content>\Models\Cubes\Large\AtmosphericThrusterLargePropeller.mwm" "$w\AtmosphericThrusterLargePropeller.json"
$env:MAIN = 'AtmosphericThrusterLarge'
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --python tools\models\build_render.py -- $w "$w\render.png" 0 205 20 512
python tools\models\frame_icon.py "$w\render.png" "$w\render.png" "$w\icon.png" 0.75
```
