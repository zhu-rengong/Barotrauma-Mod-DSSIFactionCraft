namespace Barotrauma.DSSIFactionCraft.Items.Components;

[Obsolete]
internal class DfcDataSetter(Item item, ContentXElement element) : ItemComponent(item, element)
{
    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string DataIndex { get; set; } = "";

    private void Set(string index, string value) => DfcDataGetter.Datas[index] = value;

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }

        switch (connection.Name)
        {
            case "set_data":
                Set(DataIndex, signal.value);
                break;
            case "set_index":
                DataIndex = signal.value;
                break;
        }
    }
}
