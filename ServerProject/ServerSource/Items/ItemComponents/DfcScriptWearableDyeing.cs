namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal partial class DfcScriptWearableDyeing
{
    private readonly record struct EventMessage(Item EquippedItem, SerializableProperty SpriteColor, SerializableProperty InventoryIconColor);

    private readonly Queue<EventMessage> queueMessages = [];

    public override void Update(float deltaTime, Camera cam)
    {
        if (!queueMessages.TryDequeue(out EventMessage message))
        {
            IsActive = false;
            return;
        }

        if (message.EquippedItem.Removed) { return; }

        GameMain.NetworkMember.CreateEntityEvent(message.EquippedItem, new Item.ChangePropertyEventData(message.SpriteColor, message.EquippedItem));
        GameMain.NetworkMember.CreateEntityEvent(message.EquippedItem, new Item.ChangePropertyEventData(message.InventoryIconColor, message.EquippedItem));
    }
}
