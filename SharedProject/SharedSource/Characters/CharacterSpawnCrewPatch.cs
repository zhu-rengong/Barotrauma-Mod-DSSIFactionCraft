#if CLIENT
using HarmonyLib;

namespace DSSIFactionCraft.Characters;

[HarmonyPatch(typeof(Character), nameof(Character.ReadSpawnData))]
internal static class CharacterSpawnCrewPatch
{
    private static void Postfix(Character __result)
    {
        if (__result is not { IsHuman: true, Removed: false } character) { return; }
        if (character.TeamID != CharacterTeamType.Team2) { return; }
        if (GameMain.GameSession is not { GameMode: not PvPMode, CrewManager: { } crewManager }) { return; }
        if (character.Info is not { } info) { return; }

        CharacterInfo? duplicate = crewManager.GetCharacterInfos(includeReserveBench: true).FirstOrDefault(crewInfo => crewInfo.ID == info.ID);
        crewManager.RemoveCharacterInfo(duplicate);
        if (character.IsDead)
        {
            crewManager.AddCharacterInfo(info);
        }
        else
        {
            crewManager.AddCharacter(character);
        }
    }
}
#endif
