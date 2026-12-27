---
title: Full-color icons for the remaining GVK and Workshop mods
covers:
  - Content/Data/ModAdjuster/ModAdjusterFiles.txt
  - Content/Data/ModAdjuster/CubeBlocks/CubeBlocks_ExtraReinforcedConveyors.xml
  - Content/Data/ModAdjuster/CubeBlocks/CubeBlocks_Thrusters.xml
  - tools/icon_inventory.py
  - tools/models/mwm_upgrade.py
  - tools/models/build_render.py
checked: 2026-12-16
---

# Full-color icons for the remaining GVK and Workshop mods

Status: **in progress** (owner, 2026-11-23: "Go"). Tracked on hub #766. Method decided 2026-11-18: Keen's Icon Studio, with Blender only for the icons it gets wrong (gvk-wiki `wiki/decisions/2026-11-18-icons-from-icon-studio.md`). Owner, 2026-11-23: "I want to use the icon studio as much as I can", and all three groups below.

Rechecked against the repo 2026-12-16: `ModAdjusterFiles.txt` and `CubeBlocks_Thrusters.xml` match this doc. The Kharak Arsenal patch file was added to `ModAdjusterFiles.txt` on 2026-12-13 and dropped again on 2026-12-15 (hub #871), so the list is as it was on 2026-12-05. `CubeBlocks_ExtraReinforcedConveyors.xml` has no `<Icon>` lines, and the four Vanilla atmospheric icons under `Content/Textures/GUI/Icons/Vanilla/` exist and are referenced.

Already done: GVK_Weapons (5d2e2ad), GVK_Suspension (SEUT renders, Icon Studio can't put a wheel on a suspension), and GVK_Settings' core beacons, scrap beacons, hydrogen tank and runway (00c7987).

## Scope

Blue-icon counts are from the hub #766 inventory (2026-11-20); step 1 recounts them.

| Group | Mod | Blue icons | How it ships |
| --- | --- | --- | --- |
| GVK mods | GVK_HoverEngines | 8 | Overwrite the files in the repo, keeping each name and format; Workshop upload later |
| | GVK_ResourceNodes | 3 | same |
| | GVK_PipelinesNoPhysics | 1 | same |
| | GV_DrillBlocker | 1 | same |
| | GVK_ToolCore_Tools | 1 | same |
| | GV_MnM | 1 | same |
| | GVK_Settings | what step 1 finds left of its 18 | same |
| Home-tab Workshop mods | P.O.M XL Blocks (2943729620) | 26 | Icons in GVK_Settings, ModAdjuster `<Icon>` overrides |
| | MA Buster Blocks (2449073590) | 6 | same |
| | AQD Conveyor Expansion (1864380341) | 4 | same |
| | SC Blockers (2661300547) | 1 | same |
| | Water Tank (3633905517) | 1 | same |
| | Build Info (514062285) | 1 | same |
| | Extra Reinforced Conveyors (2800974378) | 0 | Its own icons are full color; GVK_Settings overrides them with blue ones. Drop the four `<Icon>` lines in `CubeBlocks_ExtraReinforcedConveyors.xml` |
| Other Workshop mods | King of the Hill | 2 | ModAdjuster. The inventory names 2388326362; the S11 world loads 2863919629, so step 1 checks which |
| | Cowboy Hats (2233651927) | 3 | same |
| | AQD Upgradeable Gyroscopes (2621169600) | 1 | same |
| | HydrogenThing (2493525535) | 1 (item) | same, item override |
| | Modular Encounters Systems | 1 | same |
| Vanilla redo | Keen's base ion and atmospheric thrusters, large and small, both grids (8 blocks) | 6 files: `thrust`, `thrust_large`, `AtmosphericThrusterLargeLarge`, `AtmosphericThrusterSmall`, `SmallAtmosphericThrusterLargeLarge`, `SmallAtmosphericThrusterSmall`. Full color already (blue score about -1), but poor renders (owner, 2026-11-23: "redo some of the vanilla ones that look like hot garbage, mainly the vanilla base ion engines and atmospheric engines") | Icons in GVK_Settings `Content/Textures/GUI/Icons/Vanilla/`, `<Icon>` lines on those subtypes in the existing ModAdjuster `CubeBlocks_Thrusters.xml`. Only the four atmospheric thrusters have shipped (2026-12-05, see below); the ion files are still Keen's. A game update that redraws them won't show until those lines go |

**Recount, 2026-11-23** (`tools/icon_inventory.py`, blue icon files per mod; several blocks can share one file): GVK_HoverEngines 8 (33 definitions; every icon has "1x1/3x3 HOVER ARMORED" text baked in), GVK_ResourceNodes 3, GVK_PipelinesNoPhysics 1, GV_DrillBlocker 1, GVK_ToolCore_Tools 1, GV_MnM 1, GVK_Settings 2, MA Buster 6, AQD Conveyor Expansion 5, SC Blockers 1 (shared by its 8 shapes), Water Tank 1, Build Info 1, King of the Hill 2 (the S11 and NPC Dev worlds load 2863919629), Cowboy Hats 3, AQD Gyroscopes 2, HydrogenThing 1, MES 1. **P.O.M XL: 0**, its icons are already full color, so it drops out. Extra Reinforced Conveyors' own icons: 0 blue, confirmed.

**Icon Studio crashes on old models (2026-11-23):** it stopped with a memory error on GVK_HoverEngines' `SmallAtmosphericHoverEngine_SmallBlockV2` (owner's screenshot), after rendering only the four 3x3 icons whose large-grid models are in the current `.mwm` format (`01157001`). The other 16 hover models are `01097001`, which keeps 7 material numbers per mesh part that the current format dropped; read as the current format, a part's index count comes out in the millions. `tools/models/mwm_upgrade.py` copies a mod to a scratch folder and rewrites its old models in the current format (same vertices, parts and materials, checked with `mwm_mesh.py`). Icon Studio loads that copy; the mod itself is never changed. On the converted copy it saved two more renders and then froze the owner's PC (owner, 2026-11-23: "this tool seems extremely unstable"), so mods with old models go to Blender instead.

**Icon Studio overwrote Keen's icons (found 2026-11-23):** with "update definition icons on export" on, an export writes each render to the definition's own icon path. For a vanilla block that a mod redefines but keeps Keen's icon path, that path is the game's `Content` folder, so the GVK_Weapons trial (2026-11-18) and the GVK_Settings batch (2026-11-19) replaced 129 of Keen's icon files on the owner's PC. Keen's `beacon.dds`, for one, became the Light core lying on its side. Steam's Verify integrity restored them (owner, 2026-11-23). Keep `delete_original_definition_icons_on_export` off. `update_definition_icons_on_export` has to be on to get renders at all: with it off, a batch skips every block whose icon is already a file in its mod, so it saved nothing for MA Buster (2026-11-23). With it on, a batch also writes a DDS into the loaded mod's folder for every block, rewrites the mod's SBC `<Icon>` lines, and overwrites Keen's file for each vanilla block the mod redefines (AQD's batch replaced nine of Keen's conveyor icons). So for a Workshop mod: back up its Workshop folder, turn the setting on with Icon Studio closed, batch only the blocks needed, copy the PNGs from `temp\renders`, put the folder back from the backup, turn the setting off, and run Steam's Verify integrity if any file under the game's `Content` changed. Two of the vanilla atmospheric thruster icons were among the overwritten files, so check the vanilla redo row again against the restored files.

**GVK_HoverEngines pilot, 2026-11-23: all 8 icons in Blender, engines lit.** Icon Studio's six renders passed review, and so did Blender's two 1x1 Mil icons, matched to Icon Studio's camera, fill and look (owner: "All pass"). The owner then asked for the engines' green glow ("just to add some more color"), which Icon Studio can't show, so all 8 were re-rendered in Blender with `tools/models/build_render.py` and passed (owner: "all pass", after the 1x1 Civ was turned to face left like the others). No text labels (owner: "No text"). Settings:
- Glow: only `emissive10`, the material the mod's script lights, in its default green at its emissivity (`EMISSIVE_TINT='0,1,0,5'`, `EMISSIVE='^emissive10'`). The script gives `emissive11` dark red at 1, which reads as grey, so it stays unlit.
- Chrome: `SHINY_ROUGH=0.3`, `REFLECT=<Blender>\datafiles\studiolights\world\studio.exr`, `REFLECT_STRENGTH=0.6`, so the chrome reflects like Icon Studio's (owner asked for its reflections).
- Camera: yaw 225, pitch 35, 75% fill. Materials: each mod material linked to the SEUT material with its textures (`ALIAS`, some by texture name).

**Other GVK mods, 2026-11-23 (built and deployed, not committed).** All 128 px BC7, one mip, under each file's existing name:
- GVK_ResourceNodes, the three static drills: Blender, same chrome settings, no glow. Their drill heads, tubes, slammer, pipes and lever are loaded by the block scripts, not the model, so Icon Studio leaves them out; the render places them where the scripts do.
- GVK_PipelinesNoPhysics (Pipeline Cargo) and GVK_ToolCore_Tools (Salvage Beam turret): Icon Studio (owner).
- GV_DrillBlocker and GV_MnM: Keen's ore detector and projector icons, baked with the owner's GV logo and crown images. The first try was dark, and the GV logo had a white box (owner, in game, 2026-11-23). The game draws icons with premultiplied alpha, and the logo's clear background is white at low alpha, so that white showed. The darkness came from an earlier PNG export of Keen's icon. They are now stored like Keen's icons: decoded fresh from Keen's file, premultiplied, BC7_UNORM_SRGB with full mips. The same goes for `GV_Icon_Overlay.dds`.
- GVK_Settings: `Textures\Icons\GV_Icon_Overlay.dds` (the GV logo, lower right) is a second `<Icon>` layer on the Limited Prod Zone and the Turbo Encabulator component (owner, 2026-11-23; the NoThrusterZone and NoLargeGridZone beacons that also had it were removed in the KOTH cutover, GVK-Settings#631). The Limited Prod Zone now uses Keen's ore detector icon to match its model, and its old blue `DrillBlocker.dds` is removed.
- The Core Beacons G menu group uses `Core_Light.dds` instead of Keen's `beacon.dds` (owner, 2026-11-23).
- None left in the GVK mods. `tools/icon_inventory.py` had flagged the Respawn Rover (`BaserunnerStart.png`), but that is the respawn screen's screenshot of the Baserunner, and the sky read as blue (owner, 2026-11-23: it "doesn't show a blue icon in the respawn screen"). The inventory now skips respawn ships.

**Workshop batch, 2026-11-23: 18 icon files.** Redo: MA Buster 6, AQD Conveyor Expansion 3 (the SG adapter, LG T and LG vent), SC Blockers 1 (`Fake.dds`, shared by its shapes and its group), Water Tank 1, King of the Hill 2 (Admin Kit, Zone Block), Cowboy Hats 3, MES 1 (suit upgrade station). Skipped as blue by design (owner, 2026-11-23): the AQD research blueprints and research chips, Build Info's multitool, HydrogenThing's Plasma text. The Admin Kit model is the old `.mwm` format that crashes Icon Studio, so King of the Hill is rendered in Blender; the other six mods go through Icon Studio. `tools/icon_tilt.py` found no flat models in them.

**Shipped, 2026-11-23 (runbook E28):** 42 icons in `Content/Textures/GUI/Icons/<Mod>/` (`MABuster`, `AQDConveyorExpansion`, `WaterTank`, `CowboyHats`, `MES`, `KingOfTheHill`, `POMXL`), with ModAdjuster files for the blocks, the MA Buster and P.O.M XL variant groups, and KOTH's Admin Kit component and blueprint class. The `KingOfTheHill` icons and their three ModAdjuster files were removed with the old KOTH mod in the KOTH cutover (GVK-Settings#631). SC Blockers left the batch: GVK replaces that mod with its own blockers (`admin-blockers.md`). P.O.M XL needed overrides after all: Steam's file check on 2026-11-23 re-downloaded it and brought back its blue icons, which Icon Studio had overwritten on 2026-11-19. Its 26 icons carry "XL" in the lower left, in the blocker label style (Bahnschrift Bold 26 px, white with a dark outline); the owner's own XL blocks will add the GV logo in the lower right (owner, 2026-11-23). Extra Reinforced Conveyors' own icons are full color, so its four `<Icon>` overrides and GVK_Settings' blue `Rein*.dds` copies were removed.

**Cargo Scanner badge (2026-11-23, E30 passed).** GV Cargo Scan (2827938202) used Keen's plain beacon icon, so both scanner sizes looked like a beacon. They now get `Textures/GUI/Icons/CargoScanner/CargoScanner.dds` through `CubeBlocks_CargoScanner.xml`: Keen's beacon icon with Keen's grid broadcasting HUD symbol bottom right, in white with the dark 2 px outline of the XL and blocker labels (owner picked it from three of Keen's signal symbols, 2026-11-23). It is stored like Keen's icons (premultiplied, BC7_UNORM_SRGB, full mips).

**AQD 5x conveyor (2026-11-23, runbook E31).** AQD's own icon for `AQD_LG_ConveyorStraight5x1` showed the tube from the far end. The owner re-captured it in Icon Studio with the port end toward the camera, as Keen shows long blocks (20 up, 155 around), and it ships as `Textures/GUI/Icons/AQDConveyorExpansion/AQD_LG_ConveyorStraight5x1.dds` through `CubeBlocks_AQDConveyorExpansion.xml`. AQD draws its logo as a second `<Icon>` layer, and ModAdjuster replaces the whole icon list and reads every path from GVK_Settings, so the override lists both layers and ships a copy of `AQD_Logo.dds`. The T, Vent and small-grid Adapter get the logo layer too, though AQD gave them none (owner, 2026-11-23). The block stays: vanilla's longest conveyor is 3 cells, the COAL Mastodon prefab uses nine of these, and Block Restrictions can't limit conveyors.

**GVK_Weapons re-render, per-block camera (2026-11-23, E29 passed; GVK_Weapons 6ede5f5).** At Icon Studio's one camera (45 degrees around, 35 up) a long gun runs corner to corner and leaves the tile looking empty, so the owner asked for every weapon block and the long ammo magazines to get their own camera (owner, 2026-11-23: "Per-block camera"). 35 icon files changed, all passed on the review sheet (owner, 2026-11-23: "Ship all").
- **Camera rules** (`tools/icon_tilt.py --frame`). A first try that also turned blocks around pointed barrels at the camera, and 60 up was "way too steep" (owner). Keen's weapon icons stay at 20 to 40 up, so blocks keep Keen's 155 around and rise from 20 to at most 35 up, only where that covers at least 10% more of the tile. Long guns keep Keen's small autocannon camera, 20 up and 160 around. Magazines try 105 to 165 around and 25 to 45 up. The Griffin missile is turned to point down to the right like the others.
- **Every block needs an entry.** A subtype with no override falls back to Keen's entry for its TypeId (`LargeMissileTurret#EMPTY_SUBTYPE`, 20 up), not to the 35 up default (owner saw the Heavy Flak load at 20).
- **Blender renders** (`tools/models/build_render.py`; Icon Studio drew their subparts wrong): Griffin Turret with its elevation at 45 degrees (`TURN`), Longsword Turret, and the fixed Griffin Launcher laid flat and turned a quarter so the missile tips show (owner picked it, 2026-11-23). The torpedo tubes (block goes soon), the PD-COIL family, Hurricane and `GVK_GriffinMissileLauncher` keep their icons.
- **Griffin missile nose.** Its decal (`Atlas4_VeryDark`) wraps the curved nose and rendered garbled, the curved-face decal fault in se-dev-seut. `tools/models/mwm_hide_faces.py` gave those triangles zero area in `HWK_QuadMissileLauncher_Ammo.mwm` and its LOD1, so the nose shows plain metal (owner accepted it).
- **Content files.** "Update definition icons on export" was on for the batch, so it overwrote Keen's icons under the game's `Content` (the small Griffin Launcher's `RocketLauncherReload.dds` went missing in game) and wrote into the deployed mod. An MDK rebuild cleaned the mod, Steam's Verify integrity puts Keen's files back, and the setting is off again.

**Vanilla atmospheric thrusters, 2026-12-05 (review sheet, nothing shipped).** The owner: Keen's four regular atmospheric thruster icons "look terrible" and face the wrong way (they show the intake fan, from 155 around). `Docs/design/atmo-thruster-icons/` holds Keen's current icon next to three renders per block, made in Blender with `tools/models/build_render.py`: A at the house angle, B near head-on at the nozzle, C from the intake side. These models are version 01157002 stubs whose geometry sits in a `_LOD0.mwm` (the `GeometryDataAsset` tag), which `mwm_mesh.py` now follows. `build_render.py` now drops a subpart dummy's scale, as the game does (`MyEntitySubpart.GetSubpartFromDummy`), so the propeller keeps its size. **Shipped (owner picked K, 2026-12-05):** K is B's models at Keen's own thruster camera (155 around, 20 up in Icon Studio's override file, the same for ion, hydrogen and atmospheric); B sat 10 degrees nearer the nozzle axis and 5 higher, so its nozzles did not line up with Keen's. The four atmospheric thrusters (`LargeBlockLargeAtmosphericThrust`, `LargeBlockSmallAtmosphericThrust`, `SmallBlockLargeAtmosphericThrust`, `SmallBlockSmallAtmosphericThrust`) get `Content/Textures/GUI/Icons/Vanilla/<Keen's file name>.dds` through `<Icon>` lines in `CubeBlocks_Thrusters.xml`. That also covers GVK's own small-grid definitions of the same subtypes. The ion and hydrogen thruster icons are still Keen's; the Vanilla redo row's ion files were not part of this pass.

## Steps

1. **Recount** (me). A new GVK_Settings `tools/icon_inventory.py` lists, for a mod folder, each block, item and variant group whose `<Icon>` file the mod ships, converts it with SEUT's texconv into a scratch folder, and flags the blue ones (blue channel well above red and green over the icon's opaque pixels, checked first on one known blue and one known full-color icon). It writes a CSV and an old-icon contact sheet per mod.
2. **Flat models** (me): run `tools/icon_tilt.py` on the mod folder, so Icon Studio gives plates and slabs a steeper camera.
3. **Render** (owner): Icon Studio, Mod Directory = the deployed mod (`%APPDATA%\SpaceEngineers\Mods\<mod>`) for GVK mods, or the Workshop folder (`steamapps\workshop\content\244850\<id>`) for the others; Load Mod, batch render. Tell me when it's done.
4. **Collect and check** (me): copy the renders out of `%APPDATA%\Godot\app_userdata\SE Icon Studio\temp\renders` before the next launch, keep the ones step 1 flagged, check framing (128 px, about 75% fill, nothing clipped), and make an old-versus-new contact sheet.
5. **Review** (owner): pass or reject each icon on the sheet. A reject gets a second Icon Studio try first; Blender only if Icon Studio can't do it.
6. **Ship** (me):
   - GVK mods: replace each icon file in place (DDS as BC7 sRGB with SEUT's texconv preset, PNG stays PNG), so no SBC changes.
   - Workshop mods: icons into GVK_Settings `Content/Textures/GUI/Icons/<Mod>/`, `<Icon>` overrides in `Content/Data/ModAdjuster/CubeBlocks/CubeBlocks_<Mod>.xml` (and a variant group file where a mod's group has its own icon), each listed in `ModAdjusterFiles.txt`. ModAdjuster puts GVK_Settings' folder in front of the path.
   - Build, check the deployed copy has the new files, one runbook entry per batch.
7. **In game** (owner): reload the NPC Dev world and look over the G menu.

**Order:** pilot GVK_HoverEngines (8 icons, local copy, the test world loads it) through every step, then the other GVK mods in one batch, then P.O.M XL, then the rest of the Workshop mods in one batch, then the vanilla thrusters (Icon Studio has to be pointed at Keen's thruster definitions; step 3 for that batch is settled when we get there). Nothing is committed or uploaded until the owner says so.
