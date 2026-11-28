namespace Barotrauma.DSSIFactionCraft;

internal static class RegionUtils
{
    public static List<Item> GetFromLinkedTo(Item item, string identifier)
        => [.. item.linkedTo.OfType<Item>().Where(linked => linked.Prefab.Identifier == identifier.ToIdentifier())];

    public static bool Contains(Vector2 worldPos, IList<Item> includes, IList<Item> excludes)
    {
        double x = worldPos.X, y = worldPos.Y;

        bool Contains(Rectangle rect) => x > rect.X && x < rect.X + rect.Width && y < rect.Y && y > rect.Y - rect.Height;

        if (excludes is { Count: > 0 } && excludes.Any(item => Contains(item.WorldRect))) { return false; }
        if (includes is not { Count: > 0 }) { return true; }
        return includes.Any(item => Contains(item.WorldRect));
    }
}
