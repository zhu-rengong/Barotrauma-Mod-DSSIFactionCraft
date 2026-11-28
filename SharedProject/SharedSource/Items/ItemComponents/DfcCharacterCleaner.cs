using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcCharacterCleaner : ItemComponent
{
    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    [InGameEditable(MinValueInt = 1, MaxValueInt = 100)]
    [Serialize(1, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public int ToleranceThreshold { get; set; }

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

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool DespawnRatherThanRemoveDirectly { get; set; }

    private readonly Dictionary<Character, int> tolerance = [];

    private IList<Item>? includes;
    private IList<Item>? excludes;

    public DfcCharacterCleaner(Item item, ContentXElement element) : base(item, element) => IsActive = false;

    public override void Update(float deltaTime, Camera cam)
    {
        includes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionincluded");
        excludes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionexcluded");

        foreach ((Character key, _) in tolerance.ToArray())
        {
            if (key.Removed) { tolerance.Remove(key); }
        }

        List<Character> charactersToRemove = [.. Character.CharacterList.Where(character
            => CharacterUtils.Matches(character, CharacterTargetType, CharacterSpeciesNames, CharacterGroup, CharacterTags)
                && RegionUtils.Contains(character.WorldPosition, includes, excludes))];

        foreach (Character character in charactersToRemove)
        {
            tolerance.TryGetValue(character, out int count);
            if (++count >= ToleranceThreshold)
            {
                tolerance.Remove(character);
                if (DespawnRatherThanRemoveDirectly)
                {
                    character.Despawn();
                }
                else
                {
                    Entity.Spawner.AddEntityToRemoveQueue(character);
                }
            }
            else
            {
                tolerance[character] = count;
            }
        }

        IsActive = false;
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }
        if (connection.Name == "signal_in") { IsActive = true; }
    }
}
