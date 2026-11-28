using Barotrauma.LuaCs.Events;
using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcEventCharacterDeath : ItemComponent
{
    private sealed class EventCharacterDeath : IEventCharacterDeath
    {
        public void OnCharacterDeath(Character character, Affliction causeOfDeathAffliction, CauseOfDeathType causeOfDeathType)
        {
            triggers.RemoveAll(trigger => trigger.item.Removed);
            if (triggers.Count == 0) { return; }

            foreach (DfcEventCharacterDeath trigger in triggers)
            {
                Queue<EventMessage> queueMessage = [];

                if (CharacterUtils.Matches(character, trigger.DeathTargetType, trigger.DeathSpeciesNames, trigger.DeathGroup, trigger.DeathTags))
                {
                    EnqueueEventMessage(character, "dead");
                }

                if (character.CauseOfDeath?.Killer is Character killer
                    && CharacterUtils.Matches(killer, trigger.KillerTargetType, trigger.KillerSpeciesNames, trigger.KillerGroup, trigger.KillerTags))
                {
                    EnqueueEventMessage(killer, "killer");
                }

                if (queueMessage.Count == 0) { continue; }

                trigger.queueQueueMessage.Enqueue(queueMessage);
                trigger.IsActive = true;

                void EnqueueEventMessage(Character target, string type)
                    => queueMessage.Enqueue(new(target, CharacterUtils.GetGuid(target),
                        target.Name, target.SpeciesName, target.Group, CharacterUtils.GetTags(target), type));
            }
        }
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private static readonly List<DfcEventCharacterDeath> triggers = [];

    [InGameEditable]
    [Serialize(TargetType.Any, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public TargetType DeathTargetType { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string DeathSpeciesNames { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string DeathGroup { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string DeathTags { get; set; } = "";

    [InGameEditable]
    [Serialize(TargetType.Any, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public TargetType KillerTargetType { get; set; }

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string KillerSpeciesNames { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string KillerGroup { get; set; } = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string KillerTags { get; set; } = "";

    private readonly record struct EventMessage(Character Character, Guid Guid, string Name, Identifier SpeciesName, Identifier Group, string[] Tags, string Type);

    private readonly Queue<Queue<EventMessage>> queueQueueMessage = [];

    static DfcEventCharacterDeath()
    {
        if (IsMultiplayerClient) { return; }

        triggers = [];
        Plugin.Subscribe<IEventCharacterDeath>(new EventCharacterDeath());
    }

    public DfcEventCharacterDeath(Item item, ContentXElement element) : base(item, element)
    {
        if (IsMultiplayerClient) { return; }
        triggers.Add(this);
    }

    public override void Update(float deltaTime, Camera cam)
    {
        if (IsMultiplayerClient) { IsActive = false; return; }

        if (!queueQueueMessage.TryDequeue(out Queue<EventMessage>? queueMessage))
        {
            IsActive = false;
            return;
        }

        while (queueMessage.TryDequeue(out EventMessage message))
        {
            Character character = message.Character;
            string type = message.Type;
            item.SendSignal(new Signal(message.Guid.ToString(), sender: character), $"output_{type}_guid");
            item.SendSignal(new Signal(message.Name, sender: character), $"output_{type}_name");
            item.SendSignal(new Signal(message.SpeciesName.Value, sender: character), $"output_{type}_speciesname");
            item.SendSignal(new Signal(message.Group.Value, sender: character), $"output_{type}_group");
            item.SendSignal(new Signal(string.Join(',', message.Tags), sender: character), $"output_{type}_tags");
        }
    }
}
