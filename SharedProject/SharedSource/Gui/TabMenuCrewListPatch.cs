#if CLIENT
using HarmonyLib;

namespace DSSIFactionCraft.Gui;

internal static class TabMenuCrewListPatch
{
    internal static CharacterTeamType MyTeam
        => Character.Controlled?.TeamID ?? GameMain.Client?.MyClient?.TeamID ?? CharacterTeamType.None;

    internal static bool IsObserver
    {
        get
        {
            if (GameMain.GameSession is null) { return false; }
            if (GameMain.Client is not { } client) { return Character.Controlled is null; }
            if (client.MyClient is { InGame: false }) { return true; }
            if (GameMain.NetLobbyScreen is { Spectating: true }) { return true; }
            return client.Character is null && Character.Controlled is null && !client.HasSpawned;
        }
    }

    internal static bool ShouldHideDetails(CharacterTeamType teamID)
        => GameMain.GameSession?.GameMode is not PvPMode
            && !IsObserver
            && teamID is CharacterTeamType.Team1 or CharacterTeamType.Team2
            && teamID != MyTeam;

    internal static GUIFrame? GetLastRow(TabMenu tabMenu, int teamIndex)
    {
        if (tabMenu.crewListArray is null || teamIndex < 0 || teamIndex >= tabMenu.crewListArray.Length) { return null; }
        GUIListBox list = tabMenu.crewListArray[teamIndex];
        return list?.Content?.Children.LastOrDefault() as GUIFrame;
    }

    internal static void NeutralizeRowNameColor(GUIFrame row)
    {
        if (row.Children.ElementAtOrDefault(0) is not GUILayoutGroup paddedFrame) { return; }
        if (paddedFrame.Children.ElementAtOrDefault(1) is GUITextBlock nameBlock)
        {
            nameBlock.TextColor = GUIStyle.TextColorNormal;
        }
    }

    internal static Client? FindClient(Character? character)
    {
        if (character is null || GameMain.Client is not { } gameClient) { return null; }

        Client? client = gameClient.PreviouslyConnectedClients.FirstOrDefault(c => c.Character == character)
            ?? gameClient.PreviouslyConnectedClients.FirstOrDefault(c => c.CharacterID == character.ID)
            ?? gameClient.ConnectedClients.FirstOrDefault(c => c.Character == character)
            ?? gameClient.ConnectedClients.FirstOrDefault(c => c.CharacterID == character.ID);
        if (client is not null) { return client; }
        if (character is AICharacter) { return null; }

        return gameClient.PreviouslyConnectedClients.FirstOrDefault(c => c.Character is null && string.Equals(c.Name, character.Name, StringComparison.Ordinal))
            ?? gameClient.ConnectedClients.FirstOrDefault(c => c.Character is null && string.Equals(c.Name, character.Name, StringComparison.Ordinal));
    }

    internal static void AttachModerationMenu(GUIFrame row, Character? character)
    {
        if (character is null || GameMain.Client is null) { return; }
        row.OnSecondaryClicked = (component, data) =>
        {
            if (FindClient(character) is not { } client) { return false; }
            NetLobbyScreen.CreateModerationContextMenu(client);
            return true;
        };
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.CreateCrewListFrame))]
    private static class PatchCreateCrewListFrame
    {
        private static bool Prefix(TabMenu __instance, GUIFrame crewFrame)
        {
            CrewListRefreshPatch.ResetTracking();
            if (GameMain.GameSession?.CrewManager is not { } crewManager) { return true; }
            if (GameMain.GameSession.GameMode is PvPMode) { return true; }
            if (!TryGetTeams(crewManager, out List<CharacterTeamType> teams)) { return true; }

            __instance.crew = crewManager.GetCharacters();
            __instance.teamIDs = teams;
            BuildFrame(__instance, crewFrame);
            return false;
        }

        private static bool TryGetTeams(CrewManager crewManager, out List<CharacterTeamType> teams)
        {
            teams = [.. crewManager.GetCharacters().Select(static c => c.TeamID)
                .Concat(crewManager.GetReserveBenchInfos().Select(static i => i.TeamID))
                .Where(static t => t is CharacterTeamType.Team1 or CharacterTeamType.Team2)
                .Distinct()
                .OrderBy(static t => t)];

            if (teams.Count == 0) { return false; }

            CharacterTeamType myTeam = MyTeam;
            if (!IsObserver && myTeam is CharacterTeamType.Team1 or CharacterTeamType.Team2)
            {
                teams = [.. teams.OrderBy(t => t != myTeam).ThenBy(static t => t)];
            }

            return teams.Count > 1 || teams[0] != CharacterTeamType.Team1;
        }

        private static void BuildFrame(TabMenu tabMenu, GUIFrame crewFrame)
        {
            int teamCount = tabMenu.teamIDs.Count;
            float nameHeight = 0.075f;
            Vector2 crewListSize = new Vector2(1f, 1f / teamCount - (teamCount > 1 ? nameHeight * 1.1f : 0f));

            var content = new GUILayoutGroup(new RectTransform(Vector2.One, crewFrame.RectTransform));
            GUILayoutGroup[] headerFrames = new GUILayoutGroup[teamCount];
            tabMenu.crewListArray = new GUIListBox[teamCount];

            for (int i = 0; i < teamCount; i++)
            {
                CharacterTeamType teamId = tabMenu.teamIDs[i];
                if (teamCount > 1)
                {
                    var nameText = new GUITextBlock(new RectTransform(new Vector2(1f, nameHeight), content.RectTransform), CombatMission.GetTeamName(teamId), textColor: CombatMission.GetTeamColor(teamId))
                    {
                        ForceUpperCase = ForceUpperCase.Yes
                    };
                    var teamIcon = new GUIImage(new RectTransform(Vector2.One, nameText.RectTransform, Anchor.CenterLeft, scaleBasis: ScaleBasis.BothHeight), style: teamId == CharacterTeamType.Team2 ? "SeparatistIcon" : "CoalitionIcon")
                    {
                        Color = nameText.TextColor
                    };
                    nameText.Padding = new Vector4(teamIcon.Rect.Width + nameText.Padding.X, nameText.Padding.Y, nameText.Padding.Z, nameText.Padding.W);
                }

                headerFrames[i] = new GUILayoutGroup(new RectTransform(Vector2.Zero, content.RectTransform, Anchor.TopLeft, Pivot.BottomLeft) { AbsoluteOffset = new Point(2, -1) }, isHorizontal: true)
                {
                    Stretch = true,
                    AbsoluteSpacing = 2,
                    UserData = i
                };

                var crewList = new GUIListBox(new RectTransform(crewListSize, content.RectTransform))
                {
                    Padding = new Vector4(2, 5, 0, 0),
                    AutoHideScrollBar = false,
                    PlaySoundOnSelect = true
                };
                crewList.UpdateDimensions();
                crewList.OnSelected = (component, obj) =>
                {
                    foreach (GUIListBox otherList in tabMenu.crewListArray)
                    {
                        if (otherList == crewList) { continue; }
                        otherList.Deselect();
                    }
                    tabMenu.SelectElement(component.UserData, crewList);
                    return true;
                };
                tabMenu.crewListArray[i] = crewList;
            }

            for (int i = 0; i < teamCount; i++)
            {
                GUIListBox crewList = tabMenu.crewListArray[i];
                headerFrames[i].RectTransform.RelativeSize = new Vector2(1f - crewList.ScrollBar.Rect.Width / (float)crewList.Rect.Width, GUIStyle.HotkeyFont.Size / (float)crewFrame.RectTransform.Rect.Height * 1.5f);
                if (GameMain.IsMultiplayer)
                {
                    tabMenu.CreateMultiPlayerListContentHolder(headerFrames[i]);
                }
                else
                {
                    tabMenu.CreateSinglePlayerListContentHolder(headerFrames[i]);
                }
            }

            crewFrame.RectTransform.AbsoluteOffset = new Point(0, (int)(headerFrames[0].Rect.Height * headerFrames.Length) - (teamCount > 1 ? GUI.IntScale(10f) : 0));

            float totalRelativeHeight = teamCount > 1 ? teamCount * nameHeight : 0f;
            foreach (GUILayoutGroup headerFrame in headerFrames)
            {
                totalRelativeHeight += headerFrame.RectTransform.RelativeSize.Y;
            }
            foreach (GUIListBox crewList in tabMenu.crewListArray)
            {
                totalRelativeHeight += crewList.RectTransform.RelativeSize.Y;
            }
            if (totalRelativeHeight > 1f)
            {
                float heightToReduce = (totalRelativeHeight - 1f) / tabMenu.crewListArray.Length;
                foreach (GUIListBox crewList in tabMenu.crewListArray)
                {
                    crewList.RectTransform.Resize(crewList.RectTransform.RelativeSize - new Vector2(0f, heightToReduce));
                    crewList.UpdateDimensions();
                }
            }

            if (GameMain.IsMultiplayer)
            {
                tabMenu.CreateMultiPlayerList(false);
                tabMenu.CreateMultiPlayerLogContent(crewFrame);
            }
            else
            {
                tabMenu.CreateSinglePlayerList(false);
            }
        }
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.CreateMultiPlayerCharacterElement))]
    private static class PatchCreateMultiPlayerCharacterElement
    {
        private static bool Prefix(TabMenu __instance, int teamID, CharacterInfo justCharacterInfo, out bool __state)
        {
            __state = true;
            if (justCharacterInfo is null) { return true; }
            if (GameMain.GameSession?.GameMode is PvPMode) { return true; }
            if (__instance.teamIDs is null || teamID < 0 || teamID >= __instance.teamIDs.Count) { return true; }
            __state = justCharacterInfo.TeamID == __instance.teamIDs[teamID];
            return __state;
        }

        private static void Postfix(TabMenu __instance, Character character, int teamID, CharacterInfo justCharacterInfo, bool __state)
        {
            if (!__state) { return; }
            if (__instance.teamIDs is null || teamID < 0 || teamID >= __instance.teamIDs.Count) { return; }
            if (!ShouldHideDetails(__instance.teamIDs[teamID])) { return; }
            if (GetLastRow(__instance, teamID) is not { } row) { return; }
            NeutralizeRowNameColor(row);
            AttachModerationMenu(row, character ?? justCharacterInfo?.Character);
        }
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.CreateMultiPlayerClientElement))]
    private static class PatchCreateMultiPlayerClientElement
    {
        private static void Postfix(TabMenu __instance, Client client)
        {
            if (client.Character?.Info is not { } info || !ShouldHideDetails(info.TeamID)) { return; }
            int teamIndex = __instance.GetTeamIndex(client);
            if (teamIndex < 0) { teamIndex = 0; }
            if (GetLastRow(__instance, teamIndex) is not { } row) { return; }
            NeutralizeRowNameColor(row);
            AttachModerationMenu(row, client.Character);
        }
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.CreateSinglePlayerCharacterElement))]
    private static class PatchCreateSinglePlayerCharacterElement
    {
        private static void Postfix(TabMenu __instance, int i)
        {
            if (__instance.teamIDs is null || i < 0 || i >= __instance.teamIDs.Count) { return; }
            if (!ShouldHideDetails(__instance.teamIDs[i])) { return; }
            if (GetLastRow(__instance, i) is not { } row) { return; }
            NeutralizeRowNameColor(row);
        }
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.SelectElement))]
    private static class PatchSelectElement
    {
        private static bool Prefix(TabMenu __instance, object userData, ref bool __result)
        {
            if (userData is CharacterInfo { IsOnReserveBench: true }) { return true; }
            if (!TryGetTeam(__instance, userData, out CharacterTeamType teamID)) { return true; }
            if (!ShouldHideDetails(teamID)) { return true; }

            if (__instance.infoFrameHolder?.FindChild("SelectedCharacter") is { } preview)
            {
                __instance.infoFrameHolder.RemoveChild(preview);
            }

            __result = true;
            return false;
        }

        private static bool TryGetTeam(TabMenu tabMenu, object userData, out CharacterTeamType teamID)
        {
            if (userData is Character character)
            {
                teamID = character.TeamID;
                return true;
            }

            if (userData is CharacterInfo info)
            {
                teamID = info.TeamID;
                return true;
            }

            if (userData is Client client && tabMenu.teamIDs is { Count: > 0 } teamIDs)
            {
                int teamIndex = tabMenu.GetTeamIndex(client);
                if (teamIndex < 0) { teamIndex = 0; }
                if (teamIndex < teamIDs.Count)
                {
                    teamID = teamIDs[teamIndex];
                    return true;
                }
            }

            teamID = CharacterTeamType.None;
            return false;
        }
    }
}
#endif
