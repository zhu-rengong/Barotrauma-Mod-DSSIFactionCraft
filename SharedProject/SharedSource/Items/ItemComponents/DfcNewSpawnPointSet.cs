using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcNewSpawnPointSet(Item item, ContentXElement element) : ItemComponent(item, element), IDfcTaggable
{
    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string CharacterTags { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string SpawnPointSetIdentifier { get; set; } = "";

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool FilterByTag { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Tag { get; set; } = "";

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool FilterBySpawnType { get; set; }

    [InGameEditable]
    [Serialize(SpawnType.Human | SpawnType.Enemy, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public SpawnType SpawnType { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool FilterByAssignedJob { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string AssignedJob { get; set; } = "";

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool FilterByTeamID { get; set; }

    [InGameEditable]
    [Serialize(CharacterTeamType.None, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public CharacterTeamType TeamID { get; set; }

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        if (SpawnPointSetIdentifier.IsNullOrEmpty() && !Identifier.IsEmpty) { SpawnPointSetIdentifier = Identifier.Value; }
    }

    private string GetIdentifier() => !SpawnPointSetIdentifier.IsNullOrEmpty() ? SpawnPointSetIdentifier : Identifier.Value;

    public static DynValue GetParameterTable(Item item)
    {
        if (item.GetComponent<DfcNewSpawnPointSet>() is not { } component) { return DynValue.Nil; }

        DynValue dynValue = DynValue.NewTable(LuaCsSetup.Instance.Lua);
        string identifier = component.GetIdentifier();
        dynValue.Table["identifier"] = identifier.IsNullOrEmpty() ? DynValue.Nil : identifier;
        dynValue.Table["tag"] = component.FilterByTag ? component.Tag : DynValue.Nil;
        dynValue.Table["spawnType"] = component.FilterBySpawnType ? component.SpawnType : DynValue.Nil;
        dynValue.Table["assignedJob"] = component.FilterByAssignedJob ? component.AssignedJob : DynValue.Nil;
        dynValue.Table["teamID"] = component.FilterByTeamID ? component.TeamID : DynValue.Nil;
        dynValue.Table["characterTags"] = LuaUtils.SplitToTable(component.CharacterTags, ',', StringSplitOptions.RemoveEmptyEntries);

        foreach (TablePair pair in dynValue.Table.Pairs.ToArray())
        {
            if (pair.Value is { Type: DataType.String } stringValue && stringValue.String.IsNullOrEmpty())
            {
                dynValue.Table.Remove(pair.Key);
            }
        }

        return dynValue;
    }
}
