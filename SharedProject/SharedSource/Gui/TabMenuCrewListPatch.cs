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

    internal static void CreatePlaceholderRow(TabMenu tabMenu, int teamIndex, Character? character, string name)
    {
        if (tabMenu.crewListArray is null || teamIndex < 0 || teamIndex >= tabMenu.crewListArray.Length) { return; }
        GUIListBox list = tabMenu.crewListArray[teamIndex];
        if (list is null) { return; }

        var frame = new GUIFrame(new RectTransform(new Point(list.Content.Rect.Width, GUI.IntScale(33f)), list.Content.RectTransform), style: "ListBoxElement")
        {
            CanBeFocused = false
        };

        var paddedFrame = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.9f), frame.RectTransform, Anchor.Center), isHorizontal: true)
        {
            AbsoluteSpacing = 2,
            Stretch = true
        };

        new GUITextBlock(new RectTransform(new Point(tabMenu.jobColumnWidth, paddedFrame.Rect.Height), paddedFrame.RectTransform), string.Empty) { CanBeFocused = false };
        new GUITextBlock(new RectTransform(new Point(tabMenu.characterColumnWidth, paddedFrame.Rect.Height), paddedFrame.RectTransform), ToolBox.LimitString(name, GUIStyle.Font, tabMenu.characterColumnWidth), textAlignment: Alignment.Center, textColor: GUIStyle.TextColorNormal) { CanBeFocused = false };
        new GUITextBlock(new RectTransform(new Point(tabMenu.pingColumnWidth, paddedFrame.Rect.Height), paddedFrame.RectTransform), string.Empty) { CanBeFocused = false };
        if (GameMain.GameSession?.Campaign is MultiPlayerCampaign)
        {
            new GUILayoutGroup(new RectTransform(new Point(tabMenu.walletColumnWidth, paddedFrame.Rect.Height), paddedFrame.RectTransform, Anchor.Center), childAnchor: Anchor.Center) { CanBeFocused = false };
        }

        paddedFrame.Recalculate();

        if (character is not null && tabMenu.linkedGUIList is not null)
        {
            tabMenu.linkedGUIList.Add(new TabMenu.LinkedGUI(character, frame, textBlock: null));
        }
    }

    internal static int GetTeamIndex(TabMenu tabMenu, CharacterTeamType teamID)
        => tabMenu.teamIDs is null ? -1 : tabMenu.teamIDs.IndexOf(teamID);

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
        private static bool Prefix(TabMenu __instance, Character character, int teamID, CharacterInfo justCharacterInfo)
        {
            if (GameMain.GameSession is null || GameMain.GameSession.GameMode is PvPMode) { return true; }
            if (IsObserver) { return true; }
            if (__instance.teamIDs is null || teamID < 0 || teamID >= __instance.teamIDs.Count) { return true; }

            CharacterTeamType targetTeam = __instance.teamIDs[teamID];
            if (justCharacterInfo is not null)
            {
                if (justCharacterInfo.TeamID != targetTeam) { return false; }
                if (targetTeam == MyTeam) { return true; }
                CreatePlaceholderRow(__instance, teamID, justCharacterInfo.Character, justCharacterInfo.Name);
                return false;
            }

            if (character is null) { return true; }
            if (targetTeam == MyTeam) { return true; }
            CreatePlaceholderRow(__instance, teamID, character, character.Info?.Name ?? character.Name);
            return false;
        }
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.CreateMultiPlayerClientElement))]
    private static class PatchCreateMultiPlayerClientElement
    {
        private static bool Prefix(TabMenu __instance, Client client)
        {
            if (GameMain.GameSession is null || GameMain.GameSession.GameMode is PvPMode) { return true; }
            if (IsObserver) { return true; }
            if (client.Character is not { } character) { return true; }
            if (character.TeamID == MyTeam) { return true; }

            int teamIndex = GetTeamIndex(__instance, character.TeamID);
            if (teamIndex < 0) { return false; }
            CreatePlaceholderRow(__instance, teamIndex, character, character.Info?.Name ?? character.Name);
            return false;
        }
    }

    [HarmonyPatch(typeof(TabMenu), nameof(TabMenu.CreateSinglePlayerCharacterElement))]
    private static class PatchCreateSinglePlayerCharacterElement
    {
        private static bool Prefix(TabMenu __instance, Character character, int i)
        {
            if (GameMain.GameSession is null || GameMain.GameSession.GameMode is PvPMode) { return true; }
            if (IsObserver) { return true; }
            if (character is null || __instance.teamIDs is null || i < 0 || i >= __instance.teamIDs.Count) { return true; }
            if (__instance.teamIDs[i] == MyTeam) { return true; }

            CreatePlaceholderRow(__instance, i, character, character.Info?.Name ?? character.Name);
            return false;
        }
    }
}
#endif
