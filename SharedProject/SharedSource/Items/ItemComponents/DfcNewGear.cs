using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcNewGear(Item item, ContentXElement element) : ItemComponent(item, element), IDfcParticipatory, IDfcTaggable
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
    public string GearIdentifier { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string ActionChunk { get; set; } = "";

    [InGameEditable(MinValueInt = int.MinValue, MaxValueInt = int.MaxValue)]
    [Serialize(0, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int Sort { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool NotifyTeammates { get; set; }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        if (GearIdentifier.IsNullOrEmpty() && !Identifier.IsEmpty) { GearIdentifier = Identifier.Value; }
    }

    private string GetIdentifier() => !GearIdentifier.IsNullOrEmpty() ? GearIdentifier : Identifier.Value;

    public static DynValue GetParameterTable(Item item)
    {
        if (item.GetComponent<DfcNewGear>() is not { } component) { return DynValue.Nil; }

        DynValue dynValue = DynValue.NewTable(LuaCsSetup.Instance.Lua);
        string identifier = component.GetIdentifier();
        dynValue.Table["identifier"] = identifier.IsNullOrEmpty() ? DynValue.Nil : identifier;
        dynValue.Table["actionChunk"] = component.ActionChunk;
        dynValue.Table["participantTickets"] = component.ParticipantTickets;
        dynValue.Table["participantNumberLimit"] = component.ParticipantNumberLimit;
        dynValue.Table["participantWeight"] = component.ParticipantWeight;
        dynValue.Table["characterTags"] = LuaUtils.SplitToTable(component.CharacterTags, ',', StringSplitOptions.RemoveEmptyEntries);
        dynValue.Table["sort"] = component.Sort;
        dynValue.Table["notifyTeammates"] = component.NotifyTeammates;
        return dynValue;
    }
}
