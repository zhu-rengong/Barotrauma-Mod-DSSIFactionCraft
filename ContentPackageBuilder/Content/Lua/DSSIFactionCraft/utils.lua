local t_insert, t_remove = table.insert, table.remove

---@param character Barotrauma.Character
---@return Barotrauma.Networking.Client?
function DFC.FindOwnerClientByCharacter(character)
    if character then
        for _, client in ipairs(DFC.ClientUtils.GetConnectedClients()) do
            if character.IsClientOwner(client) then
                return client
            end
        end
    end
end

---@param accountId string
---@return Barotrauma.Networking.Client?
function DFC.GetClientByAccountId(accountId)
    for _, client in ipairs(DFC.ClientUtils.GetConnectedClients()) do
        if client.AccountId.StringRepresentation == accountId then
            return client
        end
    end
    return nil
end

---@param accountIds string[]
---@param clientsNeedToCheck? Barotrauma.Networking.Client[]
---@return Barotrauma.Networking.Client[]
function DFC.GetClientListByAccountIds(accountIds, clientsNeedToCheck)
    local clientList = {}
    clientsNeedToCheck = clientsNeedToCheck or DFC.ClientUtils.GetConnectedClients()
    local count = #clientsNeedToCheck
    for _, accountId in ipairs(accountIds) do
        for i = count, 1, -1 do
            if clientsNeedToCheck[i].AccountId.StringRepresentation == accountId then
                t_insert(clientList, t_remove(clientsNeedToCheck, i))
                count = count - 1
                break
            end
        end
    end
    return clientList
end
