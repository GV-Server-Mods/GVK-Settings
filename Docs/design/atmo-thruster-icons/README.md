# Vanilla atmospheric thruster icons (hub #766)

Review sheet for new full-colour icons of the four regular vanilla atmospheric thrusters. Nothing in the mod points at them yet: the owner picks an angle first (hub #766 step 6).

`contact-sheet.png` shows Keen's current icon (column 1) next to three renders per block:

| Column | Camera (around / up) | Shows |
| --- | --- | --- |
| A | 225 / 35, the house angle | nozzle, three-quarter view |
| B | 195 / 25 | nozzle, near head-on |
| C | 45 / 35 | intake fan side, the side Keen's icons show |
| K (`_K.png`) | 205 / 20 | nozzle, Keen's exact thruster camera (added after the owner chose B) |

| Block (SubtypeId) | Icon file Keen uses | Renders |
| --- | --- | --- |
| `LargeBlockLargeAtmosphericThrust` | `AtmosphericThrusterLargeLarge.dds` | `AtmosphericThrusterLargeLarge_A/B/C/K.png` |
| `LargeBlockSmallAtmosphericThrust` | `AtmosphericThrusterSmall.dds` | `AtmosphericThrusterSmall_A/B/C/K.png` |
| `SmallBlockLargeAtmosphericThrust` | `SmallAtmosphericThrusterLargeLarge.dds` | `SmallAtmosphericThrusterLargeLarge_A/B/C/K.png` |
| `SmallBlockSmallAtmosphericThrust` | `SmallAtmosphericThrusterSmall.dds` | `SmallAtmosphericThrusterSmall_A/B/C/K.png` |

`keen/` holds Keen's current icons (game build with Warfare III), decoded with texconv. The renders are 128 px PNG, edges premultiplied, the model filling 75% of the frame, grey paint, as the GVK_Weapons icons.

## Does B match Keen's other thrusters?

`thruster-orientation-sheet.png` puts B beside Keen's ion and hydrogen icons. Keen's Icon Studio override file gives every thruster the same camera, 155 around and 20 up, and the ion and hydrogen nozzles face the viewer at the lower left. Rendering Keen's hydrogen thruster at 205/20 here (this tool's angle is 360 minus Keen's) reproduces Keen's icon, so K is Keen's camera. B is 10 degrees nearer the nozzle axis and 5 degrees higher, so its nozzle points more at the viewer and less to the left. The opening is about as wide (0.875 of its height against Keen's 0.85), but the thrusters do not line up as a set; K does.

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
