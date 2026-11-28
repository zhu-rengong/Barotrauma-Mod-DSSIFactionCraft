using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcAddOrRemoveJob(Item item, ContentXElement element) : ItemComponent(item, element)
{
    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private string[] factions = [];

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Factions
    {
        get => string.Join(',', factions);
        set => factions = value.Split(',', StringSplitOptions.RemoveEmptyEntries);
    }

    private string[] jobs = [];

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Jobs
    {
        get => string.Join(',', jobs);
        set => jobs = value.Split(',', StringSplitOptions.RemoveEmptyEntries);
    }

    private static Table Globals => LuaCsSetup.Instance.Lua.Globals;

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }
        if (connection.Name != "signal_in") { return; }

        try
        {
            if (Globals.Get("DFC", "Loaded") is not { } dfc || dfc.IsNil()) { return; }

            Table factionClass = Globals.Get("Class").Function.Call(DynValue.NewString("dfc.faction")).Tuple[0].Table;
            Closure addJob = factionClass.Get("addJob").Function;
            Closure removeJob = factionClass.Get("removeJob").Function;
            Closure jobAction = signal.value == "0" ? removeJob : addJob;

            foreach (string factionIdentifier in factions)
            {
                if (dfc.Table.Get("factions", factionIdentifier) is not { Type: DataType.Table } factionValue) { continue; }

                foreach (string job in jobs)
                {
                    jobAction.Call(factionValue, job);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.LoggerService.HandleException(ex, "signal_in");
        }
    }
}
