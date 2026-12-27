using System;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using BAP.SCRAP;
using Unity.Entities;
using UnityEngine;
using ScrapScrapAP.Data;
using ScrapScrapAP.Rewards;
using ScrapScrapAP.UI;

namespace ScrapScrapAP.Archipelago;

internal static class APOneTimeItems
{
    // The key is scoped to an AP player slot on its server, allowing sequential
    // async takeovers on another machine without replaying old filler and traps.
    private const string CursorKey = "scrapscrap_one_time_cursor_v1";
    private const int MaxEffectAttempts = 30;

    private static volatile DeliveryState _state = null!;
    private static float _nextPollTime;

    private sealed class DeliveryState
    {
        internal readonly ArchipelagoSession Session;
        internal readonly APRunData Data;

        // Each cursor is an index in the entire incoming item history.
        internal int NextIndex;
        internal int SavedIndex;
        internal int ServerIndex;
        internal Task<int> ServerUpdate = null!;

        internal bool HistoryWarning;
        internal long LastUnknownId = long.MinValue;
        internal int FailedItemIndex = -1;
        internal int FailedAttempts;

        internal DeliveryState(ArchipelagoSession session, APRunData data, int serverIndex)
        {
            Session = session;
            Data = data;
            SavedIndex = data.OneTimeItemCursor;
            ServerIndex = serverIndex;

            // Use the furthest persisted cursor, not a fresh zero, on reconnect.
            NextIndex = Math.Max(SavedIndex, ServerIndex);
        }
    }

    // Called by the network worker before the main thread accepts the connection.
    internal static bool TryLoad(ArchipelagoSession session, APRunData data)
    {
        _state = null!;

        try
        {
            session.DataStorage[Scope.Slot, CursorKey].Initialize(0);
            int serverIndex = session.DataStorage[Scope.Slot, CursorKey].To<int>();

            if (serverIndex < 0 || data.OneTimeItemCursor < 0)
            {
                throw new InvalidOperationException("Invalid one-time item cursor.");
            }

            _state = new DeliveryState(session, data, serverIndex);

            Plugin.ModLog.LogInfo(
                $"One-time item cursor | Local: {data.OneTimeItemCursor} | " +
                $"Server: {serverIndex} | Resuming: {_state.NextIndex}");

            return true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"One-time item loading failed: {ex.Message}");
            return false;
        }
    }

    internal static void DiscardPreparedSession(ArchipelagoSession session)
    {
        var state = _state;
        if (state != null && ReferenceEquals(state.Session, session))
        {
            _state = null!;
        }
    }

    internal static void Poll()
    {
        // The AP menu pauses gameplay. Delay effects until the player can react.
        if (APMenu.IsOpen || Time.unscaledTime < _nextPollTime)
        {
            return;
        }

        _nextPollTime = Time.unscaledTime + 1f;
        var state = _state;

        // Both the accepted session and binding must match the delivery state.
        if (state == null || !APSaveState.IsActive || GameSave.IsRestoring ||
            !ReferenceEquals(APClient.Session, state.Session) ||
            !ReferenceEquals(APClient.RunData, state.Data) ||
            !state.Session.Socket.Connected)
        {
            return;
        }

        var history = state.Session.Items.AllItemsReceived;

        if (history.Count < state.NextIndex)
        {
            if (!state.HistoryWarning)
            {
                Plugin.ModLog.LogWarning("Waiting for complete AP item history.");
                state.HistoryWarning = true;
            }
            return;
        }

        state.HistoryWarning = false;

        // Finish persisting any previous reward before applying another effect.
        if (!FlushCursor(state))
        {
            return;
        }

        int firstIndex = state.NextIndex;
        int endIndex = history.Count;

        while (state.NextIndex < endIndex)
        {
            var item = history[state.NextIndex];
            long id = item.ItemId;

            // Permanent ownership is rebuilt elsewhere from history. Rusty Bolts
            // (and old test filler) intentionally have no native effect.
            if (item.ItemGame != "SCRAPSCRAP" ||
                id == OSUpgradeData.ItemId ||
                UpgradeCatalog.ByItemId.ContainsKey(id) ||
                TrinketCatalog.ByItemId.ContainsKey(id) ||
                id == OneTimeItemData.RustyBolt ||
                id == OneTimeItemData.LegacyTestScrap)
            {
                state.NextIndex++;
                continue;
            }

            bool success = ApplyEffect(state, id);

            if (!success && !ShouldSkipFailedEffect(state, id))
            {
                break;
            }

            // Only advance after success or an explicit optional-effect timeout.
            state.NextIndex++;

            // Process at most one gameplay effect per poll.
            break;
        }

        if (state.NextIndex != firstIndex)
        {
            FlushCursor(state);
        }
    }

    private static bool ApplyEffect(DeliveryState state, long itemId)
    {
        switch (itemId)
        {
            case OneTimeItemData.PowerCell:
                return FillerRewards.TrySpawnPowerCell();
            case OneTimeItemData.BatteryRefill:
                return FillerRewards.TryRefillBattery();
            case OneTimeItemData.ScrapSpillTrap:
                return TrapRewards.TryDropInventory();
            case OneTimeItemData.SuperJumpTrap:
                return TrapRewards.TrySuperJump();
            case OneTimeItemData.StaticInterferenceTrap:
                return TrapRewards.TryStaticInterference();
            default:
                // Do not silently skip IDs the installed APWorld/client do not agree on.
                if (state.LastUnknownId != itemId)
                {
                    Plugin.ModLog.LogWarning($"Unknown one-time item: {itemId}");
                    state.LastUnknownId = itemId;
                }
                return false;
        }
    }

    private static bool ShouldSkipFailedEffect(DeliveryState state, long itemId)
    {
        // Only known minor rewards/traps can time out. Never skip progression.
        if (!IsKnownOptionalEffect(itemId) || !CanCountFailedAttempt())
        {
            return false;
        }

        if (state.FailedItemIndex != state.NextIndex)
        {
            state.FailedItemIndex = state.NextIndex;
            state.FailedAttempts = 0;
        }

        state.FailedAttempts++;

        if (state.FailedAttempts == 1)
        {
            Plugin.ModLog.LogWarning($"Retrying optional AP effect: {itemId}");
        }

        if (state.FailedAttempts < MaxEffectAttempts)
        {
            return false;
        }

        Plugin.ModLog.LogWarning(
            $"Skipping optional AP effect {itemId} after {state.FailedAttempts} failed attempts.");

        return true;
    }

    private static bool IsKnownOptionalEffect(long itemId)
    {
        return itemId == OneTimeItemData.PowerCell ||
               itemId == OneTimeItemData.BatteryRefill ||
               itemId == OneTimeItemData.ScrapSpillTrap ||
               itemId == OneTimeItemData.SuperJumpTrap ||
               itemId == OneTimeItemData.StaticInterferenceTrap;
    }

    private static bool CanCountFailedAttempt()
    {
        if (!APSaveState.IsActive || GameSave.IsRestoring)
        {
            return false;
        }

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
        {
            return false;
        }

        EntityManager em = world.EntityManager;

        if (!PlayerLocal.TryGetEntity(em, out Entity player) ||
            !em.Exists(player) || !em.HasComponent<PlayerOxygen>(player))
        {
            return false;
        }

        // Loading and fainting are temporary states, not failed reward attempts.
        var oxygen = em.GetComponentData<PlayerOxygen>(player);
        return !oxygen.IsFaintPending;
    }

    private static bool SaveLocalCursor(DeliveryState state)
    {
        if (state.SavedIndex == state.NextIndex)
        {
            return true;
        }

        state.Data.OneTimeItemCursor = state.NextIndex;

        if (!APRunStore.TrySave(state.Data, APRunStore.DirectoryPath))
        {
            return false;
        }

        state.SavedIndex = state.NextIndex;
        return true;
    }

    private static bool FlushCursor(DeliveryState state)
    {
        if (state.ServerUpdate != null)
        {
            // Never block the Unity frame waiting for the server.
            if (!state.ServerUpdate.IsCompleted)
            {
                return false;
            }

            var completed = state.ServerUpdate;
            state.ServerUpdate = null!;

            try
            {
                int confirmed = completed.GetAwaiter().GetResult();
                state.ServerIndex = confirmed;
                state.NextIndex = Math.Max(state.NextIndex, confirmed);
            }
            catch (Exception ex)
            {
                Plugin.ModLog.LogWarning($"Server cursor update failed: {ex.Message}");
                return false;
            }
        }

        if (!SaveLocalCursor(state))
        {
            return false;
        }

        if (state.ServerIndex < state.NextIndex)
        {
            int target = state.NextIndex;
            state.ServerUpdate = Task.Run(() => UpdateServerCursor(state.Session, target));
            return false;
        }

        return true;
    }

    // Clean disconnection flushes the local cursor first and then waits for the
    // server update on a background thread. The session remains detached.
    internal static bool TryPrepareDisconnect(ArchipelagoSession session, out Task cursorFlush)
    {
        cursorFlush = Task.CompletedTask;
        var state = _state;

        if (state == null || !ReferenceEquals(state.Session, session))
        {
            return true;
        }

        if (!SaveLocalCursor(state))
        {
            return false;
        }

        int target = state.NextIndex;
        int confirmed = state.ServerIndex;
        var pending = state.ServerUpdate;

        _state = null!;

        cursorFlush = Task.Run(() =>
        {
            if (pending != null)
            {
                try
                {
                    confirmed = pending.GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    Plugin.ModLog.LogWarning($"Pending cursor update failed: {ex.Message}");
                }
            }

            if (confirmed < target && session.Socket.Connected)
            {
                confirmed = UpdateServerCursor(session, target);
            }

            if (confirmed < target)
            {
                Plugin.ModLog.LogWarning(
                    "One-time cursor saved locally, but not confirmed by the server.");
            }
        });

        return true;
    }

    private static int UpdateServerCursor(ArchipelagoSession session, int target)
    {
        int current = session.DataStorage[Scope.Slot, CursorKey].To<int>();

        // Preserve higher cursors on sequential player takeover.
        if (current < target)
        {
            session.DataStorage[Scope.Slot, CursorKey] = target;
        }

        return session.DataStorage[Scope.Slot, CursorKey].To<int>();
    }
}
