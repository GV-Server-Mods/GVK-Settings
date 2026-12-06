using Sandbox.Definitions;
using VRage.Game.Components;

namespace GVK_CameraRaycastCap
{
    // Caps every camera's raycast range at 15 km (GVK-Settings#774, replaces DePatch's RaycastLimit). A camera reads its
    // definition's limit on every raycast, so changing the definitions covers every camera, vanilla and mod, with no work
    // after load. Definitions are per machine, so this runs on the server and on every client.
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class Session : MySessionComponentBase
    {
        private const double LIMIT = 15000;   // metres; -1 in a definition means unlimited

        public override void LoadData()
        {
            foreach (var def in MyDefinitionManager.Static.GetDefinitionsOfType<MyCameraBlockDefinition>())
                if (def.RaycastDistanceLimit < 0 || def.RaycastDistanceLimit > LIMIT) def.RaycastDistanceLimit = LIMIT;
        }
    }
}
