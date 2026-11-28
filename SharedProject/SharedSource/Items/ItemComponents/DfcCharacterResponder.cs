using Barotrauma.LuaCs.Events;
using MoonSharp.Interpreter;
using TargetType = Barotrauma.DSSIFactionCraft.CharacterUtils.TargetType;

namespace Barotrauma.DSSIFactionCraft.Items.Components;

internal class DfcCharacterResponder(Item item, ContentXElement element) : ItemComponent(item, element)
{
    private sealed class EventRoundStarted : IEventRoundStarted
    {
        public void OnRoundStart() => groupTriggers = [];
    }

    private static bool IsMultiplayerClient => GameMain.NetworkMember?.IsClient ?? false;

    private string chunk = "";

    [InGameEditable]
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Chunk
    {
        get => chunk;
        set
        {
            if (chunk == value) { return; }
            chunk = value;
            if (!IsMultiplayerClient && !chunk.IsNullOrEmpty()) { TryLoadChunk(); }
        }
    }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool CanResponse { get; set; }

    [InGameEditable]
    [Serialize(true, IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public bool ApplyToSender { get; set; }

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
    [Serialize("", IsPropertySaveable.Yes, alwaysUseInstanceValues: true, translationTextTag: "sp.")]
    public string Group { get; set; } = "";

    private static Dictionary<string, List<Character>> groupTriggers = [];

    private Closure? responseCallback;

    private IList<Item>? includes;
    private IList<Item>? excludes;

    static DfcCharacterResponder()
    {
        if (IsMultiplayerClient) { return; }
        Plugin.Subscribe<IEventRoundStarted>(new EventRoundStarted());
    }

    public bool TryLoadChunk()
    {
        try
        {
            DynValue dynValue = LuaCsSetup.Instance.Lua.DoString(chunk);
            if (dynValue.Type != DataType.Function)
            {
                throw new ArgumentException($"Failed to parse chunk for {item}, expected a 'Function' as returned value, but got {dynValue}!");
            }

            responseCallback = dynValue.Function;
            return true;
        }
        catch (Exception e)
        {
            Plugin.LoggerService.HandleException(e);
            responseCallback = null;
            return false;
        }
    }

    public bool Matches(Character character)
        => CharacterUtils.Matches(character, CharacterTargetType, CharacterSpeciesNames, CharacterGroup, CharacterTags);

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (IsMultiplayerClient) { return; }

        switch (connection.Name)
        {
            case "signal_in":
                if (responseCallback is null || !CanResponse) { return; }

                List<Character> charactersToApply = [];
                if (ApplyToSender && signal.sender is Character sender && Matches(sender))
                {
                    charactersToApply.Add(sender);
                }

                includes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionincluded");
                excludes ??= RegionUtils.GetFromLinkedTo(item, "dfc_regionexcluded");
                if (includes.Count > 0 || excludes.Count > 0)
                {
                    charactersToApply.AddRange(Character.CharacterList.Where(character
                        => Matches(character) && RegionUtils.Contains(character.WorldPosition, includes, excludes)));
                }

                foreach (Character character in charactersToApply)
                {
                    if (!Group.IsNullOrEmpty())
                    {
                        if (!groupTriggers.TryGetValue(Group, out List<Character>? triggers))
                        {
                            triggers = [];
                            groupTriggers.Add(Group, triggers);
                        }

                        triggers.RemoveAll(trigger => trigger.Removed);
                        if (triggers.Contains(character)) { continue; }
                        triggers.Add(character);
                    }

                    try
                    {
                        responseCallback.Call(character);
                    }
                    catch (Exception e)
                    {
                        Plugin.LoggerService.LogError($"Error in {item}::{nameof(responseCallback)}, chunk:\r\n{Chunk}");
                        Plugin.LoggerService.HandleException(e);
                    }
                }

                break;
            case "toggle":
                CanResponse = !CanResponse;
                break;
            case "set_state":
                CanResponse = signal.value != "0";
                break;
        }
    }
}
