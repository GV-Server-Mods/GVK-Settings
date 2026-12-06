using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using SpaceEngineers.Game.ModAPI;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace GVK_TimerMinDelay
{
    // Server only (GVK-Settings#774, replaces DePatch's TimerMinDelay). A timer's trigger delay never stays below 1 s.
    // Setting a delay raises the timer's PropertiesChanged at once (from a programmable block, another mod or the
    // slider), so the fix lands before a countdown can start. Event-driven: no update loop.
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class Session : MySessionComponentBase
    {
        private const float MIN_DELAY = 1f;   // seconds

        private bool isServer;
        private readonly HashSet<IMyCubeGrid> grids = new HashSet<IMyCubeGrid>();
        private readonly HashSet<IMyTimerBlock> timers = new HashSet<IMyTimerBlock>();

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

        private void EntityAdd(IMyEntity entity)
        {
            var grid = entity as IMyCubeGrid;
            if (grid == null || grid.Physics == null || ((MyCubeGrid)grid).IsPreview || !grids.Add(grid)) return;
            grid.OnBlockAdded += BlockAdded;
            grid.OnClose += GridClosed;
            foreach (var block in ((MyCubeGrid)grid).GetFatBlocks()) Watch(block as IMyTimerBlock);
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
            Watch(slim.FatBlock as IMyTimerBlock);
        }

        // A timer moved by a merge or a split is already watched, so each one is hooked once.
        private void Watch(IMyTimerBlock timer)
        {
            if (timer == null || !timers.Add(timer)) return;
            timer.PropertiesChanged += TimerChanged;
            timer.OnClose += TimerClosed;
            TimerChanged(timer);
        }

        private void TimerChanged(IMyTerminalBlock block)
        {
            var timer = block as IMyTimerBlock;
            if (timer != null && timer.TriggerDelay < MIN_DELAY) timer.TriggerDelay = MIN_DELAY;
        }

        private void TimerClosed(IMyEntity entity)
        {
            var timer = entity as IMyTimerBlock;
            if (timer == null) return;
            timer.PropertiesChanged -= TimerChanged;
            timer.OnClose -= TimerClosed;
            timers.Remove(timer);
        }

        protected override void UnloadData()
        {
            if (!isServer) return;
            MyAPIGateway.Entities.OnEntityAdd -= EntityAdd;
            foreach (var timer in new List<IMyTimerBlock>(timers)) TimerClosed(timer);
            foreach (var grid in new List<IMyCubeGrid>(grids)) GridClosed(grid);
        }
    }
}
