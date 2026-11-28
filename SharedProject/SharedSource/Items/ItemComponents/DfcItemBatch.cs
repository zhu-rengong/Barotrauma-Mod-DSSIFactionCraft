using Barotrauma.LuaCs.Events;
using MoonSharp.Interpreter;
using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcItemBatch : ItemComponent
{
    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart() => groupTriggers.Clear();
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private string itemBatchUnit = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string ItemBatchUnit
    {
        get => itemBatchUnit;
        set
        {
            if (itemBatchUnit == value) { return; }
            itemBatchUnit = value;
            if (!IsMultiplayerClient && !itemBatchUnit.IsNullOrEmpty()) { TryParseItemBatchUnit(); }
        }
    }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool CanBatch { get; set; }

    [InGameEditable(MinValueInt = -1, MaxValueInt = int.MaxValue)]
    [Serialize(-1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int Amount { get; set; }

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool OnlyBatchLinkedTo { get; set; }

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

    private static Table? ItemBatchMetatable
    {
        get
        {
            DynValue dynValue = LuaCsSetup.Instance.Lua.Globals.Get("LuaUtilityBelt", "ItemBatch");
            return dynValue is { Type: DataType.Table } ? dynValue.Table : null;
        }
    }

    private DynValue? itemBatch;
    private Closure? module_functionColon_run;
    private Closure? module_functionColon_runforinv;

    public bool TryParseItemBatchUnit()
    {
        try
        {
            if (ItemBatchMetatable is not { } metatable)
            {
                throw new NullReferenceException("Required nothing from 'utilbelt.itbat' module!");
            }

            DynValue itemBatchBlocks = LuaCsSetup.Instance.Lua.DoString(itemBatchUnit);
            if (itemBatchBlocks.Type != DataType.Table)
            {
                throw new ArgumentException($"Failed to parse item batch for {item}, expected a 'Table' as returned value, but got {itemBatchBlocks}!");
            }

            itemBatch = metatable.MetaTable.RawGet("__call").Function.Call(DynValue.Nil, itemBatchBlocks);
            module_functionColon_run = metatable.RawGet("run").Function;
            module_functionColon_runforinv = metatable.RawGet("runforinv").Function;
            return true;
        }
        catch (Exception e)
        {
            Plugin.LoggerService.HandleException(e);
            itemBatch = null;
            module_functionColon_run = null;
            module_functionColon_runforinv = null;
            return false;
        }
    }

    static DfcItemBatch()
    {
        if (IsMultiplayerClient) { return; }
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    public DfcItemBatch(Item item, ContentXElement element) : base(item, element) { }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }

        switch (connection.Name)
        {
            case "signal_in":
                if (itemBatch is null || !CanBatch || Amount == 0) { return; }

                Character sender = signal.sender;
                if (RequiredSender && sender is null) { return; }

                if (sender is null)
                {
                    RunBatch(module_functionColon_run, nameof(module_functionColon_run));
                    Amount--;
                    break;
                }

                if (!CharacterUtils.Matches(sender, SenderTargetType, SenderSpeciesNames, SenderGroup, SenderTags)) { return; }
                if (IsGroupTriggered(sender)) { return; }

                RunBatch(module_functionColon_run, nameof(module_functionColon_run));

                if (!OnlyBatchLinkedTo && sender.Inventory is not null)
                {
                    try
                    {
                        module_functionColon_runforinv?.Call(itemBatch, sender.Inventory);
                    }
                    catch (Exception e)
                    {
                        Plugin.LoggerService.LogError($"Error in {item}::{nameof(module_functionColon_runforinv)}, unit:\r\n{ItemBatchUnit}");
                        Plugin.LoggerService.HandleException(e);
                    }
                }

                Amount--;
                break;
            case "toggle":
                CanBatch = !CanBatch;
                break;
            case "set_state":
                CanBatch = signal.value != "0";
                break;
        }

        void RunBatch(Closure? closure, string memberName)
        {
            try
            {
                closure?.Call(itemBatch, GetItemsLinkedTo());
            }
            catch (Exception e)
            {
                Plugin.LoggerService.LogError($"Error in {item}::{memberName}, unit:\r\n{ItemBatchUnit}");
                Plugin.LoggerService.HandleException(e);
            }
        }

        IList<Item> GetItemsLinkedTo() => [.. item.linkedTo.OfType<Item>()];

        bool IsGroupTriggered(Character sender)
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
}
