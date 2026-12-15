using Sandbox.Definitions;
using VRage.Game.Components;

namespace GVK.HideModTabs
{
    // Hides other mods' G menu tabs whose blocks are listed in the GVK tabs (Docs/design/g-menu.md).
    // Tabs with one Name merge and the first loaded keeps its flags, so this can't be done in data.
    // It also takes Kharak Arsenal's entries for blocks that GVK_Weapons puts in a variant group out of the vanilla tabs: a tab
    // draws every listed block as its own icon, so the Sentinel would sit beside its Gatlings group (Docs/design/g-menu.md).
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class GVK_HideModTabs : MySessionComponentBase
    {
        static readonly string[] Hidden = { "AutoMcD_Astronautical", "Spawn_Point_IR", "Blockers", "GV_", "XLBlocks" };

        // Tab ItemIds of blocks that live in a GVK variant group (hub GVK-Settings#869)
        static readonly string[] Grouped = { "LargeMissileTurret/KharakArsenal_SentinelTurret" };

        public override void LoadData()
        {
            var categories = MyDefinitionManager.Static.GetCategories();
            foreach (var name in Hidden)
            {
                MyGuiBlockCategoryDefinition category;
                if (categories.TryGetValue(name, out category))
                    category.IsBlockCategory = false;
            }

            foreach (var category in categories.Values)
                foreach (var id in Grouped)
                    category.ItemIds.Remove(id);
        }
    }
}
