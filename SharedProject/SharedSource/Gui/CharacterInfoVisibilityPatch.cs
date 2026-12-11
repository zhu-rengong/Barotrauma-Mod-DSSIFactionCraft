#if CLIENT
using HarmonyLib;

namespace DSSIFactionCraft.Gui;

[HarmonyPatch(typeof(CharacterInfo), nameof(CharacterInfo.DrawJobIcon))]
internal static class CharacterInfoDrawJobIconPatch
{
    private static bool Prefix(CharacterInfo __instance)
        => !TabMenuCrewListPatch.ShouldHideDetails(__instance.TeamID);
}
#endif
