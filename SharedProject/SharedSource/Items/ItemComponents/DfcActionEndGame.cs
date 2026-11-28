namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcActionEndGame(Item item, ContentXElement element) : ItemComponent(item, element)
{
    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (GameMain.NetworkMember?.IsClient ?? false) { return; }
        if (connection.Name != "signal_in") { return; }

        LuaCsSetup.Instance.Timer.Wait(EndGame, 0);

        static void EndGame(params object[] args)
        {
#if SERVER
            GameMain.Server.EndGame();
#else
            GameMain.GameSession?.EndRound("");
#endif
        }
    }
}
