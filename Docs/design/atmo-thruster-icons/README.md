# Vanilla atmospheric thruster icons (hub #766)

Review sheet for new full-colour icons of the four regular vanilla atmospheric thrusters. Nothing in the mod points at them yet: the owner picks an angle first (hub #766 step 6).

`contact-sheet.png` shows Keen's current icon (column 1) next to three renders per block:

| Column | Camera (around / up) | Shows |
| --- | --- | --- |
| A | 225 / 35, the house angle | nozzle, three-quarter view |
| B | 195 / 25 | nozzle, near head-on |
| C | 45 / 35 | intake fan side, the side Keen's icons show |

| Block (SubtypeId) | Icon file Keen uses | Renders |
| --- | --- | --- |
| `LargeBlockLargeAtmosphericThrust` | `AtmosphericThrusterLargeLarge.dds` | `AtmosphericThrusterLargeLarge_A/B/C.png` |
| `LargeBlockSmallAtmosphericThrust` | `AtmosphericThrusterSmall.dds` | `AtmosphericThrusterSmall_A/B/C.png` |
| `SmallBlockLargeAtmosphericThrust` | `SmallAtmosphericThrusterLargeLarge.dds` | `SmallAtmosphericThrusterLargeLarge_A/B/C.png` |
| `SmallBlockSmallAtmosphericThrust` | `SmallAtmosphericThrusterSmall.dds` | `SmallAtmosphericThrusterSmall_A/B/C.png` |

`keen/` holds Keen's current icons (game build with Warfare III), decoded with texconv. The renders are 128 px PNG, edges premultiplied, the model filling 75% of the frame, grey paint, as the GVK_Weapons icons.

## How they were made

Blender 5.3 in the background, Icon Studio's look, from the repo root, with `$w` holding one folder per block:

```powershell
python tools\models\mwm_mesh.py "<Content>\Models\Cubes\Large\AtmosphericThrusterLarge.mwm" "$w\AtmosphericThrusterLarge.json"
python tools\models\mwm_mesh.py "<Content>\Models\Cubes\Large\AtmosphericThrusterLargePropeller.mwm" "$w\AtmosphericThrusterLargePropeller.json"
$env:MAIN = 'AtmosphericThrusterLarge'
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --python tools\models\build_render.py -- $w "$w\render.png" 0 225 35 512
python tools\models\frame_icon.py "$w\render.png" "$w\render.png" "$w\icon.png" 0.75
```

The other three blocks use `Large\AtmosphericThrusterSmall`, `Small\AtmosphericThrusterLarge` and `Small\AtmosphericThrusterSmall`, each with its `...Propeller` subpart. The nozzle is the model's -Z end (the `thruster_flame_*` dummy); the propeller sits on the +Z intake.

These were rendered in Blender, not Icon Studio, so the camera angles could be set exactly. If the owner prefers Icon Studio's own render, the chosen angle can be set as a `cam_rot` entry in its override file.
