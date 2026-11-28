using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcAddOrRemoveGear(Item item, ContentXElement element) : ItemComponent(item, element)
{
    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private string[] jobs = [];

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Jobs
    {
        get => string.Join(',', jobs);
        set => jobs = value.Split(',', StringSplitOptions.RemoveEmptyEntries);
    }

    private string[] gears = [];

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Gears
    {
        get => string.Join(',', gears);
        set => gears = value.Split(',', StringSplitOptions.RemoveEmptyEntries);
    }

    private static Table Globals => LuaCsSetup.Instance.Lua.Globals;

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }
        if (connection.Name != "signal_in") { return; }

        try
        {
            if (Globals.Get("DFC", "Loaded") is not { } dfc || dfc.IsNil()) { return; }

            Table jobClass = Globals.Get("Class").Function.Call(DynValue.NewString("dfc.job")).Tuple[0].Table;
            Closure addGear = jobClass.Get("addGear").Function;
            Closure removeGear = jobClass.Get("removeGear").Function;
            Closure gearAction = signal.value == "0" ? removeGear : addGear;

            foreach (string jobIdentifier in jobs)
            {
                if (dfc.Table.Get("jobs", jobIdentifier) is not { Type: DataType.Table } jobValue) { continue; }

                foreach (string gear in gears)
                {
                    gearAction.Call(jobValue, gear);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.LoggerService.HandleException(ex, "signal_in");
        }
    }
}
