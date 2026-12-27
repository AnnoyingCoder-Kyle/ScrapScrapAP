using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using BAP.SCRAP;

namespace ScrapScrapAP.Archipelago;

internal static partial class APClient
{
    // Only publish a session after its native slot and AP binding are validated.
    internal static ArchipelagoSession Session { get; private set; } = null!;
    internal static APRunData RunData { get; private set; } = null!;
    internal static APGoalSettings GoalSettings { get; private set; } = null!;
    internal static APUpgradeMode UpgradeMode { get; private set; } =
        APUpgradeMode.ProgressivePermission;

    private static int _connecting;
    private static int _disconnecting;
    private static int _replacementRequiredSlot;
    private static volatile string _lastConnectionError = "";

    // The network worker hands off activation to APGameThread.Update().
    private static Action _pendingActivation = null!;

    internal static bool IsConnecting =>
        Volatile.Read(ref _connecting) != 0 ||
        Volatile.Read(ref _pendingActivation) != null;

    internal static bool IsDisconnecting => Volatile.Read(ref _disconnecting) != 0;
    internal static int ReplacementRequiredSlot => Volatile.Read(ref _replacementRequiredSlot);
    internal static string LastConnectionError => _lastConnectionError;

    internal static bool BeginConnect(
        string server, string game, string slot, string password,
        int saveSlot, bool autoConnect, bool replaceBinding = false)
    {
        if (IsConnecting || IsDisconnecting)
        {
            return false;
        }

        if (Session != null)
        {
            _lastConnectionError = "An existing session must be disconnected first.";
            return false;
        }

        if (!MainMenu.IsShowingMenu || GameSave.IsRestoring)
        {
            _lastConnectionError = "Return to the main menu before connecting.";
            return false;
        }

        if (saveSlot < 1 || saveSlot > SaveSlots.COUNT)
        {
            _lastConnectionError = $"Select a save slot from 1 to {SaveSlots.COUNT}.";
            return false;
        }

        if (replaceBinding && ReplacementRequiredSlot != saveSlot)
        {
            _lastConnectionError = "Connect normally before requesting replacement.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(slot))
        {
            _lastConnectionError = "Server address and player name are required.";
            return false;
        }

        // Prevent overlapping attempts even if the menu button is pressed twice.
        if (Interlocked.CompareExchange(ref _connecting, 1, 0) != 0)
        {
            return false;
        }

        _lastConnectionError = "";
        Volatile.Write(ref _replacementRequiredSlot, 0);

        _ = Task.Run(() => ConnectCore(
            server, game, slot, password, saveSlot, autoConnect, replaceBinding));

        return true;
    }

    // Network calls and file reads happen off the Unity thread.
    private static void ConnectCore(
        string server, string game, string slot, string password,
        int saveSlot, bool autoConnect, bool replaceBinding)
    {
        Plugin.ModLog.LogInfo($"Connecting to {server} as {slot}...");
        ArchipelagoSession session = null!;
        bool queuedForActivation = false;

        try
        {
            session = ArchipelagoSessionFactory.CreateSession(server);

            // These dictionaries belong to this session, not to whichever run is active.
            // Items can arrive during login, before the binding has been accepted.
            var pendingPermissions = new ConcurrentDictionary<string, int>();
            var pendingTrinkets = new ConcurrentDictionary<long, byte>();

            session.Items.ItemReceived += helper =>
                OnItemReceived(helper, pendingPermissions, pendingTrinkets);

            LoginResult result = session.TryConnectAndLogin(
                game, slot, ItemsHandlingFlags.AllItems, password: password);

            if (result is LoginFailure failure)
            {
                _lastConnectionError = string.Join("; ", failure.Errors);
                Plugin.ModLog.LogError(_lastConnectionError);
                return;
            }

            if (result is not LoginSuccessful success)
            {
                _lastConnectionError = "Unexpected Archipelago login response.";
                return;
            }

            if (!APGoalSettings.TryRead(success, out var goalSettings))
            {
                _lastConnectionError =
                    "Invalid goal settings. Use a matching SCRAPSCRAP APWorld.";
                Plugin.ModLog.LogError(_lastConnectionError);
                return;
            }

            var upgradeMode = APUpgradeMode.ProgressivePermission;

            if (success.SlotData.TryGetValue("upgrade_mode", out var rawMode))
            {
                if (rawMode == null ||
                    !int.TryParse(rawMode.ToString(), out int mode) ||
                    mode < 0 || mode > 1)
                {
                    _lastConnectionError = "Invalid SCRAPSCRAP upgrade mode.";
                    Plugin.ModLog.LogError(_lastConnectionError);
                    return;
                }

                upgradeMode = (APUpgradeMode)mode;
            }

            var identity = new APRunIdentity(
                session.RoomState.Seed, success.Team, success.Slot, saveSlot);

            if (!APRunStore.TryPrepareBinding(
                identity, APRunStore.DirectoryPath, out var data,
                out bool existingBinding, out var previousBinding))
            {
                _lastConnectionError = "The save binding could not be validated.";
                return;
            }

            if (previousBinding != null && !replaceBinding)
            {
                Volatile.Write(ref _replacementRequiredSlot, saveSlot);

                _lastConnectionError =
                    $"Save slot {saveSlot} belongs to another AP run. " +
                    "Replace its binding to start a new run.";
                Plugin.ModLog.LogWarning(_lastConnectionError);
                return;
            }

            data.UpgradeMode = upgradeMode;

            // Do not activate a run whose one-time item cursor could not be read.
            if (!APOneTimeItems.TryLoad(session, data))
            {
                _lastConnectionError =
                    "Could not read one-time item history. Please reconnect.";
                return;
            }

            Interlocked.Exchange(ref _pendingActivation, (Action)(() =>
                ActivateConnection(
                    session, identity, data, goalSettings, pendingPermissions,
                    pendingTrinkets, existingBinding, previousBinding,
                    () => Plugin.SaveConnectionSettings(
                        server, game, slot, password, saveSlot, autoConnect))));

            queuedForActivation = true;
        }
        catch (Exception ex)
        {
            _lastConnectionError = ex.Message;
            Plugin.ModLog.LogError($"Connection failed: {ex.Message}");
        }
        finally
        {
            // Failed login attempts must not leave an open AP session behind.
            try
            {
                if (session != null && !queuedForActivation)
                {
                    APOneTimeItems.DiscardPreparedSession(session);
                    session.Socket.DisconnectAsync().GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                Plugin.ModLog.LogWarning($"Connection cleanup failed: {ex.Message}");
            }
            finally
            {
                Volatile.Write(ref _connecting, 0);
            }
        }
    }

    // This method runs on Unity's main thread. Checking the native save here
    // also catches a player who started loading a save while the login was pending.
    private static void ActivateConnection(
        ArchipelagoSession session, APRunIdentity identity, APRunData data,
        APGoalSettings goalSettings,
        ConcurrentDictionary<string, int> pendingPermissions,
        ConcurrentDictionary<long, byte> pendingTrinkets,
        bool existingBinding, APRunData previousBinding, Action saveSettings)
    {
        try
        {
            if (!MainMenu.IsShowingMenu || GameSave.IsRestoring)
            {
                throw new InvalidOperationException("Return to the main menu and reconnect.");
            }

            if (!session.Socket.Connected)
            {
                throw new InvalidOperationException("The server connection was lost.");
            }

            // A new run must start with an empty native slot. Binding old native
            // progress would cause RecoverLocations() to submit unrelated checks.
            if (!existingBinding && HasNativeSave(identity.SaveSlot))
            {
                if (previousBinding != null)
                {
                    Volatile.Write(ref _replacementRequiredSlot, identity.SaveSlot);
                }

                throw new InvalidOperationException(
                    "The selected slot still contains a game save. " +
                    "Back it up if needed, then clear it using SCRAPSCRAP's save menu, " +
                    "or select another slot.");
            }

            // The binding may have been edited during login. Refuse to overwrite
            // a different identity even if the original lookup succeeded.
            if (existingBinding &&
                (!APRunStore.TryLoadForSlot(identity.SaveSlot, APRunStore.DirectoryPath,
                    out var current) || !current.Matches(identity)))
            {
                throw new InvalidOperationException("The AP binding changed during login.");
            }

            bool bindingSaved = previousBinding != null
                ? APRunStore.TryReplaceBinding(data, previousBinding, APRunStore.DirectoryPath)
                : APRunStore.TrySave(data, APRunStore.DirectoryPath, overwrite: existingBinding);

            if (!bindingSaved)
            {
                throw new InvalidOperationException("Could not save the AP binding.");
            }

            APSaveState.MarkNotReady("Activating AP connection");

            // Reconnects to the same binding can retain their existing permissions.
            // A different run must rebuild its ownership from its own item history.
            if (RunData == null || !RunData.Matches(identity))
            {
                UpgradePermissions.Clear();
            }

            TrinketRewards.LoadReceived(data);
            LoadUpgradeMode(data);

            RunData = data;
            GoalSettings = goalSettings;
            _pendingPermissions = pendingPermissions;
            _pendingTrinkets = pendingTrinkets;
            _nextTrinketAttempt = 0;

            Plugin.SetActiveAPSaveSlot(identity.SaveSlot);

            // Publish last: all state now belongs to the selected run.
            Session = session;
        }
        catch (Exception ex)
        {
            _lastConnectionError = ex.Message;
            Plugin.ModLog.LogWarning($"AP activation refused: {ex.Message}");

            APOneTimeItems.DiscardPreparedSession(session);
            Volatile.Write(ref _disconnecting, 1);
            _ = Task.Run(() => DisconnectCore(session, Task.CompletedTask));
            return;
        }

        Plugin.ModLog.LogInfo(
            $"Connected to Archipelago! Seed: {identity.Seed} | Team: {identity.Team} | " +
            $"Player: {identity.PlayerSlot} | Save slot: {identity.SaveSlot}");

        try
        {
            saveSettings();
        }
        catch (Exception ex)
        {
            // A config write failure should not invalidate an otherwise good session.
            _lastConnectionError = "Connected, but could not save connection settings.";
            Plugin.ModLog.LogError($"Connection settings save failed: {ex.Message}");
        }
    }

    internal static void ProcessPendingActivation()
    {
        // Exchange removes the action before invoking it, so it only runs once.
        var activate = Interlocked.Exchange(ref _pendingActivation, null!);
        try
        {
            activate?.Invoke();
        }
        catch (Exception ex)
        {
            _lastConnectionError = $"Unexpected AP activation error: {ex.Message}";
            Plugin.ModLog.LogError(_lastConnectionError);
        }
    }

    private static bool HasNativeSave(int saveSlot)
    {
        // Native slot indexes are zero-based; the AP menu uses one-based numbers.
        int index = saveSlot - 1;

        if (GameSave.HasSave(index))
        {
            return true;
        }

        // Check the file as well, in case SCRAPSCRAP cannot read its header.
        string path = GameSave.SlotPath(index);

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("Unable to determine the native save path.");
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
        // Any other IO failure is handled by ActivateConnection, not treated as empty.
    }

    internal static bool BeginDisconnect()
    {
        if (IsConnecting || IsDisconnecting ||
            !MainMenu.IsShowingMenu || GameSave.IsRestoring)
        {
            return false;
        }

        var session = Session;

        if (session == null)
        {
            return false;
        }

        if (!APOneTimeItems.TryPrepareDisconnect(session, out var cursorFlush))
        {
            _lastConnectionError = "Could not save item progress. Disconnect cancelled.";
            return false;
        }

        Volatile.Write(ref _disconnecting, 1);
        _lastConnectionError = "";

        // Keep local ownership for offline play, but detach session-specific queues.
        ProcessPendingPermissions();
        Session = null!;
        _pendingPermissions = new ConcurrentDictionary<string, int>();
        _pendingTrinkets = new ConcurrentDictionary<long, byte>();

        _ = Task.Run(() => DisconnectCore(session, cursorFlush));
        return true;
    }

    private static void DisconnectCore(ArchipelagoSession session, Task cursorFlush)
    {
        try
        {
            cursorFlush.GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning($"Server cursor flush failed: {ex.Message}");
        }

        try
        {
            session.Socket.DisconnectAsync().GetAwaiter().GetResult();
            Plugin.ModLog.LogInfo("Disconnected from Archipelago.");
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning($"Disconnect failed: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref _disconnecting, 0);
        }
    }

    internal static void LoadUpgradeMode(APRunData data)
    {
        UpgradeMode = data.UpgradeMode == APUpgradeMode.OsOnly
            ? APUpgradeMode.OsOnly
            : APUpgradeMode.ProgressivePermission;

        Plugin.ModLog.LogInfo($"AP Upgrade Mode: {UpgradeMode}");
    }
}
