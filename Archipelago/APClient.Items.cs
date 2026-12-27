using System;
using System.Collections.Concurrent;
using Archipelago.MultiClient.Net.Helpers;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Archipelago;

internal static partial class APClient
{
    private static ConcurrentDictionary<string, int> _pendingPermissions = new();
    private static ConcurrentDictionary<long, byte> _pendingTrinkets = new();

    private static long _nextTrinketAttempt;

    // AP's network callback must not call Unity or modify the native save.
    // Both dictionaries are captured by the session that registered this callback.
    private static void OnItemReceived(
        ReceivedItemsHelper helper,
        ConcurrentDictionary<string, int> pendingPermissions,
        ConcurrentDictionary<long, byte> pendingTrinkets)
    {
        if (!helper.Any())
        {
            return;
        }

        var item = helper.DequeueItem();
        Plugin.ModLog.LogInfo(
            $"AP item received: {item.ItemDisplayName} | " +
            $"Item ID: {item.ItemId} | Location: {item.LocationDisplayName} | " +
            $"Location ID: {item.LocationId}");

        if (item.ItemGame != "SCRAPSCRAP")
        {
            return;
        }

        if (TrinketCatalog.ByItemId.ContainsKey(item.ItemId))
        {
            pendingTrinkets.TryAdd(item.ItemId, 0);
            return;
        }

        string permissionId;

        if (item.ItemId == OSUpgradeData.ItemId)
        {
            permissionId = OSUpgradeData.PermissionId;
        }
        else if (UpgradeCatalog.ByItemId.TryGetValue(item.ItemId, out var upgrade))
        {
            permissionId = upgrade.Id;
        }
        else
        {
            // Filler and traps are delivered by APOneTimeItems using the full history.
            return;
        }

        // AP can replay the entire history on reconnect. Count ownership rather
        // than incrementing a local counter so replay cannot duplicate permissions.
        int permissions = 0;

        foreach (var receivedItem in helper.AllItemsReceived)
        {
            if (receivedItem.ItemGame == "SCRAPSCRAP" && receivedItem.ItemId == item.ItemId)
            {
                permissions++;
            }
        }

        pendingPermissions.AddOrUpdate(
            permissionId, permissions, (_, previous) => Math.Max(previous, permissions));
    }

    // Called on the main thread, even at the main menu. Permission updates only
    // change our own dictionary, so they can be ready before the native save loads.
    internal static void ProcessPendingPermissions()
    {
        if (Session == null || RunData == null)
        {
            return;
        }

        foreach (var entry in _pendingPermissions)
        {
            if (_pendingPermissions.TryRemove(entry.Key, out int count))
            {
                UpgradePermissions.SetAllowedLevel(entry.Key, count);
            }
        }
    }

    // Trinkets are native effects: defer until the selected Standard save is ready.
    internal static void ProcessPendingTrinkets()
    {
        if (!APSaveState.IsActive || RunData == null || Session == null ||
            _pendingTrinkets.IsEmpty)
        {
            return;
        }

        long now = Environment.TickCount64;

        if (now < _nextTrinketAttempt)
        {
            return;
        }

        // Failed native grants are retried, not acknowledged as delivered.
        _nextTrinketAttempt = now + 5000;

        foreach (var entry in _pendingTrinkets)
        {
            if (TrinketRewards.TryReceive(entry.Key))
            {
                _pendingTrinkets.TryRemove(entry.Key, out _);
            }
        }
    }
}
