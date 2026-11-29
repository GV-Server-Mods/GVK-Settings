using System;
using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace GVK_UnownedPowerOff
{
    // Keeps the power producers of unowned grids switched off (GVK-Settings#829). A mechanical group is unowned when no
    // block on any of its grids has an owner, the way Block Restrictions and Ship Core judge it. Once someone owns it
    // again it is left alone, so the new owner can switch its power back on.
    // Event-driven: grids are re-judged only after an ownership, block or group change, and after a short delay so
    // spawners and pastes can set their owner first.
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class Session : MySessionComponentBase
    {
        private const int CHECK_EVERY = 60;     // ticks between passes over the pending grids
        private const int ADDED_DELAY = 180;    // a new grid waits 3 s for MES, pastes and splits to set its owner
        private const int CHANGED_DELAY = 30;

        private bool isServer, groupsHooked;
        private int tick;
        private readonly HashSet<IMyCubeGrid> grids = new HashSet<IMyCubeGrid>();
        private readonly HashSet<IMyGridGroupData> groups = new HashSet<IMyGridGroupData>();
        private readonly Dictionary<IMyCubeGrid, int> pending = new Dictionary<IMyCubeGrid, int>();
        private readonly Dictionary<IMyCubeGrid, List<IMyPowerProducer>> watched = new Dictionary<IMyCubeGrid, List<IMyPowerProducer>>();
        private readonly List<IMyCubeGrid> due = new List<IMyCubeGrid>();
        private readonly List<IMyCubeGrid> groupGrids = new List<IMyCubeGrid>();
        private readonly HashSet<IMyCubeGrid> judged = new HashSet<IMyCubeGrid>();

        public override void LoadData()
        {
            isServer = MyAPIGateway.Session.IsServer;
            if (!isServer) return;
            MyAPIGateway.Entities.OnEntityAdd += EntityAdd;
        }

        public override void BeforeStart()
        {
            if (!isServer) return;
            // Not in LoadData: the game's grid groups are created by another session component, which may load after
            // this one (a Torch server threw a NullReferenceException here, 2026-11-29).
            MyAPIGateway.GridGroups.OnGridGroupCreated += GroupCreated;
            groupsHooked = true;
            var entities = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(entities);
            foreach (var e in entities) EntityAdd(e);
            var existing = new List<IMyGridGroupData>();
            MyAPIGateway.GridGroups.GetGridGroups(GridLinkTypeEnum.Mechanical, existing);
            foreach (var g in existing) GroupCreated(g);
        }

        public override void UpdateAfterSimulation()
        {
            if (!isServer || ++tick % CHECK_EVERY != 0 || pending.Count == 0) return;
            due.Clear();
            foreach (var p in pending)
                if (p.Value <= tick) due.Add(p.Key);
            judged.Clear();
            foreach (var grid in due)
            {
                pending.Remove(grid);
                if (!judged.Contains(grid) && grids.Contains(grid)) Judge(grid);
            }
        }

        private void Judge(IMyCubeGrid grid)
        {
            groupGrids.Clear();
            MyAPIGateway.GridGroups.GetGroup(grid, GridLinkTypeEnum.Mechanical, groupGrids);
            if (groupGrids.Count == 0) groupGrids.Add(grid);
            bool unowned = true;
            foreach (var g in groupGrids)
            {
                judged.Add(g);
                if (g.BigOwners.Count > 0) unowned = false;
            }
            foreach (var g in groupGrids)
            {
                if (!grids.Contains(g)) continue;
                if (unowned) Watch(g);
                else Unwatch(g);
            }
        }

        private void Watch(IMyCubeGrid grid)
        {
            if (watched.ContainsKey(grid)) return;
            var producers = new List<IMyPowerProducer>();
            watched[grid] = producers;
            foreach (var block in ((MyCubeGrid)grid).GetFatBlocks())
            {
                var p = block as IMyPowerProducer;
                if (p != null) AddProducer(producers, p);
            }
        }

        private void Unwatch(IMyCubeGrid grid)
        {
            List<IMyPowerProducer> producers;
            if (!watched.TryGetValue(grid, out producers)) return;
            foreach (var p in producers) p.EnabledChanged -= ProducerEnabledChanged;
            watched.Remove(grid);
        }

        private void AddProducer(List<IMyPowerProducer> producers, IMyPowerProducer p)
        {
            producers.Add(p);
            p.EnabledChanged += ProducerEnabledChanged;
            if (p.Enabled) p.Enabled = false;
        }

        private void ProducerEnabledChanged(IMyTerminalBlock block)
        {
            var p = block as IMyPowerProducer;
            if (p != null && p.Enabled && !p.MarkedForClose && watched.ContainsKey(p.CubeGrid)) p.Enabled = false;
        }

        private void MarkPending(IMyCubeGrid grid, int delay)
        {
            int at = tick + delay;
            int current;
            if (!pending.TryGetValue(grid, out current) || current > at) pending[grid] = at;
        }

        private void EntityAdd(IMyEntity entity)
        {
            var grid = entity as IMyCubeGrid;
            if (grid == null || grid.Physics == null || ((MyCubeGrid)grid).IsPreview || !grids.Add(grid)) return;
            grid.OnBlockOwnershipChanged += OwnershipChanged;
            grid.OnBlockAdded += BlockAdded;
            grid.OnClose += GridClosed;
            MarkPending(grid, ADDED_DELAY);
        }

        private void GridClosed(IMyEntity entity)
        {
            var grid = entity as IMyCubeGrid;
            if (grid == null) return;
            grid.OnBlockOwnershipChanged -= OwnershipChanged;
            grid.OnBlockAdded -= BlockAdded;
            grid.OnClose -= GridClosed;
            Unwatch(grid);
            grids.Remove(grid);
            pending.Remove(grid);
        }

        private void OwnershipChanged(IMyCubeGrid grid)
        {
            MarkPending(grid, CHANGED_DELAY);
        }

        private void BlockAdded(IMySlimBlock slim)
        {
            List<IMyPowerProducer> producers;
            var p = slim.FatBlock as IMyPowerProducer;
            if (p != null && watched.TryGetValue(slim.CubeGrid, out producers)) AddProducer(producers, p);
            // A built or welded block can carry an owner, which BigOwners counts once it's functional.
            if (slim.FatBlock is IMyTerminalBlock) MarkPending(slim.CubeGrid, CHANGED_DELAY);
        }

        private void GroupCreated(IMyGridGroupData group)
        {
            if (group.LinkType != GridLinkTypeEnum.Mechanical || !groups.Add(group)) return;
            group.OnGridAdded += GroupChanged;
            group.OnGridRemoved += GroupChanged;
            group.OnReleased += GroupReleased;
        }

        private void GroupChanged(IMyGridGroupData group, IMyCubeGrid grid, IMyGridGroupData other)
        {
            if (grids.Contains(grid)) MarkPending(grid, CHANGED_DELAY);
        }

        private void GroupReleased(IMyGridGroupData group)
        {
            group.OnGridAdded -= GroupChanged;
            group.OnGridRemoved -= GroupChanged;
            group.OnReleased -= GroupReleased;
            groups.Remove(group);
        }

        protected override void UnloadData()
        {
            if (!isServer) return;
            MyAPIGateway.Entities.OnEntityAdd -= EntityAdd;
            // The game may unload its grid groups first; they drop every handler then, and removing one would throw.
            if (groupsHooked)
                try { MyAPIGateway.GridGroups.OnGridGroupCreated -= GroupCreated; } catch (NullReferenceException) { }
            foreach (var g in new List<IMyGridGroupData>(groups)) GroupReleased(g);
            foreach (var grid in new List<IMyCubeGrid>(grids)) GridClosed(grid);
        }
    }
}
