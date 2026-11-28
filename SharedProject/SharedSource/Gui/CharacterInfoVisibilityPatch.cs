#if CLIENT
using HarmonyLib;

namespace DSSIFactionCraft.Gui;

[HarmonyPatch(typeof(CharacterInfo), nameof(CharacterInfo.DrawJobIcon))]
internal static class CharacterInfoDrawJobIconPatch
{
    private static bool Prefix(CharacterInfo __instance)
        => !TabMenuCrewListPatch.ShouldHideDetails(__instance.TeamID);
}

[HarmonyPatch(typeof(CharacterInfo), nameof(CharacterInfo.DrawInfoFrameCharacterIcon))]
internal static class CharacterInfoDrawPortraitPatch
{
    private static bool Prefix(CharacterInfo __instance)
        => !TabMenuCrewListPatch.ShouldHideDetails(__instance.TeamID);
}

[HarmonyPatch(typeof(CharacterInfo), nameof(CharacterInfo.CreateInfoFrame))]
internal static class CharacterInfoCreateInfoFramePatch
{
    private static void Postfix(CharacterInfo __instance, GUIComponent __result)
    {
        if (!TabMenuCrewListPatch.ShouldHideDetails(__instance.TeamID)) { return; }
        if (__result is not GUILayoutGroup paddedFrame) { return; }

        if (paddedFrame.Children.ElementAtOrDefault(0) is GUILayoutGroup headerArea)
        {
            if (headerArea.Children.ElementAtOrDefault(0) is GUIComponent portrait)
            {
                portrait.Visible = false;
            }

            if (headerArea.Children.ElementAtOrDefault(1) is GUILayoutGroup headerTextArea)
            {
                if (headerTextArea.Children.ElementAtOrDefault(0) is GUITextBlock nameBlock)
                {
                    nameBlock.TextColor = GUIStyle.TextColorNormal;
                }

                if (__instance.Job is not null && headerTextArea.Children.ElementAtOrDefault(1) is GUITextBlock jobBlock)
                {
                    jobBlock.Visible = false;
                }
            }
        }

        if (__instance.Character is not { IsDead: true } && paddedFrame.Children.ElementAtOrDefault(1) is GUIComponent skillsArea)
        {
            skillsArea.Visible = false;
        }

        paddedFrame.Recalculate();
    }
}
#endif
