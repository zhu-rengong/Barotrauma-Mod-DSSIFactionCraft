#if CLIENT
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace DSSIFactionCraft.Gui;

internal static class TabMenuCrewListPatch
{
    private const string TargetMethodName = "CreateCrewListFrame";

    public static void Apply(IHarmonyProvider harmonyProvider)
    {
        MethodInfo? target = AccessTools.Method(typeof(TabMenu), TargetMethodName);
        MethodInfo? transpiler = AccessTools.Method(typeof(TabMenuCrewListPatch), nameof(Transpiler));
        if (target is null || transpiler is null)
        {
            DebugConsole.AddWarning($"{nameof(TabMenuCrewListPatch)}: failed to find {nameof(TabMenu)}.{TargetMethodName}.");
            return;
        }

        harmonyProvider.GetHarmony().Patch(target, transpiler: new HarmonyMethod(transpiler));
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = [.. instructions];
        int index = -1, firstPvPModeCheck = -1;
        for (int i = 0; i < codes.Count; i++)
        {
            if (codes[i].opcode != OpCodes.Isinst || codes[i].operand is not Type type || type != typeof(PvPMode)) { continue; }
            if (firstPvPModeCheck < 0) { firstPvPModeCheck = i; }
            if (i > 0 && codes[i - 1].opcode == OpCodes.Ldfld && codes[i - 1].operand is FieldInfo { Name: nameof(GameSession.GameMode) })
            {
                index = i;
                break;
            }
        }

        if (index < 0) { index = firstPvPModeCheck; }
        if (index < 0)
        {
            DebugConsole.AddWarning($"{nameof(TabMenuCrewListPatch)}: failed to find the {nameof(PvPMode)} check in {nameof(TabMenu)}.{TargetMethodName}.");
            return codes;
        }

        codes[index].opcode = OpCodes.Call;
        codes[index].operand = AccessTools.Method(typeof(TabMenuCrewListPatch), nameof(IncludeAllCrewTeams));
        return codes;
    }

    private static object? IncludeAllCrewTeams(object? gameMode)
        => gameMode is PvPMode || HasNonTeam1Crew() ? gameMode : null;

    private static bool HasNonTeam1Crew()
        => GameMain.GameSession?.CrewManager?.GetCharacters() is { } crew
            && crew.Any(static character => character.TeamID != CharacterTeamType.Team1);
}
#endif
