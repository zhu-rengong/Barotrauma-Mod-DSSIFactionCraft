using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft;

internal static class ClientUtils
{
    public static DynValue GetConnectedClients()
    {
        Script script = LuaCsSetup.Instance.Lua;
        DynValue clients = DynValue.NewTable(script);
        if (GameMain.NetworkMember is { } networkMember)
        {
            foreach (Client client in networkMember.ConnectedClients)
            {
                clients.Table.Append(DynValue.FromObject(script, client));
            }
        }

        return clients;
    }
}
