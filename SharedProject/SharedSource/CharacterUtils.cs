namespace Barotrauma.DSSIFactionCraft;

internal static class CharacterUtils
{
    [Flags]
    public enum TargetType
    {
        None = 0x001,
        Human = 0x002,
        Monster = 0x004,
        Pet = 0x008,
        Team1 = 0x010,
        Team2 = 0x020,
        FriendlyNPC = 0x40,
        Alive = 0x080,
        Dead = 0x100,
        OnlyIndoor = 0x200,
        Any = Human | Monster | Pet | Team1 | Team2 | FriendlyNPC | Alive | Dead
    }

    private static readonly Dictionary<Character, Guid> guids = [];
    private static readonly Dictionary<Character, HashSet<string>> tags = [];

    public static Guid GetGuid(Character character)
    {
        foreach ((Character key, _) in guids.ToArray())
        {
            if (key.Removed) { guids.Remove(key); }
        }

        if (guids.TryGetValue(character, out Guid value)) { return value; }

        value = Guid.NewGuid();
        guids.Add(character, value);
        return value;
    }

    private static void RemoveRemovedTags()
    {
        foreach ((Character key, _) in tags.ToArray())
        {
            if (key.Removed) { tags.Remove(key); }
        }
    }

    public static void AddTags(Character character, string[] tagsToAdd)
    {
        RemoveRemovedTags();
        if (!tags.TryGetValue(character, out HashSet<string>? characterTags))
        {
            characterTags = [];
            tags.Add(character, characterTags);
        }

        foreach (string tag in tagsToAdd) { characterTags.Add(tag); }
    }

    public static string[] GetTags(Character character)
    {
        RemoveRemovedTags();
        return tags.TryGetValue(character, out HashSet<string>? characterTags) ? [.. characterTags] : [];
    }

    public static bool Matches(Character character, TargetType targetType, string speciesNames, string group, string tags)
    {
        if (!targetType.HasFlag(TargetType.Human) && character.IsHuman) { return false; }
        if (!targetType.HasFlag(TargetType.Pet) && character.IsPet) { return false; }
        if (!targetType.HasFlag(TargetType.Monster) && !character.IsHuman && !character.IsPet) { return false; }
        if (!targetType.HasFlag(TargetType.Team1) && character.TeamID == CharacterTeamType.Team1) { return false; }
        if (!targetType.HasFlag(TargetType.Team2) && character.TeamID == CharacterTeamType.Team2) { return false; }
        if (!targetType.HasFlag(TargetType.FriendlyNPC) && character.TeamID == CharacterTeamType.FriendlyNPC) { return false; }
        if (!targetType.HasFlag(TargetType.Alive) && !character.IsDead) { return false; }
        if (!targetType.HasFlag(TargetType.Dead) && character.IsDead) { return false; }
        if (targetType.HasFlag(TargetType.OnlyIndoor) && character.CurrentHull == null) { return false; }

        if (!speciesNames.IsNullOrEmpty())
        {
            Identifier[] allSpecies = [.. speciesNames.Split(',').Select(static s => s.Trim().ToIdentifier())];
            if (!allSpecies.Any(s => s == character.SpeciesName)) { return false; }
        }

        if (!group.IsNullOrEmpty() && character.Group != group.ToIdentifier()) { return false; }

        if (!tags.IsNullOrEmpty())
        {
            string[] tagArray = tags.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (!GetTags(character).Any(tag => tagArray.Contains(tag))) { return false; }
        }

        return true;
    }
}
