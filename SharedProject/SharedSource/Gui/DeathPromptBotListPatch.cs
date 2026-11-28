#if CLIENT
using HarmonyLib;

namespace DSSIFactionCraft.Gui;

[HarmonyPatch(typeof(DeathPrompt), nameof(DeathPrompt.GetAvailableBots))]
internal static class DeathPromptBotListPatch
{
    private static void Postfix(ref IEnumerable<CharacterInfo> __result)
    {
        if (GameMain.GameSession is not { } gameSession) { return; }
        if (gameSession.GameMode is null or PvPMode) { return; }
        if (TabMenuCrewListPatch.IsObserver) { return; }

        CharacterTeamType myTeam = TabMenuCrewListPatch.MyTeam;
        __result = __result.Where(info => info.TeamID == myTeam);
    }
}
#endif
