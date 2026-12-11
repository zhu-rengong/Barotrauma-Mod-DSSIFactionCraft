#if CLIENT
using HarmonyLib;

namespace DSSIFactionCraft.Gui;

internal static class CrewListRefreshPatch
{
    private static bool dirty;
    private static Character? trackedControlled;
    private static CharacterTeamType trackedTeam;
    private static bool trackedObserver;

    internal static void MarkDirty()
    {
        if (GameSession.TabMenuInstance is null) { return; }
        dirty = true;
    }

    internal static void ResetTracking()
    {
        trackedControlled = Character.Controlled;
        trackedTeam = TabMenuCrewListPatch.MyTeam;
        trackedObserver = TabMenuCrewListPatch.IsObserver;
        dirty = false;
    }

    private static void RebuildIfNeeded(TabMenu tabMenu)
    {
        Character? controlled = Character.Controlled;
        CharacterTeamType team = TabMenuCrewListPatch.MyTeam;
        bool observer = TabMenuCrewListPatch.IsObserver;
        if (controlled != trackedControlled || team != trackedTeam || observer != trackedObserver)
        {
            trackedControlled = controlled;
            trackedTeam = team;
            trackedObserver = observer;
            dirty = true;
        }

        if (!dirty) { return; }
        dirty = false;
        if (TabMenu.SelectedTab != TabMenu.InfoFrameTab.Crew) { return; }
        if (GameSession.TabMenuInstance != tabMenu) { return; }
        if (tabMenu.infoFrameHolder is null) { return; }

        tabMenu.infoFrameHolder.ClearChildren();
        tabMenu.CreateCrewListFrame(tabMenu.infoFrameHolder);
        tabMenu.infoFrameHolder.RectTransform.AbsoluteOffset = Point.Zero;
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.Update))]
    private static class PatchTabMenuUpdate
    {
        private static void Prefix(TabMenu __instance) => RebuildIfNeeded(__instance);
    }

    [HarmonyPatch(typeof(CrewManager), nameof(CrewManager.AddCharacter))]
    private static class PatchCrewManagerAddCharacter
    {
        private static void Postfix() => MarkDirty();
    }

    [HarmonyPatch(typeof(CrewManager), nameof(CrewManager.AddCharacterInfo))]
    private static class PatchCrewManagerAddCharacterInfo
    {
        private static void Postfix() => MarkDirty();
    }

    [HarmonyPatch(typeof(CrewManager), nameof(CrewManager.RemoveCharacter))]
    private static class PatchCrewManagerRemoveCharacter
    {
        private static void Postfix() => MarkDirty();
    }
}
#endif
