using System;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using BAP.SCRAP;
using ScrapScrapAP.Data;
namespace ScrapScrapAP.Archipelago;

internal static class APClient
{
    private static volatile ConcurrentDictionary<long, byte>
    _pendingTrinkets = new();

    private static long _nextTrinketAttempt;

    private static Action _pendingConnectionSettings = null!;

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

    private static int _replacementRequiredSlot;

    internal static int ReplacementRequiredSlot =>
        Volatile.Read(ref _replacementRequiredSlot);

    private static int _connecting;

    private static volatile string _lastConnectionError = "";

    internal static bool IsConnecting =>
        Volatile.Read(ref _connecting) != 0 ||
        Volatile.Read(ref _pendingConnectionSettings) != null;

    internal static string LastConnectionError =>
        _lastConnectionError;

    private static int _disconnecting;

    internal static bool IsDisconnecting =>
        Volatile.Read(ref _disconnecting) != 0;

    internal static bool BeginDisconnect()
    {
        if (IsConnecting || IsDisconnecting)
        {
            return false;
        }

        if (!MainMenu.IsShowingMenu || GameSave.IsRestoring)
        {
            return false;
        }

        var session = Session;

        if (session == null)
        {
            return false;
        }

        if (!APOneTimeItems.TryPrepareDisconnect(
            session, out var cursorFlush))
        {
            _lastConnectionError =
                "Could not save item progress. Disconnect cancelled.";

            return false;
        }

        Volatile.Write(ref _disconnecting, 1);

        _lastConnectionError = "";

        // Detach the old session from the game.
        Session = null!;

        _pendingTrinkets = new ConcurrentDictionary<long, byte>();

        _ = Task.Run(() =>
            DisconnectCore(session, cursorFlush)
        );

        return true;
    }

    private static void DisconnectCore(
    ArchipelagoSession session,
    Task cursorFlush)
    {
        try
        {
            // Allow outstanding item progress to finish saving.
            cursorFlush.GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning(
                $"Server cursor flush failed: {ex.Message}"
            );
        }

        try
        {
            session.Socket.DisconnectAsync()
                .GetAwaiter().GetResult();

            Plugin.ModLog.LogInfo(
                "Disconnected from Archipelago."
            );
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning(
                $"Disconnect failed: {ex.Message}"
            );
        }
        finally
        {
            Volatile.Write(ref _disconnecting, 0);
        }
    }
    internal static bool BeginConnect(
        string server,
        string game,
        string slot,
        string password,
        int saveSlot,
        bool autoConnect,
        bool replaceBinding = false)
    {
        if (IsConnecting || IsDisconnecting)
        {
            return false;
        }

        if (Session != null)
        {
            _lastConnectionError =
                "An existing session must be disconnected first.";

            return false;
        }

        if (!MainMenu.IsShowingMenu ||
            GameSave.IsRestoring)
        {
            _lastConnectionError =
                "Return to the main menu before connecting.";

            return false;
        }

        if (saveSlot < 1 || saveSlot > SaveSlots.COUNT)
        {
            _lastConnectionError =
                $"Select a save slot from 1 to {SaveSlots.COUNT}.";

            return false;
        }

        if (replaceBinding &&
            ReplacementRequiredSlot != saveSlot)
        {
            _lastConnectionError =
                "Connect normally before requesting replacement.";

            return false;
        }

        if (string.IsNullOrWhiteSpace(server) ||
            string.IsNullOrWhiteSpace(slot))
        {
            _lastConnectionError =
                "Server address and player name are required.";

            return false;
        }

        if (Interlocked.CompareExchange(
            ref _connecting, 1, 0) != 0)
        {
            return false;
        }

        _lastConnectionError = "";
        Volatile.Write(ref _replacementRequiredSlot, 0);

        _ = Task.Run(() =>
            ConnectCore(
                server,
                game,
                slot,
                password,
                saveSlot,
                autoConnect,
                replaceBinding
            )
);

        return true;
    }

    private static bool HasNativeSave(int saveSlot)
    {
        // SCRAPSCRAP uses zero-based slot indexes.
        int index = saveSlot - 1;

        if (GameSave.HasSave(index))
        {
            return true;
        }

        // Also protect unreadable or damaged save files.
        string path = GameSave.SlotPath(index);

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                "Unable to determine the native save path."
            );
        }

        try
        {
            File.GetAttributes(path);
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
    }

    internal static void LoadUpgradeMode(APRunData data)
    {
        UpgradeMode = data.UpgradeMode == APUpgradeMode.OsOnly
            ? APUpgradeMode.OsOnly
            : APUpgradeMode.ProgressivePermission;

        Plugin.ModLog.LogInfo(
            $"AP Upgrade Mode: {UpgradeMode}"
        );
    }

    private static void ConnectCore(
    string server,
    string game,
    string slot,
    string password,
    int saveSlot,
    bool autoConnect,
    bool replaceBinding)
    {
        Plugin.ModLog.LogInfo($"Connecting to {server} as {slot}...");
        ArchipelagoSession session = null!;
        bool queuedForActivation = false;

        try
        {
            session = ArchipelagoSessionFactory.CreateSession(server);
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
                _lastConnectionError =
                    string.Join("; ", failure.Errors);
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


                    return;
                }

                upgradeMode = (APUpgradeMode)mode;
            }

            var identity = new APRunIdentity(
                session.RoomState.Seed,
                success.Team,
                success.Slot,
                saveSlot
            );

            string directory = Path.Combine(
                BepInEx.Paths.ConfigPath,
                "ScrapScrapAP"
            );

            if (!APRunStore.TryPrepareBinding(
                identity,
                directory,
                out var data,
                out bool existingBinding,
                out var previousBinding))
            {
                _lastConnectionError =
                    "The save binding could not be validated.";

                return;
            }

            if (previousBinding != null &&
                !replaceBinding)
            {
                Volatile.Write(
                    ref _replacementRequiredSlot,
                    saveSlot
                );

                _lastConnectionError =
                    $"Save slot {saveSlot} belongs to another AP run. " +
                    "Replace its binding to start a new run.";

                Plugin.ModLog.LogWarning(
                    _lastConnectionError
                );

                return;
            }

            data.UpgradeMode = upgradeMode;

            // Read the server's one-time reward cursor.
            APOneTimeItems.Load(session, data);

            // Request activation on the game's main thread.
            Interlocked.Exchange(
                ref _pendingConnectionSettings,
                (Action)(() => ActivateConnection(
                    session,
                    identity,
                    data,
                    goalSettings,
                    pendingPermissions,
                    pendingTrinkets,
                    existingBinding,
                    previousBinding,
                    directory,
                    () => Plugin.SaveConnectionSettings(
                        server,
                        game,
                        slot,
                        password,
                        saveSlot,
                        autoConnect
                    )
                ))
            );

            queuedForActivation = true;
        }
        catch (Exception ex)
        {
            _lastConnectionError = ex.Message;

            Plugin.ModLog.LogError(
                $"Connection failed: {ex.Message}"
            );
        }
        finally
        {
            // Close sessions that were never successfully activated.
            try
            {
                if (session != null &&
                    !queuedForActivation)
                {
                    session.Socket.DisconnectAsync()
                        .GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                Plugin.ModLog.LogWarning(
                    $"Connection cleanup failed: {ex.Message}"
                );
            }
            finally
            {
                Volatile.Write(ref _connecting, 0);
            }
        }
    }

    private static void ActivateConnection(
    ArchipelagoSession session,
    APRunIdentity identity,
    APRunData data,
    APGoalSettings goalSettings,
    ConcurrentDictionary<string, int> pendingPermissions,
    ConcurrentDictionary<long, byte> pendingTrinkets,
    bool existingBinding,
    APRunData previousBinding,
    string directory,
    Action saveSettings)
    {
        try
        {
            if (!MainMenu.IsShowingMenu ||
                GameSave.IsRestoring)
            {
                throw new InvalidOperationException(
                    "Return to the main menu and reconnect."
                );
            }

            if (!session.Socket.Connected)
            {
                throw new InvalidOperationException(
                    "The server connection was lost."
                );
            }

            // Refuse to assign an existing vanilla save
            // to a brand-new AP binding.
            if (!existingBinding &&
                HasNativeSave(identity.SaveSlot))
            {
                if (previousBinding != null)
                {
                    Volatile.Write(
                        ref _replacementRequiredSlot,
                        identity.SaveSlot
                    );
                }

                throw new InvalidOperationException(
                    "The selected slot still contains a game save. " +
                    "Clear it using SCRAPSCRAP's save menu, " +
                    "or select another slot."
                );
            }

            // Save the validated binding.
            bool bindingSaved;

            if (previousBinding != null)
            {
                bindingSaved = APRunStore.TryReplaceBinding(
                    data,
                    previousBinding,
                    directory
                );
            }
            else
            {
                bindingSaved = APRunStore.TrySave(
                    data,
                    directory,
                    overwrite: existingBinding
                );
            }

            if (!bindingSaved)
            {
                throw new InvalidOperationException(
                    "Could not save the AP binding."
                );
            }

            APSaveState.MarkNotReady(
                "Activating AP connection"
            );

            // Remove permissions from a different run.
            if (RunData == null ||
                !RunData.Matches(identity))
            {
                UpgradePermissions.Clear();
            }

            // Restore ownership for the selected run.
            TrinketRewards.LoadReceived(data);
            LoadUpgradeMode(data);

            RunIdentity = identity;
            RunData = data;
            GoalSettings = goalSettings;

            _pendingTrinkets = pendingTrinkets;
            _nextTrinketAttempt = 0;

            Plugin.SetActiveAPSaveSlot(identity.SaveSlot);

            // Publish the activated connection last.
            Session = session;
        }
        catch (Exception ex)
        {
            _lastConnectionError = ex.Message;

            Plugin.ModLog.LogWarning(
                $"AP activation refused: {ex.Message}"
            );

            Volatile.Write(ref _disconnecting, 1);

            _ = Task.Run(() =>
                DisconnectCore(session, Task.CompletedTask)
            );

            return;
        }

        // Apply permissions when the game is ready.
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
            "Connected to Archipelago successfully!"
        );

        try
        {
            saveSettings();
        }
        catch (Exception ex)
        {
            _lastConnectionError =
                "Connected, but could not save connection settings.";

            Plugin.ModLog.LogError(
                $"Connection settings save failed: {ex.Message}"
            );
        }
    }

    internal static void ProcessPendingConnectionSettings()
    {
        var save = Interlocked.Exchange(
            ref _pendingConnectionSettings,
            null!
        );

        if (save == null)
        {
            return;
        }

        try
        {
            save();
        }
        catch (Exception ex)
        {
            _lastConnectionError =
                "Connected, but could not save connection settings.";

            Plugin.ModLog.LogError(
                $"Connection settings save failed: {ex.Message}"
            );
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