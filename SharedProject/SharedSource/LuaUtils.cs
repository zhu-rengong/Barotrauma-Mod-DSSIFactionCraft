using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft;

internal static class LuaUtils
{
    public static DynValue SplitToTable(string value, char separator, StringSplitOptions options = StringSplitOptions.None)
    {
        DynValue dynValue = DynValue.NewTable(LuaCsSetup.Instance.Lua);
        foreach (string part in value.Split(separator, options))
        {
            dynValue.Table.Append(DynValue.NewString(part));
        }

        return dynValue;
    }
}
