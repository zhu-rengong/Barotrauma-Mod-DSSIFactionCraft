using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal partial class DfcScriptWearableDyeing : ItemComponent
{
    private sealed class EventInventoryPutItem : IEventInventoryPutItem
    {
        public bool? OnInventoryPutItem(Inventory inventory, Item item, Character user, int i, bool removeItem)
        {
            if (removeItem || user is null || inventory.Owner is not Character) { return null; }
            Dye(item, user);
            return null;
        }
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable]
    [Serialize("1.0,1.0,1.0,1.0", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public Color SpriteColor { get; set; }

    [InGameEditable]
    [Serialize("1.0,1.0,1.0,1.0", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public Color InventoryIconColor { get; set; }

    private string matcherPatternIncludes = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string MatcherPatternIncludes
    {
        get => matcherPatternIncludes;
        set
        {
            matcherPatternIncludes = value;
            if (!IsMultiplayerClient) { UpdateMatcherPattern(); }
        }
    }

    private string matcherPatternExcludes = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string MatcherPatternExcludes
    {
        get => matcherPatternExcludes;
        set
        {
            matcherPatternExcludes = value;
            if (!IsMultiplayerClient) { UpdateMatcherPattern(); }
        }
    }

    [InGameEditable]
    [Serialize(InvSlotType.InnerClothes | InvSlotType.Head | InvSlotType.OuterClothes, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public InvSlotType InvSlotTypes { get; set; }

    public string[][] includes = [];
    public string[][] excludes = [];

    [InGameEditable]
    [Serialize(TargetType.Any, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public TargetType WearerTargetType { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string WearerSpeciesNames { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string WearerGroup { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string WearerTags { get; set; } = "";

    private static readonly List<DfcScriptWearableDyeing> wearableDyeingScripts = [];

    static DfcScriptWearableDyeing()
    {
        if (IsMultiplayerClient) { return; }
        Plugin.Subscribe<IEventInventoryPutItem>(new EventInventoryPutItem());
    }

    public DfcScriptWearableDyeing(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = false;
        if (IsMultiplayerClient) { return; }

        wearableDyeingScripts.Add(this);
        UpdateMatcherPattern();
    }

    public void UpdateMatcherPattern()
    {
        includes = ItemUtils.ParseMatcherPattern(matcherPatternIncludes);
        excludes = ItemUtils.ParseMatcherPattern(matcherPatternExcludes);
    }

    private static void Dye(Item equipped, Character wearer)
    {
        wearableDyeingScripts.RemoveAll(script => script.item.Removed);
        if (wearableDyeingScripts.Count == 0) { return; }

        foreach (DfcScriptWearableDyeing script in wearableDyeingScripts)
        {
            if (!CharacterUtils.Matches(wearer, script.WearerTargetType, script.WearerSpeciesNames, script.WearerGroup, script.WearerTags)) { continue; }
            if (!ItemUtils.Matches(equipped, script.includes, script.excludes)) { continue; }
            if (!equipped.AllowedSlots.Any(slotType => script.InvSlotTypes.HasFlag(slotType))) { continue; }

            SerializableProperty spriteColor = equipped.SerializableProperties["spritecolor".ToIdentifier()];
            SerializableProperty inventoryIconColor = equipped.SerializableProperties["inventoryiconcolor".ToIdentifier()];
            spriteColor.SetValue(equipped, script.SpriteColor);
            inventoryIconColor.SetValue(equipped, script.InventoryIconColor);
#if SERVER
            script.IsActive = true;
            script.queueMessages.Enqueue(new(equipped, spriteColor, inventoryIconColor));
#endif
        }
    }
}
