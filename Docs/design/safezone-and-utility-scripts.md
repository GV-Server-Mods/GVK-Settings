---
title: Safezone, armor and utility scripts
covers:
  - ModScripts/SafeZoneAnimated.cs
  - ModScripts/SafezoneH2.cs
  - ModScripts/GVK_ShieldSlotRelease.cs
  - ModScripts/GVK_ArmorBalance.cs
  - ModScripts/UndergroundMonitor.cs
  - ModScripts/GVK_UnownedPowerOff.cs
  - ModScripts/ToolEnhancer.cs
  - ModScripts/NoMinPrice.cs
  - ModScripts/FixUnknownSignal.cs
  - ModScripts/GVK_PredictionSwitcher.cs
  - ModScripts/GVK_CameraRaycastCap.cs
  - ModScripts/GVK_TimerMinDelay.cs
  - ModScripts/GVK_PistonInertia.cs
  - ModScripts/GVK_BeaconWarning.cs
  - tools/check_beacon_list.py
scripts:
  - ModScripts/SafeZoneAnimated.cs: Safezone generator animation and logic
  - ModScripts/SafezoneH2.cs: Refills jetpack hydrogen inside any enabled safezone
  - ModScripts/GVK_ShieldSlotRelease.cs: Server only: a deleted shield station frees its faction and player shield slots at once
  - ModScripts/GVK_ArmorBalance.cs: Armor deformation and resistance tuning
  - ModScripts/UndergroundMonitor.cs: Switches off blocks buried under the terrain (ToolCore drills exempt)
  - ModScripts/GVK_UnownedPowerOff.cs: Server only: keeps the power of grids owned by nobody switched off
  - ModScripts/ToolEnhancer.cs: Slightly larger ship grinder inventory so they clog less
  - ModScripts/NoMinPrice.cs: Lets custom player store listings go down to a price of 1
  - ModScripts/FixUnknownSignal.cs: Server only: reassigns an unknown signal that picked a real player's ID
  - ModScripts/GVK_PredictionSwitcher.cs: Client only: the integrated Multiplayer Prediction Switcher
  - ModScripts/GVK_CameraRaycastCap.cs: Caps every camera's raycast range at 15 km, on the server and on clients
  - ModScripts/GVK_TimerMinDelay.cs: Server only: a timer's trigger delay never stays below 1 second
  - ModScripts/GVK_PistonInertia.cs: Server only: keeps Share Inertia Tensor on for every piston, with a 10-second sweep
  - ModScripts/GVK_BeaconWarning.cs: Client only: warns when you take a cockpit whose grid has no cleanup-safe beacon or a default name
commands:
  - /toggleprediction: Client only: switch the multiplayer prediction mode
checked: 2026-12-06
---

# Safezone, armor and utility scripts

## Player safezone governors
- **`SafeZoneAnimated.cs`**: Manages visual shield animations and logic for player-built safezone generators (Kamikaze's Siegable Shields). 250m radius, 1W power.
- **`SafezoneH2.cs`**: Refills the jetpack hydrogen of any player inside an enabled safezone bubble (any owner, NPC safezones included). Safezone blocks are tracked as they enter and leave the world, so pasted, hangared and MES-spawned zones work without a restart.
- **`GVK_ShieldSlotRelease.cs`** (server only): Takes the Shield Generators off a grid as it is deleted (admin delete, cleanup, trash removal, Faction Hangar store, which saves the grid first), so Block Restrictions frees their slots under the 2-per-faction and 2-per-player cap. Without it the slots stay used until the next restart, because the game empties a deleted grid's block list before Block Restrictions updates its group counts. It names the two shield subtypes itself, so it changes with the `ShieldGenerators` group in gvk-server-config's `BlockRestrictions.cfg`.

## Utility scripts
- **`UndergroundMonitor.cs`**: Switches off functional blocks buried more than 50 m below the planet surface (wind turbines and solar panels: 5 m), so nobody can hide a production base inside the terrain. ToolCore ship drills are exempt, since underground mining rigs use them.
- **`GVK_UnownedPowerOff.cs`** (server only, GVK-Settings#829): Switches off every power producer (batteries, reactors, engines, solar panels, wind turbines) on a mechanical group that no one owns, and switches each one off again if someone turns it on or builds a new one. A group is unowned when no working block on any of its grids has an owner, as Ship Core judges a grid with no core, since Ship Core applies no class rules to such a group. Unfinished and broken blocks don't count, so a new build is unowned until its first owned block works. Authorship isn't used: a grid set to Nobody keeps its author, so the rule would never apply. Once the group has an owner, everything the script switched off comes back on, also after merging onto an owned grid; power that was already off stays off (GVK-Settings#956). The script forgets what it switched off at a restart, so a grid claimed after one has to be switched on by hand. It only reacts to ownership, block and group changes, and waits 3 seconds after a grid appears so MES spawns and pastes can set their owner first. Nothing else is switched off, so merge blocks stay merged and rotors keep their hold. `BlockRestrictions_GVK.sbc` removes player cores and safe zones from unowned grids alongside it.
- **`ToolEnhancer.cs`**: Gives ship grinders a slightly larger inventory (cube dimensions multiplier 0.6, Keen default 0.5) so they clog less.
- **`NoMinPrice.cs`**: Lets custom player store listings go down to a minimum price of 1. The listing and transaction fees can't be set from the mod API; they live in `SessionComponents_Economy.sbc`.
- **`FixUnknownSignal.cs`** (server only): Reassigns the owner of an unknown signal if it ever picks a real player's entity ID.
- **`GVK_PredictionSwitcher.cs`** (client only): The integrated Multiplayer Prediction Switcher (original mod by Invalid, Workshop 3032417765), with a `/toggleprediction` chat command.

## DePatch replacements (GVK-Settings#774)
These four scripts replace the DePatch Torch plugin's features that GVK keeps. Each is event-driven, with no per-frame work.
- **`GVK_CameraRaycastCap.cs`** (server and clients): At world load, sets `RaycastDistanceLimit` to 15,000 m on every camera block definition (vanilla and mod) whose limit is unlimited (-1) or higher. A camera reads its definition's limit on every raycast, so this covers every camera. Definitions are per machine, so it runs on both sides.
- **`GVK_TimerMinDelay.cs`** (server only): Puts a timer's trigger delay back to 1 s whenever it is set lower, from a programmable block, another mod or the slider. It hooks each timer's `PropertiesChanged`, which the game raises when a delay is set, so the fix lands before a countdown starts. Timers that appear after load (pastes, splits, merges, new builds) are hooked as their blocks are added.
- **`GVK_PistonInertia.cs`** (server only): Turns the piston's `ShareInertiaTensor` property on when a piston is added, and every 10 seconds sweeps its own piston list and turns it back on for any piston a player switched off. The property exists only in Experimental Mode, which the server always runs in; without it the script does nothing.
- **`GVK_BeaconWarning.cs`** (client only): When the player takes a cockpit, checks only the cockpit's own grid (not its subgrids, as the Essentials cleanup and Ship Core do). A beacon counts when its subtype is on the cleanup's `!cleanup delete nosubtype ...` list in gvk-server-config (`Instance/Essentials.cfg`), except the two Scrap beacons. With none, it shows a red "WARNING, Please fix the following:" line and "Grid does not have a beacon. Build one to avoid cleanup deletion."; with Scrap beacons only, "Your Scrap beacon is removed at the next cleanup. Build a beacon to keep this grid." instead of the second line. A grid name containing "Small Grid", "Large Grid", "Static Grid" or "KLASSPOD" gets the name line. Each shows for 10 seconds. `tools/check_beacon_list.py` fails when the script's two beacon arrays differ from the cleanup's list; `python -m unittest discover -s tools` runs its tests. **Do not ship while DePatch's `BeaconAlert` is on**: players would get both warnings.

## Armor rebalancing
- **`GVK_ArmorBalance.cs`**: Dynamic armor deformation and resistance adjustments to balance rover-on-rover combat and missile impacts. It also retunes player thrusters at load: hydrogen thrust fades from full at air density 0.25 to none at 0, and flat atmospherics plus small-grid regular and sci-fi atmospherics share one profile, full at 0.75 to none at 0.25 (hovers and NPC thrusters are skipped). The six GVK admin blockers (`GVK_Blocker_<size>`) are skipped entirely, so they keep their unbreakable SBC values (since 2026-11-23).
