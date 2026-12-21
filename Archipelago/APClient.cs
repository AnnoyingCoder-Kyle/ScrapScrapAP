using System;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;

namespace ScrapScrapAP.Archipelago;

using ScrapScrapAP.Data;

internal static class APClient
{
    internal static ArchipelagoSession Session { get; private set; } = null!;

    internal static void Connect(
        string server, string game, string slot, string password)
    {
        Plugin.ModLog.LogInfo($"Connecting to {server} as {slot}...");

        try
        {
            var session = ArchipelagoSessionFactory.CreateSession(server);
            session.Items.ItemReceived += OnItemReceived;
            LoginResult result = session.TryConnectAndLogin(
                game,
                slot,
                ItemsHandlingFlags.AllItems,
                password: password
            );

            if (result is LoginFailure failure)
            {
                foreach (string error in failure.Errors)
                {
                    Plugin.ModLog.LogError(error);
                }

                return;
            }

            Session = session;

            Plugin.ModLog.LogInfo("Connected to Archipelago successfully!");
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Connection failed: {ex.Message}");
        }
    }
    private static void OnItemReceived(ReceivedItemsHelper helper)
    {
        if (!helper.Any())
        {
            return;
        }

        var item = helper.DequeueItem();

        Plugin.ModLog.LogInfo(
            $"AP item received: {item.ItemDisplayName} | " +
            $"Item ID: {item.ItemId} | " +
            $"Location: {item.LocationDisplayName} | " +
            $"Location ID: {item.LocationId}"
        );

        if (item.ItemGame != "SCRAPSCRAP")
        {
            return;
        }

        string permissionId;

        if (item.ItemId == OSUpgradeData.ItemId)
        {
            permissionId = OSUpgradeData.PermissionId;
        }
        else if (UpgradeCatalog.ByItemId.TryGetValue(
            item.ItemId, out var upgrade))
        {
            permissionId = upgrade.Id;
        }
        else
        {
            return;
        }

        int permissions = 0;

        foreach (var receivedItem in helper.AllItemsReceived)
        {
            if (receivedItem.ItemGame == "SCRAPSCRAP" &&
                receivedItem.ItemId == item.ItemId)
            {
                permissions++;
            }
        }

        UpgradePermissions.SetAllowedLevel(
            permissionId,
            permissions
        );
    }
    internal static void SendLocation(long locationId)
    {
        // Ensure AP is active for this game session.
        if (!APSaveState.IsActive)
        {
            return;
        }

        var session = Session;

        // Ensure we have a connected session.
        if (session == null || !session.Socket.Connected)
        {
            Plugin.ModLog.LogWarning(
                $"Cannot send location {locationId}: Not connected."
            );

            return;
        }

        // Ignore locations not enabled in this seed.
        if (!session.Locations.AllLocations.Contains(locationId))
        {
            return;
        }

        // Ignore locations already checked.
        if (session.Locations.AllLocationsChecked.Contains(locationId))
        {
            return;
        }

        try
        {
            session.Locations.CompleteLocationChecks(locationId);

            Plugin.ModLog.LogInfo(
                $"Submitted AP location: {locationId}"
            );
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError(
                $"Failed to send location: {ex.Message}"
            );
        }
    }
}