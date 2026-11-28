using Barotrauma.DSSIFactionCraft.Items;
using Barotrauma.DSSIFactionCraft.Networking;
using HarmonyLib;

namespace Barotrauma.DSSIFactionCraft;

public sealed partial class Plugin
{
    internal static DfcRespawnManager? DfcRespawnManager { get; private set; }

    partial void InitProjectSpecific()
        => Subscribe<IEventItemReadPropertyChange>(ItemReadPropertyChangeHandler.Instance);

    [HarmonyPatch(declaringType: typeof(RespawnManager))]
    [HarmonyPatch(methodType: MethodType.Constructor)]
    [HarmonyPatch(argumentTypes: new[] { typeof(NetworkMember), typeof(SubmarineInfo) })]
    private static class RespawnManagerConstructorPatch
    {
        private static void Postfix()
        {
            if (LuaAccessHelper.OverrideRespawnManager is DynValue { Type: DataType.Boolean, Boolean: true })
            {
                DfcRespawnManager = new();
            }
        }
    }

    [HarmonyPatch(typeof(RespawnManager), nameof(RespawnManager.Update))]
    private static class RespawnManagerUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (LuaAccessHelper.Loaded is not { Type: DataType.Table }) { return true; }

            if (LuaAccessHelper.OverrideRespawnManager is DynValue { Type: DataType.Boolean, Boolean: true })
            {
                DfcRespawnManager?.Update();
            }

            return false;
        }
    }
}
