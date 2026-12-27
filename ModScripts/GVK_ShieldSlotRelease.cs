using System.Collections.Generic;
using Sandbox.ModAPI;
using SpaceEngineers.Game.ModAPI;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace GVK_ShieldSlotRelease
{
    /// <summary>
    /// Takes the shields off a grid that is being deleted, so Block Restrictions frees their faction and player slots.
    /// The game empties a deleted grid's block list before Block Restrictions updates its group counts (2053202808),
    /// so without this the slots stay used until a restart.
    /// </summary>
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class Session : MySessionComponentBase
    {
        private readonly List<IMySlimBlock> shields = new List<IMySlimBlock>();
        private bool unloading;

        public override void BeforeStart()
        {
            if (!MyAPIGateway.Session.IsServer) return;
            MyAPIGateway.Entities.OnEntityAdd += EntityAdd;
            var entities = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(entities);
            foreach (var e in entities) EntityAdd(e);
        }

        protected override void UnloadData()
        {
            unloading = true; // the world closes its grids after this; they must keep their blocks
            MyAPIGateway.Entities.OnEntityAdd -= EntityAdd;
        }

        private void EntityAdd(IMyEntity entity)
        {
            var grid = entity as IMyCubeGrid;
            if (grid == null) return;
            grid.OnMarkForClose -= Closing;
            grid.OnMarkForClose += Closing;
        }

        private void Closing(IMyEntity entity)
        {
            var grid = (IMyCubeGrid)entity;
            grid.OnMarkForClose -= Closing;
            if (unloading || grid.Physics == null) return; // no physics: projections and previews, never counted
            shields.Clear();
            grid.GetBlocks(shields, IsCappedShield);
            foreach (var shield in shields) grid.RemoveBlock(shield, true);
        }

        private static bool IsCappedShield(IMySlimBlock block)
        {
            // Must match the ShieldGenerators group in gvk-server-config's BlockRestrictions.cfg.
            var subtype = block.BlockDefinition.Id.SubtypeName;
            return block.FatBlock is IMySafeZoneBlock && (subtype == "SafeZoneBlock" || subtype == "SafeZoneBlockReskin");
        }
    }
}
