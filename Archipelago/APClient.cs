using System;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;

using ScrapScrapAP.Data;
namespace ScrapScrapAP.Archipelago;

internal static class APClient
{
    private static volatile ConcurrentDictionary<long, byte>
    _pendingTrinkets = new();

    private static long _nextTrinketAttempt;

    internal static bool HasPendingTrinkets =>
        !_pendingTrinkets.IsEmpty;
    internal static ArchipelagoSession Session { get; private set; } = null!;
    internal static APRunIdentity RunIdentity
    { get; private set; } = null!;
    internal static APRunData RunData
    { get; private set; } = null!;
    internal static APGoalSettings GoalSettings
    { get; private set; } = null!;
    internal static APUpgradeMode UpgradeMode
    {
        get; private set;
    } = APUpgradeMode.ProgressivePermission;

    internal static void LoadUpgradeMode(APRunData data)
    {
        UpgradeMode = data.UpgradeMode == APUpgradeMode.OsOnly
            ? APUpgradeMode.OsOnly
            : APUpgradeMode.ProgressivePermission;

        Plugin.ModLog.LogInfo(
            $"AP Upgrade Mode: {UpgradeMode}"
        );
    }

    internal static void Connect(
        string server, string game, string slot, string password)
    {
        Plugin.ModLog.LogInfo($"Connecting to {server} as {slot}...");

        try
        {
            var session = ArchipelagoSessionFactory.CreateSession(server);
            var pendingPermissions =
            new ConcurrentDictionary<string, int>();
            var pendingTrinkets = new ConcurrentDictionary<long, byte>();
            session.Items.ItemReceived += helper =>
                OnItemReceived(
                    helper,
                    session,
                    pendingPermissions,
                    pendingTrinkets
                );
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

            if (result is not LoginSuccessful success)
            {
                return;
            }

            if (!APGoalSettings.TryRead(
                success, out var goalSettings))
            {
                Plugin.ModLog.LogError(
                    "Invalid or missing SCRAPSCRAP goal settings. " +
                    "Please generate a seed using the latest APWorld."
                );

                _ = session.Socket.DisconnectAsync();

                return;
            }

            var upgradeMode = APUpgradeMode.ProgressivePermission;

            if (success.SlotData.TryGetValue(
                "upgrade_mode", out var rawMode))
            {
                if (rawMode == null ||
                    !int.TryParse(rawMode.ToString(), out int mode) ||
                    mode < 0 || mode > 1)
                {
                    Plugin.ModLog.LogError(
                        "Invalid SCRAPSCRAP upgrade mode."
                    );

                    _ = session.Socket.DisconnectAsync();

                    return;
                }

                upgradeMode = (APUpgradeMode)mode;
            }

            var identity = new APRunIdentity(
                session.RoomState.Seed,
                success.Team,
                success.Slot,
                Plugin.APSaveSlot
            );

            string directory = Path.Combine(
                BepInEx.Paths.ConfigPath,
                "ScrapScrapAP"
            );

            if (!APRunStore.TryBind(
                identity, directory, out var data))
            {
                Plugin.ModLog.LogWarning(
                    "Archipelago connection not activated: " +
                    "Save binding could not be validated."
                );

                _ = session.Socket.DisconnectAsync();

                return;
            }
            data.UpgradeMode = upgradeMode;

            if (!APRunStore.TrySave(data, directory))
            {
                Plugin.ModLog.LogError(
                    "Could not save AP upgrade mode."
                );

                _ = session.Socket.DisconnectAsync();

                return;
            }

            LoadUpgradeMode(data);

            RunIdentity = identity;
            RunData = data;
            GoalSettings = goalSettings;
            APOneTimeItems.Load(session, data);
            Session = session;
            _pendingTrinkets = pendingTrinkets;

            // Process permissions received during login.
            GameThreadQueue.Enqueue(() =>
                ApplyPendingPermissions(
                    session,
                    pendingPermissions
                )
            );

            Plugin.ModLog.LogInfo(
                $"AP Run validated | Seed: {identity.Seed} | " +
                $"Team: {identity.Team} | " +
                $"Player: {identity.PlayerSlot} | " +
                $"Save Slot: {identity.SaveSlot}"
            );

            Plugin.ModLog.LogInfo(
                $"AP Goal: {GoalSettings.Mode} | " +
                $"Required Trinkets: {GoalSettings.RequiredTrinkets}"
            );




            Plugin.ModLog.LogInfo("Connected to Archipelago successfully!");
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Connection failed: {ex.Message}");
        }
    }
    private static void OnItemReceived(
        ReceivedItemsHelper helper,
        ArchipelagoSession sourceSession,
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
            $"Item ID: {item.ItemId} | " +
            $"Location: {item.LocationDisplayName} | " +
            $"Location ID: {item.LocationId}"
        );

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

        pendingPermissions[permissionId] = permissions;

        GameThreadQueue.Enqueue(() =>
            ApplyPendingPermissions(
                sourceSession,
                pendingPermissions
            )
        );
    }
    internal static void SendLocation(long locationId)
    {
        // Ensure AP is active for this game session.
        if (!APSaveState.IsActive || RunData == null)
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

    internal static void SendCleanupChecks(int reachedMark)
    {
        if (!APSaveState.IsActive || RunData == null)
        {
            return;
        }

        var session = Session;

        if (session == null || !session.Socket.Connected)
        {
            return;
        }

        long maximumId =
            CleanupData.LocationIdForMark(reachedMark);

        var locations = new List<long>();

        // Find enabled, unchecked cleanup locations.
        foreach (long locationId in
                 session.Locations.AllMissingLocations)
        {
            if (locationId > CleanupData.LocationBase &&
                locationId <= maximumId)
            {
                locations.Add(locationId);
            }
        }

        // Nothing new to submit.
        if (locations.Count == 0)
        {
            return;
        }

        try
        {
            session.Locations.CompleteLocationChecksAsync(
                locations.ToArray()
            );

            Plugin.ModLog.LogInfo(
                $"Queued {locations.Count} cleanup check(s)."
            );
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError(
                $"Cleanup submission failed: {ex.Message}"
            );
        }
    }

    private static void ApplyPendingPermissions(
    ArchipelagoSession sourceSession,
    ConcurrentDictionary<string, int> pendingPermissions)
    {
        if (!APSaveState.IsActive ||
            RunData == null ||
            !ReferenceEquals(Session, sourceSession))
        {
            return;
        }

        foreach (var entry in pendingPermissions)
        {
            if (pendingPermissions.TryRemove(
                entry.Key, out int count))
            {
                UpgradePermissions.SetAllowedLevel(
                    entry.Key,
                    count
                );
            }
        }
    }
    internal static void ProcessPendingTrinkets()
    {
        if (!APSaveState.IsActive ||
            RunData == null ||
            Session == null)
        {
            return;
        }

        var pending = _pendingTrinkets;

        if (pending.IsEmpty)
        {
            return;
        }

        long now = System.Environment.TickCount64;

        if (now < _nextTrinketAttempt)
        {
            return;
        }

        _nextTrinketAttempt = now + 5000;

        foreach (var entry in pending)
        {
            if (TrinketRewards.TryReceive(entry.Key))
            {
                pending.TryRemove(entry.Key, out _);
            }
        }
    }
}