using Barotrauma.LuaCs.Events;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcItemCleaner : ItemComponent
{
    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart()
        {
            initialItemSet.Clear();
            foreach (Item item in Item.ItemList)
            {
                initialItemSet.Add(item);
            }
        }
    }

    private abstract class CleanOption
    {
        public string[][] includes = [];
        public string[][] excludes = [];

        protected abstract bool MatchesSpecific(Item item);

        public bool Matches(Item item) => MatchesSpecific(item) && ItemUtils.Matches(item, includes, excludes);
    }

    private sealed class WeakCleanOption : CleanOption
    {
        protected override bool MatchesSpecific(Item item) => item.PhysicsBodyActive && item.ParentInventory is null;
    }

    private sealed class StrongCleanOption : CleanOption
    {
        protected override bool MatchesSpecific(Item item) => true;
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private readonly WeakCleanOption weakCleanOption = new();
    private readonly StrongCleanOption strongCleanOption = new();

    private string weakCleanPatternIncludes = "";

    [InGameEditable]
    [Serialize("clothing,medical,weapon,explosive,diving,tool,mobilecontainer,harpoonammo,stungunammo,pistolammoitem,shotgunammo,rifleammo,assaultrifleammo,smgammo,hmgammo,grenade,reactorfuel,provocative,loadable,oxygensource,weldingfuel,skillbook,mobileradio",
        IsPropertySaveable.Yes, translationTextTag: "sp.")]
    public string WeakCleanPatternIncludes
    {
        get => weakCleanPatternIncludes;
        set => weakCleanPatternIncludes = value;
    }

    private string weakCleanPatternExcludes = "";

    [InGameEditable]
    [Serialize("disableclean", IsPropertySaveable.Yes, translationTextTag: "sp.")]
    public string WeakCleanPatternExcludes
    {
        get => weakCleanPatternExcludes;
        set => weakCleanPatternExcludes = value;
    }

    private string strongCleanPatternIncludes = "";

    [InGameEditable]
    [Serialize("duffelbag,crate", IsPropertySaveable.Yes, translationTextTag: "sp.")]
    public string StrongCleanPatternIncludes
    {
        get => strongCleanPatternIncludes;
        set => strongCleanPatternIncludes = value;
    }

    private string strongCleanPatternExcludes = "";

    [InGameEditable]
    [Serialize("disableclean", IsPropertySaveable.Yes, translationTextTag: "sp.")]
    public string StrongCleanPatternExcludes
    {
        get => strongCleanPatternExcludes;
        set => strongCleanPatternExcludes = value;
    }

    [InGameEditable(MinValueInt = 1, MaxValueInt = 100)]
    [Serialize(1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int ToleranceThreshold { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool OnlyIndoor { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool IgnoreAttached { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool IgnoreStaticBody { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool IgnoreInitial { get; set; }

    private static readonly HashSet<Item> initialItemSet = [];

    private readonly Dictionary<Item, int> tolerance = [];

    private IList<Item>? includes;
    private IList<Item>? excludes;

    static DfcItemCleaner()
    {
        if (IsMultiplayerClient) { return; }
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    public DfcItemCleaner(Item item, ContentXElement element) : base(item, element) => IsActive = false;

    public override void OnItemLoaded()
    {
        base.OnItemLoaded();
        if (IsMultiplayerClient) { return; }
        ParseCleanOptions();
    }

    private void ParseCleanOptions()
    {
        weakCleanOption.includes = ItemUtils.ParseMatcherPattern(weakCleanPatternIncludes);
        weakCleanOption.excludes = ItemUtils.ParseMatcherPattern(weakCleanPatternExcludes);
        strongCleanOption.includes = ItemUtils.ParseMatcherPattern(strongCleanPatternIncludes);
        strongCleanOption.excludes = ItemUtils.ParseMatcherPattern(strongCleanPatternExcludes);
    }

    public override void Update(float deltaTime, Camera cam)
    {
        includes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionincluded");
        excludes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionexcluded");

        List<Item> itemsToRemove = [];
        foreach (Item candidate in Item.ItemList)
        {
            if (OnlyIndoor && candidate.CurrentHull == null) { continue; }
            if (IgnoreStaticBody && (candidate.body?.BodyType ?? FarseerPhysics.BodyType.Static) == FarseerPhysics.BodyType.Static) { continue; }
            if (IgnoreAttached && candidate.GetComponent<Holdable>() is { Attached: true }) { continue; }
            if (IgnoreInitial && initialItemSet.Contains(candidate)) { continue; }
            if (candidate.GetComponent<Projectile>() is { } projectile && (projectile.IsActive || projectile.User != null)) { continue; }
            if (!weakCleanOption.Matches(candidate) && !strongCleanOption.Matches(candidate)) { continue; }
            if (!RegionUtils.Contains(candidate.WorldPosition, includes, excludes)) { continue; }
            if (Character.CharacterList.Any(character =>
                character.SelectedItem == candidate
                    || character.SelectedSecondaryItem == candidate
                    || character.HasItem(candidate))) { continue; }
            itemsToRemove.Add(candidate);
        }

        foreach ((Item key, _) in tolerance.ToArray())
        {
            if (key.Removed) { tolerance.Remove(key); }
        }

        foreach (Item candidate in itemsToRemove)
        {
            tolerance.TryGetValue(candidate, out int count);
            if (++count < ToleranceThreshold)
            {
                tolerance[candidate] = count;
                continue;
            }

            tolerance.Remove(candidate);
            foreach (Item dropped in candidate.DroppedStack)
            {
                Entity.Spawner.AddItemToRemoveQueue(dropped);
            }
            Entity.Spawner.AddItemToRemoveQueue(candidate);
        }

        IsActive = false;
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }
        if (connection.Name == "signal_in") { IsActive = true; }
    }
}
