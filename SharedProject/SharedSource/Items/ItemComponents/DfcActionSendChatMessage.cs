using Barotrauma.Networking;
using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcActionSendChatMessage(Item item, ContentXElement element) : ItemComponent(item, element)
{
    public enum SenderReceiverRelationType
    {
        None,
        OnlySameTeam,
        OnlyDiffTeam
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable]
    [Serialize(false, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool OnlySenderReceivable { get; set; }

    [InGameEditable]
    [Serialize(SenderReceiverRelationType.None, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public SenderReceiverRelationType SenderReceiverRelation { get; set; }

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
    [Serialize(TargetType.Any, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public TargetType ReceiverTargetType { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string ReceiverSpeciesNames { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string ReceiverGroup { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string ReceiverTags { get; set; } = "";

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool SpectatorReceivable { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool SpectatorOnlyReceivable { get; set; }

    private IList<Item>? includes;
    private IList<Item>? excludes;

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = false;
        if (IsMultiplayerClient) { return; }
        includes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionincluded");
        excludes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionexcluded");
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }
        if (connection.Name != "signal_in") { return; }

        Character sender = signal.sender;
        if (sender is not null && !CharacterUtils.Matches(sender, SenderTargetType, SenderSpeciesNames, SenderGroup, SenderTags)) { return; }

#if SERVER
        IEnumerable<Client> viableReceivers = GameMain.Server.ConnectedClients.Where(client =>
        {
            if (SpectatorReceivable && client.Spectating) { return true; }
            if (SpectatorOnlyReceivable && client.SpectateOnly) { return true; }
            if (client.Character is not Character receiver) { return false; }
            if (!RelationMatches(receiver)) { return false; }
            if (!CharacterUtils.Matches(receiver, ReceiverTargetType, ReceiverSpeciesNames, ReceiverGroup, ReceiverTags)) { return false; }
            if (OnlySenderReceivable && receiver != sender) { return false; }
            return true;
        });

        foreach (Client client in viableReceivers)
        {
            GameMain.Server.SendDirectChatMessage(signal.value, client, ChatMessageType.Default);
        }
#elif CLIENT
        if (Character.Controlled is Character controlled)
        {
            if (!RelationMatches(controlled)) { return; }
            if (!CharacterUtils.Matches(controlled, ReceiverTargetType, ReceiverSpeciesNames, ReceiverGroup, ReceiverTags)) { return; }
            if (OnlySenderReceivable && controlled != sender) { return; }
        }
        else if (!SpectatorReceivable)
        {
            return;
        }

        GameMain.GameSession?.CrewManager?.ChatBox.AddMessage(
            ChatMessage.Create("", signal.value, ChatMessageType.Default, null));
#endif

        bool RelationMatches(Character receiver)
            => SenderReceiverRelation switch
            {
                SenderReceiverRelationType.OnlySameTeam => sender is null || sender.TeamID == receiver.TeamID,
                SenderReceiverRelationType.OnlyDiffTeam => sender is null || sender.TeamID != receiver.TeamID,
                _ => true
            };
    }
}
