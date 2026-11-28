namespace Barotrauma.DSSIFactionCraft;

internal static class ItemUtils
{
    public static string[][] ParseMatcherPattern(string pattern)
        => !pattern.IsNullOrEmpty()
            ? [.. pattern.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(static group => group.Split('|', StringSplitOptions.RemoveEmptyEntries))]
            : [];

    public static bool Matches(Item item, string[][] includes, string[][] excludes)
    {
        bool MatchesByItem(string tag)
        {
            Identifier identifier = tag.ToIdentifier();
            return item.HasTag(identifier) || item.Prefab.Identifier == identifier;
        }

        if (excludes is { Length: > 0 } && excludes.Any(group => group.All(MatchesByItem))) { return false; }
        if (includes is not { Length: > 0 }) { return true; }
        return includes.Any(group => group.All(MatchesByItem));
    }
}
