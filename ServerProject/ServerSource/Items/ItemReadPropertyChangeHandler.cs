namespace Barotrauma.DSSIFactionCraft.Items;

internal sealed class ItemReadPropertyChangeHandler : IEventItemReadPropertyChange
{
    private static readonly Identifier mapDevToolTag = "dfc_mapdevtool".ToIdentifier();

    public static readonly ItemReadPropertyChangeHandler Instance = new();

    private ItemReadPropertyChangeHandler() { }

    public bool? OnItemReadPropertyChange(Item item, SerializableProperty property, object parentObject, bool allowEditing, Client sender)
        => item.HasTag(mapDevToolTag) ? true : null;
}
