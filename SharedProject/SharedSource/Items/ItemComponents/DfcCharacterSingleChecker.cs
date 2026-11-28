using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcCharacterSingleChecker(Item item, ContentXElement element) : ItemComponent(item, element)
{
    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable]
    [Serialize(TargetType.Any, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public TargetType CharacterTargetType { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string CharacterSpeciesNames { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string CharacterGroup { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string CharacterTags { get; set; } = "";

    private readonly record struct EventMessage(string SignalValue, Character Character, Guid Guid, string Name, Identifier SpeciesName, Identifier Group, string[] Tags);

    private readonly Queue<EventMessage> queueMessages = [];

    public override void Update(float deltaTime, Camera cam)
    {
        if (IsMultiplayerClient) { IsActive = false; return; }

        if (!queueMessages.TryDequeue(out EventMessage message))
        {
            IsActive = false;
            return;
        }

        Character character = message.Character;
        item.SendSignal(new Signal(message.SignalValue, sender: character), "signal_out");
        item.SendSignal(new Signal(message.Guid.ToString(), sender: character), "output_guid");
        item.SendSignal(new Signal(message.Name, sender: character), "output_name");
        item.SendSignal(new Signal(message.SpeciesName.Value, sender: character), "output_speciesname");
        item.SendSignal(new Signal(message.Group.Value, sender: character), "output_group");
        item.SendSignal(new Signal(string.Join(',', message.Tags), sender: character), "output_tags");
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }
        if (connection.Name != "signal_in") { return; }
        if (signal.sender is not Character sender) { return; }
        if (!CharacterUtils.Matches(sender, CharacterTargetType, CharacterSpeciesNames, CharacterGroup, CharacterTags)) { return; }

        queueMessages.Enqueue(new(signal.value, sender, CharacterUtils.GetGuid(sender),
            sender.Name, sender.SpeciesName, sender.Group, CharacterUtils.GetTags(sender)));
        IsActive = true;
    }
}
