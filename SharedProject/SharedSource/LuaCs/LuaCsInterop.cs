using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Networking;

internal static class LuaCsInterop
{
    public static Closure? GetLocalizedText
        =>
            LuaCsSetup.Instance.Lua.Globals.RawGet("Lub", "Localization") is DynValue { Type: DataType.Table } l10n
            && l10n.Table.MetaTable is Table metaTable
            && metaTable.RawGet("__call") is DynValue { Type: DataType.Function } call
                ? call.Function
                : null;
}
