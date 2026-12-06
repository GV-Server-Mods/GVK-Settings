using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;

namespace GVK_BeaconWarning
{
    // Client only (GVK-Settings#774, replaces DePatch's BeaconAlert). When the player takes a cockpit, warns if the
    // cockpit's own grid (not its subgrids, like the Essentials cleanup and Ship Core) has no beacon the cleanup keeps,
    // or still has a default name. tools/check_beacon_list.py fails when BEACONS and SCRAP_BEACONS drift from the
    // cleanup's `!cleanup delete nosubtype ...` list in gvk-server-config.
    // Do not ship while DePatch's BeaconAlert is on: players would get both warnings.
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class Session : MySessionComponentBase
    {
        // The cleanup's beacon list without the two Scrap beacons.
        private static readonly string[] BEACONS =
        {
            "LargeBlockBeacon", "SmallBlockBeacon", "DisposableNpcBeaconLarge", "DisposableNpcBeaconSmall",
            "LargeBlockBeacon_SupportCore", "LargeBlockBeacon_NPC", "SmallBlockBeacon_NPC", "LargeBlockBeacon_MediumCore",
            "LargeBlockBeacon_HeavyCore", "LargeBlockBeacon_Pipeline", "LargeBlockBeacon_Fortress",
            "LargeBlockBeacon_ShieldCore", "SmallBlockBeacon_NPCNoConceal", "LargeBlockBeacon_NPCNoConceal"
        };

        // On the cleanup's list too, but a grid whose only beacon is one of these gets its own message.
        private static readonly string[] SCRAP_BEACONS = { "LargeBlockBeacon_Scrap", "SmallBlockBeacon_Scrap" };

        private static readonly string[] DEFAULT_NAMES = { "Small Grid", "Large Grid", "Static Grid", "KLASSPOD" };

        private const string HEADER = "WARNING, Please fix the following:";
        private const string NO_BEACON = "Grid does not have a beacon. Build one to avoid cleanup deletion.";
        private const string SCRAP_ONLY = "Your Scrap beacon is removed at the next cleanup. Build a beacon to keep this grid.";
        private const string DEFAULT_NAME = "Name your grid in the Control Panel Info Tab. It cannot have \"Grid\" or \"KLASSPOD\" in the name.";
        private const int SHOW_MS = 10000;

        private readonly HashSet<string> counted = new HashSet<string>(BEACONS);
        private readonly HashSet<string> scrap = new HashSet<string>(SCRAP_BEACONS);
        private IMyEntityController controller;

        public override void BeforeStart()
        {
            if (MyAPIGateway.Utilities.IsDedicated) return;
            var player = MyAPIGateway.Session.Player;
            if (player == null || player.Controller == null) return;
            controller = player.Controller;
            controller.ControlledEntityChanged += ControlledChanged;
        }

        private void ControlledChanged(VRage.Game.ModAPI.Interfaces.IMyControllableEntity previous, VRage.Game.ModAPI.Interfaces.IMyControllableEntity current)
        {
            var cockpit = current as IMyCockpit;
            if (cockpit == null || cockpit.CubeGrid == null) return;
            bool hasBeacon = false, hasScrap = false;
            foreach (var block in ((MyCubeGrid)cockpit.CubeGrid).GetFatBlocks())
            {
                var beacon = block as IMyBeacon;
                if (beacon == null) continue;
                var subtype = beacon.BlockDefinition.SubtypeName;
                if (counted.Contains(subtype)) { hasBeacon = true; break; }
                if (scrap.Contains(subtype)) hasScrap = true;
            }
            bool badName = HasDefaultName(cockpit.CubeGrid.DisplayName);
            if (hasBeacon && !badName) return;
            Show(HEADER, MyFontEnum.Red);
            if (!hasBeacon) Show(hasScrap ? SCRAP_ONLY : NO_BEACON, MyFontEnum.White);
            if (badName) Show(DEFAULT_NAME, MyFontEnum.White);
        }

        private static bool HasDefaultName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var part in DEFAULT_NAMES)
                if (name.Contains(part)) return true;
            return false;
        }

        private static void Show(string text, string font)
        {
            MyAPIGateway.Utilities.ShowNotification(text, SHOW_MS, font);
        }

        protected override void UnloadData()
        {
            if (controller != null) controller.ControlledEntityChanged -= ControlledChanged;
        }
    }
}
