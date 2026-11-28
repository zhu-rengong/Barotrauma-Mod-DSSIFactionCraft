namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal interface IDfcTaggable
{
    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    string CharacterTags { get; set; }
}
