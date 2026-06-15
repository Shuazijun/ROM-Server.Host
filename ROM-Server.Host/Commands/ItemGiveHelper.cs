using CandideServer;
using CandideServer.Server;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using Shared.Data;

namespace ROMServer.Host.Commands;

internal static class ItemGiveHelper
{
    public const int DefaultAmount = 1;

    public static bool TryGive(ServerJoinedPlayerModel target, string itemId, int amount, out string? error)
    {
        error = null;

        if (amount <= 0)
        {
            error = "数量须大于 0.";
            return false;
        }

        if (ItemDataBase.GetItemDataOrNull(itemId) == null)
        {
            error = $"未知物品 ID: {itemId}";
            return false;
        }

        if (!TryResolveInventoryId(target, out var inventoryId, out error))
            return false;

        if (!ServerGameState.TryGetInventory(inventoryId, out _))
        {
            error = "玩家背包未加载, 请重新登录后再试.";
            Console.WriteLine(
                $"[ROM-Server] give failed: inventory missing {inventoryId} (player {target.Id})");
            return false;
        }

        if (!SimpleInventoryServerManager.TryAddItemAmounts(
                inventoryId,
                itemId,
                amount,
                auraId: null,
                allowPartialStack: true,
                targetSlotIndex: null,
                ignoreInventoryFilter: true))
        {
            error = "背包已满或无法添加物品.";
            Console.WriteLine(
                $"[ROM-Server] give failed: {itemId} x{amount} -> inventory {inventoryId} (player {target.Id})");
            return false;
        }

        Console.WriteLine(
            $"[ROM-Server] give ok: {itemId} x{amount} -> {target.CharacterModel.Character.Name} (player {target.Id})");
        return true;
    }

    public static bool TryParseAmount(string? text, out int amount, out string? error)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            amount = DefaultAmount;
            error = null;
            return true;
        }

        if (!int.TryParse(text, out amount))
        {
            error = "数量须为整数.";
            return false;
        }

        if (amount <= 0)
        {
            error = "数量须大于 0.";
            return false;
        }

        error = null;
        return true;
    }

    private static bool TryResolveInventoryId(
        ServerJoinedPlayerModel target,
        out Guid inventoryId,
        out string? error)
    {
        error = null;
        inventoryId = Guid.Empty;

        var entityId = target.CharacterModel.Character.EntityId;
        if (ServerGameState.TryGetPlayerCharacter(entityId, out var character))
        {
            inventoryId = character.Character.CharacterInventoryModel.InventoryId;
            return true;
        }

        inventoryId = target.CharacterModel.Character.CharacterInventoryModel.InventoryId;
        if (inventoryId == Guid.Empty)
        {
            error = "找不到玩家背包.";
            return false;
        }

        return true;
    }
}
