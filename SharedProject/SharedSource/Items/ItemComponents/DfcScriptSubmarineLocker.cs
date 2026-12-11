using Barotrauma.LuaCs.Events;
using HarmonyLib;

namespace DSSIFactionCraft.Items.Components;

internal class DfcScriptSubmarineLocker : ItemComponent
{
    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart()
        {
            PatchSubmarineBodyUpdate.LockX.Clear();
            PatchSubmarineBodyUpdate.LockY.Clear();
            submarineLockerScripts.RemoveAll(script => script.item.Removed);
            if (submarineLockerScripts.Count == 0) { return; }

            foreach (DfcScriptSubmarineLocker script in submarineLockerScripts)
            {
                if (script.item.Submarine?.SubBody is not SubmarineBody subBody) { continue; }
                if (script.LockX) { PatchSubmarineBodyUpdate.LockX.Add(subBody); }
                if (script.LockY) { PatchSubmarineBodyUpdate.LockY.Add(subBody); }
            }
        }
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool LockX { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool LockY { get; set; }

    private static readonly List<DfcScriptSubmarineLocker> submarineLockerScripts = [];

    static DfcScriptSubmarineLocker()
    {
        if (IsMultiplayerClient) { return; }

        submarineLockerScripts = [];
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    public DfcScriptSubmarineLocker(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = false;
        if (IsMultiplayerClient) { return; }
        submarineLockerScripts.Add(this);
    }
}

[HarmonyPatch(typeof(SubmarineBody), nameof(SubmarineBody.Update))]
internal static class PatchSubmarineBodyUpdate
{
    public static HashSet<SubmarineBody> LockX { get; } = [];
    public static HashSet<SubmarineBody> LockY { get; } = [];

    private static void Prefix(SubmarineBody __instance)
    {
        __instance.Body.LinearVelocity = new Vector2(
            LockX.Contains(__instance) ? 0.0f : __instance.Body.LinearVelocity.X,
            LockY.Contains(__instance) ? 0.0f : __instance.Body.LinearVelocity.Y);
    }
}

[HarmonyPatch(typeof(SubmarineBody), nameof(SubmarineBody.ApplyForce), new[] { typeof(Vector2) })]
internal static class PatchSubmarineBodyApplyForce
{
    private static bool Prefix(SubmarineBody __instance, ref Vector2 force)
    {
        bool lockX = PatchSubmarineBodyUpdate.LockX.Contains(__instance);
        bool lockY = PatchSubmarineBodyUpdate.LockY.Contains(__instance);
        if (!lockX && !lockY) { return true; }

        if (lockX) { force.X = 0.0f; }
        if (lockY) { force.Y = 0.0f; }
        return force != Vector2.Zero;
    }
}
