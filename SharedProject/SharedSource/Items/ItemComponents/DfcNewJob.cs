using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcNewJob(Item item, ContentXElement element) : ItemComponent(item, element), IDfcParticipatory, IDfcTaggable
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
    public string JobIdentifier { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string JobOrCharacterName { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string JobName { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string SpeciesName { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string OnAssignedChunk { get; set; } = "";

    [InGameEditable(MinValueInt = 0)]
    [Serialize(1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int LiveConsumption { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Gears { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string SpawnPointSets { get; set; } = "";

    [InGameEditable(MinValueInt = int.MinValue, MaxValueInt = int.MaxValue)]
    [Serialize(0, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int Sort { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool NotifyTeammates { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool InhertCharacterInfo { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool DisallowChangeJob { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool GiveJobItems { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool GiveIdCardTags { get; set; }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        if (JobIdentifier.IsNullOrEmpty() && !Identifier.IsEmpty) { JobIdentifier = Identifier.Value; }
    }

    private string GetIdentifier() => !JobIdentifier.IsNullOrEmpty() ? JobIdentifier : Identifier.Value;

    public static DynValue GetParameterTable(Item item)
    {
        if (item.GetComponent<DfcNewJob>() is not { } component) { return DynValue.Nil; }

        DynValue dynValue = DynValue.NewTable(LuaCsSetup.Instance.Lua);
        string identifier = component.GetIdentifier();
        dynValue.Table["identifier"] = identifier.IsNullOrEmpty() ? DynValue.Nil : identifier;
        dynValue.Table["name"] = component.JobOrCharacterName.IsNullOrEmpty() ? DynValue.Nil : component.JobOrCharacterName;
        dynValue.Table["jobName"] = component.JobName.IsNullOrEmpty() ? DynValue.Nil : component.JobName;
        dynValue.Table["speciesName"] = component.SpeciesName.IsNullOrEmpty() ? DynValue.Nil : component.SpeciesName;
        dynValue.Table["onAssignedChunk"] = component.OnAssignedChunk;
        dynValue.Table["liveConsumption"] = component.LiveConsumption;
        dynValue.Table["gears"] = LuaUtils.SplitToTable(component.Gears, ',', StringSplitOptions.RemoveEmptyEntries);
        dynValue.Table["spawnPointSets"] = LuaUtils.SplitToTable(component.SpawnPointSets, ',', StringSplitOptions.RemoveEmptyEntries);
        dynValue.Table["participantTickets"] = component.ParticipantTickets;
        dynValue.Table["participantNumberLimit"] = component.ParticipantNumberLimit;
        dynValue.Table["participantWeight"] = component.ParticipantWeight;
        dynValue.Table["characterTags"] = LuaUtils.SplitToTable(component.CharacterTags, ',', StringSplitOptions.RemoveEmptyEntries);
        dynValue.Table["sort"] = component.Sort;
        dynValue.Table["notifyTeammates"] = component.NotifyTeammates;
        dynValue.Table["inhertCharacterInfo"] = component.InhertCharacterInfo;
        dynValue.Table["disallowChangeJob"] = component.DisallowChangeJob;
        dynValue.Table["giveJobItems"] = component.GiveJobItems;
        dynValue.Table["giveIdCardTags"] = component.GiveIdCardTags;
        return dynValue;
    }
}
