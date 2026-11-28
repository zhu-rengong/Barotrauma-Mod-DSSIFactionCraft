using Barotrauma.LuaCs.Events;
using MoonSharp.Interpreter;
using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcItemBuilder : ItemComponent
{
    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart() => groupTriggers = [];
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private string itemBuilds = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string ItemBuilds
    {
        get => itemBuilds;
        set
        {
            if (itemBuilds == value) { return; }
            itemBuilds = value;
            if (!IsMultiplayerClient && !itemBuilds.IsNullOrEmpty()) { TryParseItemBuilds(); }
        }
    }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool CanSpawn { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool OnlySpawnInLinkedTo { get; set; }

    [InGameEditable(MinValueInt = -1, MaxValueInt = int.MaxValue)]
    [Serialize(-1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int Amount { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool ForceSpawnAtPositions { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool RequiredSender { get; set; }

    [InGameEditable]
    [Serialize(TargetType.Any, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public TargetType SenderTargetType { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string SenderSpeciesNames { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string SenderGroup { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string SenderTags { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Group { get; set; } = "";

    private static Dictionary<string, List<Character>> groupTriggers = [];

    private static Table? ItemBuilderMetatable
    {
        get
        {
            DynValue dynValue = LuaCsSetup.Instance.Lua.Globals.Get("LuaUtilityBelt", "ItemBuilder");
            return dynValue is { Type: DataType.Table } ? dynValue.Table : null;
        }
    }

    private DynValue? itemBuilder;
    private Closure? module_functionColon_spawnat;
    private Closure? module_functionColon_spawnin;
    private Closure? module_functionColon_give;

    public bool TryParseItemBuilds()
    {
        try
        {
            if (ItemBuilderMetatable is not { } metatable)
            {
                throw new NullReferenceException("Required nothing from 'utilbelt.itbu' module!");
            }

            DynValue itemBuilderBlocks = LuaCsSetup.Instance.Lua.DoString(itemBuilds);
            if (itemBuilderBlocks.Type != DataType.Table)
            {
                throw new ArgumentException($"Failed to parse item builds for {item}, expected a 'Table' as returned value, but got {itemBuilderBlocks}!");
            }

            itemBuilder = metatable.MetaTable.RawGet("__call").Function.Call(DynValue.Nil, itemBuilderBlocks);
            module_functionColon_spawnat = metatable.RawGet("spawnat").Function;
            module_functionColon_spawnin = metatable.RawGet("spawnin").Function;
            module_functionColon_give = metatable.RawGet("give").Function;
            return true;
        }
        catch (Exception e)
        {
            Plugin.LoggerService.HandleException(e);
            itemBuilder = null;
            module_functionColon_spawnat = null;
            module_functionColon_spawnin = null;
            module_functionColon_give = null;
            return false;
        }
    }

    private IList<Item>? includes;

    static DfcItemBuilder()
    {
        if (IsMultiplayerClient) { return; }

        groupTriggers = [];
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    public DfcItemBuilder(Item item, ContentXElement element) : base(item, element) { }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }

        switch (connection.Name)
        {
            case "signal_in":
                if (itemBuilder is null || !CanSpawn || Amount == 0) { return; }

                Character sender = signal.sender;
                if (RequiredSender && sender is null) { return; }

                if (!OnlySpawnInLinkedTo)
                {
                    if (sender is not null)
                    {
                        if (!CharacterUtils.Matches(sender, SenderTargetType, SenderSpeciesNames, SenderGroup, SenderTags)) { return; }
                        if (IsGroupTriggered(sender)) { return; }
                        if (ForceSpawnAtPositions)
                        {
                            Invoke(module_functionColon_spawnat, nameof(module_functionColon_spawnat), GetSpawnPoint());
                        }
                        else
                        {
                            Invoke(module_functionColon_give, nameof(module_functionColon_give), sender);
                        }
                    }
                    else
                    {
                        Invoke(module_functionColon_spawnat, nameof(module_functionColon_spawnat), GetSpawnPoint());
                    }
                }

                foreach (Item linkedTo in GetItemsLinkedTo())
                {
                    Invoke(module_functionColon_spawnin, nameof(module_functionColon_spawnin), linkedTo);
                }

                Amount--;
                break;
            case "toggle":
                CanSpawn = !CanSpawn;
                break;
            case "set_state":
                CanSpawn = signal.value != "0";
                break;
        }

        void Invoke(Closure? closure, string memberName, object argument)
        {
            try
            {
                closure?.Call(itemBuilder, argument);
            }
            catch (Exception e)
            {
                Plugin.LoggerService.LogError($"Error in {item}::{memberName}, builds:\r\n{ItemBuilds}");
                Plugin.LoggerService.HandleException(e);
            }
        }

        Vector2 GetSpawnPoint()
        {
            includes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionincluded");
            if (includes.Count == 0) { return item.WorldPosition; }
            if (includes.GetRandomUnsynced() is not { } region) { return item.WorldPosition; }
            return new Vector2(
                Convert.ToSingle(Rand.Range(region.WorldRect.X, region.WorldRect.X + region.WorldRect.Width)),
                Convert.ToSingle(Rand.Range(region.WorldRect.Y - region.WorldRect.Height, region.WorldRect.Y)));
        }

        IList<Item> GetItemsLinkedTo() => [.. item.linkedTo.OfType<Item>()];
    }

    private bool IsGroupTriggered(Character sender)
    {
        if (Group.IsNullOrEmpty()) { return false; }

        if (!groupTriggers.TryGetValue(Group, out List<Character>? triggers))
        {
            triggers = [];
            groupTriggers.Add(Group, triggers);
        }

        triggers.RemoveAll(trigger => trigger.Removed);
        if (triggers.Contains(sender)) { return true; }
        triggers.Add(sender);
        return false;
    }
}
