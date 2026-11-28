using Barotrauma.Networking;
using MoonSharp.Interpreter;

namespace Barotrauma.DSSIFactionCraft.Networking;

internal sealed class DfcRespawnManager
{
    private sealed class FactionState(string factionIdentifier)
    {
        public readonly string Identifier = factionIdentifier;
        public DateTime RespawnTime;
        public bool RespawnCountdownStarted;

        public bool AllowRespawn => LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions
            && factions.Table.RawGet(Identifier) is DynValue { Type: DataType.Table } faction
            && faction.Table.RawGet("allowRespawn") is DynValue { Type: DataType.Boolean, Boolean: true };

        public float RespawnIntervalMultiplier => LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions
            && factions.Table.RawGet(Identifier) is DynValue { Type: DataType.Table } faction
            && faction.Table.RawGet("respawnIntervalMultiplier") is DynValue { Type: DataType.Number } multiplier
                ? Convert.ToSingle(multiplier.Number)
                : 1.0f;

        public Closure? GetRespawnLimitPerTime => LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions
            && factions.Table.RawGet(Identifier) is DynValue { Type: DataType.Table } faction
            && faction.Table.Get("getRespawnLimitPerTime") is DynValue { Type: DataType.Function } closure
                ? closure.Function
                : null;

        public int NumberOfParticipatorsByKeyEvenIfNil => LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions
            && factions.Table.RawGet(Identifier) is DynValue { Type: DataType.Table } faction
            && faction.Table.Get("tryGetParticipatorsByKeyEvenIfNil") is DynValue { Type: DataType.Function } closure
            && closure.Function.Call(faction) is DynValue { Type: DataType.Table } participators
                ? participators.Table.Length
                : -1;

        public Closure? OverrideStartRespawningMessage => LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions
            && factions.Table.RawGet(Identifier) is DynValue { Type: DataType.Table } faction
            && faction.Table.Get("overrideStartRespawningMessage") is DynValue { Type: DataType.Function } closure
                ? closure.Function
                : null;

        public Closure? OverrideRespawnedMessage => LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions
            && factions.Table.RawGet(Identifier) is DynValue { Type: DataType.Table } faction
            && faction.Table.Get("overrideRespawnedMessage") is DynValue { Type: DataType.Function } closure
                ? closure.Function
                : null;
    }

    private readonly Dictionary<string, FactionState> factionStates = [];
    private readonly List<DynValue> respawnedClientAccountIds = [];

    public void Update()
    {
        if (GameMain.GameSession is { RoundDuration: < 3.0f }) { return; }

        if (LuaAccessHelper.Factions is DynValue { Type: DataType.Table } factions)
        {
            foreach (DynValue key in factions.Table.Keys)
            {
                if (key is not { Type: DataType.String }) { continue; }
                factionStates.TryAdd(key.String, new FactionState(key.String));
            }
        }

        if (factionStates.Count == 0) { return; }
        if (LuaAccessHelper.DeathTime is not DynValue { Type: DataType.Table } deathTimeValue) { return; }
        if (LuaAccessHelper.JoinedFaction is not DynValue { Type: DataType.Table } joinedFactionValue) { return; }

        Table deathTimeTable = deathTimeValue.Table;
        Table joinedFactionTable = joinedFactionValue.Table;

        foreach (FactionState factionState in factionStates.Values)
        {
            if (!factionState.AllowRespawn) { continue; }

            bool shouldStartCountdown = deathTimeTable.Pairs.Any(WaitForRespawn);

            bool WaitForRespawn(TablePair deathTimePair)
                => deathTimePair.Key is DynValue { Type: DataType.String } clientAccountId
                    && joinedFactionTable.RawGet(clientAccountId.String) is DynValue { Type: DataType.Table } faction
                    && faction.Table.RawGet("identifier") is DynValue { Type: DataType.String } identifier
                    && identifier.String == factionState.Identifier;

            if (factionState.RespawnCountdownStarted)
            {
                if (!shouldStartCountdown)
                {
                    factionState.RespawnCountdownStarted = false;
                }
            }
            else if (shouldStartCountdown)
            {
                factionState.RespawnCountdownStarted = true;
                factionState.RespawnTime = DateTime.Now + new TimeSpan(0, 0, 0, 0,
                    (int)(GameMain.Server.ServerSettings.RespawnInterval * 1000.0f * factionState.RespawnIntervalMultiplier));

                float timeLeft = MathF.Ceiling((float)(factionState.RespawnTime - DateTime.Now).TotalSeconds);
                string? countdownText;

                if (factionState.OverrideStartRespawningMessage is { } overrideStartRespawningMessage)
                {
                    countdownText = overrideStartRespawningMessage.Call(
                        DynValue.NewString(factionState.Identifier),
                        DynValue.NewString(GetFactionDisplayName(factionState)),
                        DynValue.NewNumber(timeLeft)) is DynValue { Type: DataType.String } result
                            ? result.String
                            : null;
                }
                else
                {
                    countdownText = TextManager.GetWithVariables(
                        "dfc.respawningin",
                        ("[faction]", GetFactionDisplayName(factionState)),
                        ("[time]", ToolBox.SecondsToReadableTime(timeLeft))).Value;
                }

                if (countdownText is not null)
                {
                    GameMain.Server.SendChatMessage(countdownText, ChatMessageType.Server);
                }
            }

            if (!factionState.RespawnCountdownStarted || DateTime.Now <= factionState.RespawnTime) { continue; }

            factionState.RespawnCountdownStarted = false;

            bool respawned = false;
            respawnedClientAccountIds.Clear();

            void TryRespawn(TablePair deathTimePair)
            {
                if (!WaitForRespawn(deathTimePair)) { return; }

                string clientAccountId = deathTimePair.Key.String;
                deathTimeTable.Remove(clientAccountId);
                respawnedClientAccountIds.Add(DynValue.NewString(clientAccountId));
                respawned = true;
            }

            if (factionState.GetRespawnLimitPerTime is { } getRespawnLimitPerTime
                && getRespawnLimitPerTime.Call(
                    DynValue.NewString(factionState.Identifier),
                    DynValue.NewNumber(deathTimeTable.Pairs.Count(WaitForRespawn)),
                    DynValue.NewNumber(factionState.NumberOfParticipatorsByKeyEvenIfNil)) is DynValue { Type: DataType.Number } limitValue
                && Math.Truncate(limitValue.Number) == limitValue.Number
                && Convert.ToInt32(limitValue.Number) is int limit
                && limit > -1)
            {
                TablePair[] pairs = [.. deathTimeTable.Pairs];
                Array.Sort(pairs, (p1, p2)
                    => deathTimeTable.RawGet(p1.Value) is DynValue { Type: DataType.Number } first
                        && deathTimeTable.RawGet(p2.Value) is DynValue { Type: DataType.Number } second
                            ? first.Number.CompareTo(second.Number)
                            : 0);

                foreach (TablePair pair in pairs.Take(limit))
                {
                    TryRespawn(pair);
                }
            }
            else
            {
                foreach (TablePair pair in deathTimeTable.Pairs.ToArray())
                {
                    TryRespawn(pair);
                }
            }

            string? respawnText;

            if (factionState.OverrideRespawnedMessage is { } overrideRespawnedMessage)
            {
                respawnText = overrideRespawnedMessage.Call(
                    DynValue.NewString(factionState.Identifier),
                    DynValue.NewString(GetFactionDisplayName(factionState)),
                    DynValue.NewTable(overrideRespawnedMessage.OwnerScript, [.. respawnedClientAccountIds])) is DynValue { Type: DataType.String } result
                        ? result.String
                        : null;
            }
            else if (respawned)
            {
                IEnumerable<string> clientNames = respawnedClientAccountIds
                    .Select(accountId => GameMain.Server.ConnectedClients.FirstOrDefault(client
                        => client.AccountId.TryUnwrap(out AccountId? clientAccountId)
                            && clientAccountId is { } account
                            && account.StringRepresentation == accountId.String) is Client client
                                ? NetworkMember.ClientLogName(client)
                                : null)
                    .OfType<string>();

                respawnText = TextManager.GetWithVariables("dfc.respawned",
                    ("[faction]", GetFactionDisplayName(factionState)),
                    ("[clientNames]", string.Join(',', clientNames))).Value;
            }
            else
            {
                respawnText = null;
            }

            if (respawnText is not null)
            {
                GameMain.Server.SendChatMessage(respawnText, ChatMessageType.Server);
            }
        }
    }

    private static string GetFactionDisplayName(FactionState factionState)
    {
        if (LuaCsInterop.GetLocalizedText is { } getLocalizedText
            && getLocalizedText.Call(
                DynValue.Nil,
                DynValue.NewTable(getLocalizedText.OwnerScript,
                    DynValue.NewString("FactionDisplayName"),
                    DynValue.NewString(factionState.Identifier))) is DynValue { Type: DataType.Table } result
            && result.Table.RawGet("altvalue") is DynValue { Type: DataType.String } factionDisplayName)
        {
            return factionDisplayName.String;
        }

        return factionState.Identifier;
    }
}
