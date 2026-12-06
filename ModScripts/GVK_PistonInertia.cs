using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace GVK_PistonInertia
{
    // Server only (GVK-Settings#774, replaces DePatch's PistonInertiaTensor). Every piston keeps "Share Inertia Tensor"
    // on: it is switched on when the piston appears, and a sweep every 10 s over the script's own piston list switches
    // it back on if a player turned it off. The property exists only in Experimental Mode, which the server always
    // runs in; without it the script does nothing.
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class Session : MySessionComponentBase
    {
        private const string PROPERTY = "ShareInertiaTensor";
        private const int SWEEP_EVERY = 600;   // ticks, 10 s

        private bool isServer, unsupported;
        private int tick;
        private ITerminalProperty<bool> shareProperty;   // one control serves every piston
        private readonly HashSet<IMyCubeGrid> grids = new HashSet<IMyCubeGrid>();
        private readonly HashSet<IMyPistonBase> pistons = new HashSet<IMyPistonBase>();

        public override void LoadData()
        {
            isServer = MyAPIGateway.Session.IsServer;
            if (!isServer) return;
            MyAPIGateway.Entities.OnEntityAdd += EntityAdd;
        }

        public override void BeforeStart()
        {
            if (!isServer) return;
            var entities = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(entities);
            foreach (var e in entities) EntityAdd(e);
        }

        public override void UpdateAfterSimulation()
        {
            if (!isServer || unsupported || ++tick % SWEEP_EVERY != 0) return;
            foreach (var piston in pistons) ShareOn(piston);
        }

        private void ShareOn(IMyPistonBase piston)
        {
            if (shareProperty == null)
            {
                shareProperty = piston.GetProperty(PROPERTY) as ITerminalProperty<bool>;
                if (shareProperty == null) { unsupported = true; return; }
            }
            if (!shareProperty.GetValue(piston)) shareProperty.SetValue(piston, true);
        }

        private void EntityAdd(IMyEntity entity)
        {
            var grid = entity as IMyCubeGrid;
            if (grid == null || grid.Physics == null || ((MyCubeGrid)grid).IsPreview || !grids.Add(grid)) return;
            grid.OnBlockAdded += BlockAdded;
            grid.OnClose += GridClosed;
            foreach (var block in ((MyCubeGrid)grid).GetFatBlocks()) Watch(block as IMyPistonBase);
        }

        private void GridClosed(IMyEntity entity)
        {
            var grid = entity as IMyCubeGrid;
            if (grid == null) return;
            grid.OnBlockAdded -= BlockAdded;
            grid.OnClose -= GridClosed;
            grids.Remove(grid);
        }

        private void BlockAdded(IMySlimBlock slim)
        {
            Watch(slim.FatBlock as IMyPistonBase);
        }

        // A piston moved by a merge or a split is already in the list, so each one is added once.
        private void Watch(IMyPistonBase piston)
        {
            if (piston == null || !pistons.Add(piston)) return;
            piston.OnClose += PistonClosed;
            if (!unsupported) ShareOn(piston);
        }

        private void PistonClosed(IMyEntity entity)
        {
            var piston = entity as IMyPistonBase;
            if (piston == null) return;
            piston.OnClose -= PistonClosed;
            pistons.Remove(piston);
        }

        protected override void UnloadData()
        {
            if (!isServer) return;
            MyAPIGateway.Entities.OnEntityAdd -= EntityAdd;
            foreach (var piston in new List<IMyPistonBase>(pistons)) PistonClosed(piston);
            foreach (var grid in new List<IMyCubeGrid>(grids)) GridClosed(grid);
        }
    }
}
