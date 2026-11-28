using Barotrauma.LuaCs.Events;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

[Obsolete]
internal class DfcDataGetter(Item item, ContentXElement element) : ItemComponent(item, element)
{
    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart() => datas = [];
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private static Dictionary<string, string> datas = [];

    public static Dictionary<string, string> Datas => datas;

    static DfcDataGetter()
    {
        if (IsMultiplayerClient) { return; }
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string DataIndex { get; set; } = "";

    [InGameEditable]
    [Serialize("0", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string DefaultData { get; set; } = "";

    private string Get(string index) => datas.TryGetValue(index, out string? value) && value is not null ? value : DefaultData;

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }

        switch (connection.Name)
        {
            case "get_data":
                signal.value = Get(DataIndex);
                item.SendSignal(signal, "signal_out");
                break;
            case "set_index":
                DataIndex = signal.value;
                break;
        }
    }
}
