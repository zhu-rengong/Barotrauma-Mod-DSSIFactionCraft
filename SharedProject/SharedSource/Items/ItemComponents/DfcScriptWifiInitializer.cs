using Barotrauma.LuaCs.Events;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcScriptWifiInitializer : ItemComponent
{
    private sealed class EventItemCreated : IEventItemCreated
    {
        public void OnItemCreated(Item createdItem)
        {
            wifiInitializerScripts.RemoveAll(script => script.item.Removed);
            if (wifiInitializerScripts.Count == 0) { return; }
            EnqueueWifiInitialization(createdItem);
        }
    }

    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart()
        {
            foreach (Item item in Item.ItemList)
            {
                EnqueueWifiInitialization(item);
            }
        }
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable(MaxValueFloat = int.MaxValue, MinValueFloat = 1f, ValueStep = 1f, DecimalCount = 0)]
    [Serialize("1000,9999", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public Vector2 WifiChannelRange { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool AlwaysCalculateRandomChannel { get; set; } = true;

    public int? LastRandomChannel { get; set; }

    [InGameEditable]
    [Serialize(CharacterTeamType.None, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public CharacterTeamType TeamID { get; set; }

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

    public string[][] matcherIncludes = [];
    public string[][] matcherExcludes = [];

    private static readonly List<DfcScriptWifiInitializer> wifiInitializerScripts = [];

    private readonly record struct EventMessage(Item SpawnedItem, WifiComponent Wifi);

    private readonly Queue<EventMessage> queueMessages = [];

    private IList<Item>? regionIncludes;
    private IList<Item>? regionExcludes;

    static DfcScriptWifiInitializer()
    {
        if (IsMultiplayerClient) { return; }

        wifiInitializerScripts = [];
        Plugin.Subscribe<IEventItemCreated>(new EventItemCreated());
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    public DfcScriptWifiInitializer(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = false;
        if (IsMultiplayerClient) { return; }

        wifiInitializerScripts.Add(this);
        UpdateMatcherPattern();
    }

    public void UpdateMatcherPattern()
    {
        matcherIncludes = ItemUtils.ParseMatcherPattern(matcherPatternIncludes);
        matcherExcludes = ItemUtils.ParseMatcherPattern(matcherPatternExcludes);
    }

    private static void EnqueueWifiInitialization(Item target)
    {
        if (target.GetComponent<WifiComponent>() is not { } wifi) { return; }

        foreach (DfcScriptWifiInitializer script in wifiInitializerScripts)
        {
            script.queueMessages.Enqueue(new(target, wifi));
            script.IsActive = true;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        if (IsMultiplayerClient) { IsActive = false; return; }

        while (queueMessages.TryDequeue(out EventMessage message))
        {
            if (message.SpawnedItem.Removed) { continue; }

            regionIncludes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionincluded");
            regionExcludes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionexcluded");
            if (!RegionUtils.Contains(message.SpawnedItem.WorldPosition, regionIncludes, regionExcludes)) { continue; }
            if (!ItemUtils.Matches(message.SpawnedItem, matcherIncludes, matcherExcludes)) { continue; }

            if (AlwaysCalculateRandomChannel || !LastRandomChannel.HasValue)
            {
                int minChannel = Math.Min((int)WifiChannelRange.X, (int)WifiChannelRange.Y);
                int maxChannel = Math.Max((int)WifiChannelRange.X, (int)WifiChannelRange.Y);
                LastRandomChannel = Rand.Range(minChannel, maxChannel, Rand.RandSync.Unsynced);
            }

            SerializableProperty channel = message.Wifi.SerializableProperties["channel".ToIdentifier()];
            channel.SetValue(message.Wifi, LastRandomChannel.Value);
            SerializableProperty teamId = message.Wifi.SerializableProperties["teamid".ToIdentifier()];
            teamId.SetValue(message.Wifi, TeamID);
#if SERVER
            GameMain.NetworkMember.CreateEntityEvent(message.SpawnedItem, new Item.ChangePropertyEventData(channel, message.Wifi));
#endif
        }

        IsActive = false;
    }
}
