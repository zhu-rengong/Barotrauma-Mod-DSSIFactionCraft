using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcNewFaction(Item item, ContentXElement element) : ItemComponent(item, element), IDfcParticipatory, IDfcTaggable
{
    [InGameEditable(MinValueInt = -1)]
    [Serialize(-1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int ParticipantTickets { get; set; }

    [InGameEditable(MinValueInt = -1)]
    [Serialize(-1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int ParticipantNumberLimit { get; set; }

    [InGameEditable(MinValueInt = 0)]
    [Serialize(0, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int ParticipantWeight { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string CharacterTags { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string FactionIdentifier { get; set; } = "";

    [InGameEditable]
    [Serialize(CharacterTeamType.None, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public CharacterTeamType TeamID { get; set; }

    [InGameEditable(MinValueInt = 0)]
    [Serialize(100, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int MaxLives { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.", description: "return a closure with the prototype of fun(client: Barotrauma.Networking.Client)")]
    public string OnPlayerParticipateChunk { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.", description: "return a closure with the prototype of fun(character:Barotrauma.Character, client?: Barotrauma.Networking.Client)")]
    public string OnJoinedChunk { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Jobs { get; set; } = "";

    [InGameEditable(MinValueInt = int.MinValue, MaxValueInt = int.MaxValue)]
    [Serialize(0, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int Sort { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool NotifyTeammates { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool AllowRespawn { get; set; }

    [InGameEditable]
    [Serialize(1.0f, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public float RespawnIntervalMultiplier { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.", description: "return a closure with the prototype of fun(identifier: string, dead: integer, total: integer):integer")]
    public string GetRespawnLimitPerTimeChunk { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.", description: "return a closure with the prototype of fun(identifier: string, displayName: string, timeLeft: number): string?")]
    public string OverrideStartRespawningMessageChunk { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.", description: "return a closure with the prototype of fun(identifier: string, displayName: string, respawnedClientAccountIds: string[]): string?")]
    public string OverrideRespawnedMessageChunk { get; set; } = "";

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        if (FactionIdentifier.IsNullOrEmpty() && !Identifier.IsEmpty) { FactionIdentifier = Identifier.Value; }
    }

    private string GetIdentifier() => !FactionIdentifier.IsNullOrEmpty() ? FactionIdentifier : Identifier.Value;

    public static DynValue GetParameterTable(Item item)
    {
        if (item.GetComponent<DfcNewFaction>() is not { } component) { return DynValue.Nil; }

        DynValue dynValue = DynValue.NewTable(LuaCsSetup.Instance.Lua);
        string identifier = component.GetIdentifier();
        dynValue.Table["identifier"] = identifier.IsNullOrEmpty() ? DynValue.Nil : identifier;
        dynValue.Table["teamID"] = component.TeamID;
        dynValue.Table["maxLives"] = component.MaxLives;
        dynValue.Table["onPlayerParticipateChunk"] = component.OnPlayerParticipateChunk;
        dynValue.Table["onJoinedChunk"] = component.OnJoinedChunk;
        dynValue.Table["jobs"] = LuaUtils.SplitToTable(component.Jobs, ',', StringSplitOptions.RemoveEmptyEntries);
        dynValue.Table["participantTickets"] = component.ParticipantTickets;
        dynValue.Table["participantNumberLimit"] = component.ParticipantNumberLimit;
        dynValue.Table["participantWeight"] = component.ParticipantWeight;
        dynValue.Table["characterTags"] = LuaUtils.SplitToTable(component.CharacterTags, ',', StringSplitOptions.RemoveEmptyEntries);
        dynValue.Table["sort"] = component.Sort;
        dynValue.Table["notifyTeammates"] = component.NotifyTeammates;
        dynValue.Table["allowRespawn"] = component.AllowRespawn;
        dynValue.Table["respawnIntervalMultiplier"] = component.RespawnIntervalMultiplier;
        dynValue.Table["getRespawnLimitPerTimeChunk"] = component.GetRespawnLimitPerTimeChunk;
        dynValue.Table["overrideStartRespawningMessageChunk"] = component.OverrideStartRespawningMessageChunk;
        dynValue.Table["overrideRespawnedMessageChunk"] = component.OverrideRespawnedMessageChunk;
        return dynValue;
    }
}
