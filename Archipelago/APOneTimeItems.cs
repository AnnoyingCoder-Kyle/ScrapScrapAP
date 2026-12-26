using System;
using System.IO;
using System.Threading.Tasks;

using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;

using BAP.SCRAP;
using UnityEngine;
using Unity.Entities;

using ScrapScrapAP.Data;
using ScrapScrapAP.Rewards;
using ScrapScrapAP.UI;

namespace ScrapScrapAP.Archipelago;

internal static class APOneTimeItems
{
  private const string CursorKey =
      "scrapscrap_one_time_cursor_v1";

  private static volatile DeliveryState _state = null!;

  private static float _nextPollTime;

  private const int MaxEffectAttempts = 30;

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

    if (!PlayerLocal.TryGetEntity(em, out Entity player))
    {
      return false;
    }

    if (!em.Exists(player) ||
        !em.HasComponent<PlayerOxygen>(player))
    {
      return false;
    }

    var oxygen = em.GetComponentData<PlayerOxygen>(player);

    return !oxygen.IsFaintPending;
  }

  private static bool ShouldSkipFailedEffect(
    DeliveryState state,
    long itemId
)
  {
    if (!IsKnownOptionalEffect(itemId) ||
        !CanCountFailedAttempt())
    {
      return false;
    }

    // Reset the counter when processing a different item.
    if (state.FailedItemIndex != state.NextIndex)
    {
      state.FailedItemIndex = state.NextIndex;
      state.FailedAttempts = 0;
    }

    state.FailedAttempts++;

    if (state.FailedAttempts == 1)
    {
      Plugin.ModLog.LogWarning(
          $"Retrying optional AP effect: {itemId}"
      );
    }

    if (state.FailedAttempts < MaxEffectAttempts)
    {
      return false;
    }

    Plugin.ModLog.LogWarning(
        $"Skipping optional AP effect {itemId} " +
        $"after {state.FailedAttempts} failed attempts."
    );

    return true;
  }

  private sealed class DeliveryState
  {
    public int FailedItemIndex = -1;
    public int FailedAttempts;

    internal readonly ArchipelagoSession Session;
    internal readonly APRunData Data;

    internal int NextIndex;
    internal int SavedIndex;
    internal int ServerIndex;

    internal Task<int> ServerUpdate = null!;

    internal bool HistoryWarning;
    internal long LastUnknownId = long.MinValue;

    internal DeliveryState(
        ArchipelagoSession session,
        APRunData data,
        int serverIndex)
    {
      Session = session;
      Data = data;

      SavedIndex = data.OneTimeItemCursor;
      ServerIndex = serverIndex;

      NextIndex = Math.Max(
          SavedIndex,
          ServerIndex
      );
    }
  }

  internal static bool TryPrepareDisconnect(
    ArchipelagoSession session,
    out Task cursorFlush)
  {
    cursorFlush = Task.CompletedTask;

    var state = _state;

    if (state == null ||
        !ReferenceEquals(state.Session, session))
    {
      return true;
    }

    // Ensure all processed items are saved locally.
    if (state.SavedIndex != state.NextIndex)
    {
      state.Data.OneTimeItemCursor = state.NextIndex;

      string directory = Path.Combine(
          BepInEx.Paths.ConfigPath,
          "ScrapScrapAP"
      );

      if (!APRunStore.TrySave(state.Data, directory))
      {
        return false;
      }

      state.SavedIndex = state.NextIndex;
    }

    int target = state.NextIndex;
    int confirmed = state.ServerIndex;
    var pending = state.ServerUpdate;

    // Stop further item delivery for this session.
    _state = null!;

    // Finish saving the server cursor in the background.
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
          Plugin.ModLog.LogWarning(
              $"Pending cursor update failed: {ex.Message}"
          );
        }
      }

      if (confirmed < target && session.Socket.Connected)
      {
        confirmed = UpdateServerCursor(session, target);
      }

      if (confirmed < target)
      {
        Plugin.ModLog.LogWarning(
            "One-time cursor saved locally, " +
            "but not confirmed by the server."
        );
      }
    });

    return true;
  }

  internal static void Load(
      ArchipelagoSession session,
      APRunData data)
  {
    _state = null!;

    try
    {
      session.DataStorage[
          Scope.Slot, CursorKey
      ].Initialize(0);

      int serverIndex = session.DataStorage[
          Scope.Slot, CursorKey
      ].To<int>();

      if (serverIndex < 0 ||
          data.OneTimeItemCursor < 0)
      {
        throw new InvalidOperationException(
            "Invalid one-time item cursor."
        );
      }

      _state = new DeliveryState(
          session,
          data,
          serverIndex
      );

      Plugin.ModLog.LogInfo(
          $"One-time item cursor | " +
          $"Local: {data.OneTimeItemCursor} | " +
          $"Server: {serverIndex} | " +
          $"Resuming: {_state.NextIndex}"
      );
    }
    catch (Exception ex)
    {
      Plugin.ModLog.LogError(
          $"One-time item loading failed: {ex.Message}"
      );
    }
  }

  internal static void Poll()
  {
    if (APMenu.IsOpen)
    {
      return;
    }
    if (Time.unscaledTime < _nextPollTime)
    {
      return;
    }

    _nextPollTime = Time.unscaledTime + 1f;

    var state = _state;

    if (state == null ||
        !APSaveState.IsActive ||
        GameSave.IsRestoring ||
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
        Plugin.ModLog.LogWarning(
            "Waiting for complete AP item history."
        );

        state.HistoryWarning = true;
      }

      return;
    }

    state.HistoryWarning = false;

    // Finish persisting any previous reward first.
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

      // Permanent items are handled elsewhere.
      if (item.ItemGame != "SCRAPSCRAP" ||
          id == OSUpgradeData.ItemId ||
          UpgradeCatalog.ByItemId.ContainsKey(id) ||
          TrinketCatalog.ByItemId.ContainsKey(id) ||
          id == OneTimeItemData.RustyBolt ||
          id == 527984001)
      {
        state.NextIndex++;
        continue;
      }

      bool success;

      switch (id)
      {
        case OneTimeItemData.PowerCell:
          success = FillerRewards.TrySpawnPowerCell();
          break;

        case OneTimeItemData.BatteryRefill:
          success = FillerRewards.TryRefillBattery();
          break;

        case OneTimeItemData.ScrapSpillTrap:
          success = TrapRewards.TryDropInventory();
          break;

        case OneTimeItemData.SuperJumpTrap:
          success = TrapRewards.TrySuperJump();
          break;

        case OneTimeItemData.StaticInterferenceTrap:
          success = TrapRewards.TryStaticInterference();
          break;

        default:
          if (state.LastUnknownId != id)
          {
            Plugin.ModLog.LogWarning(
                $"Unknown one-time item: {id}"
            );

            state.LastUnknownId = id;
          }

          success = false;
          break;
      }

      if (!success &&
    !ShouldSkipFailedEffect(state, id))
      {
        break;
      }

      state.NextIndex++;

      // Apply at most one gameplay effect per poll.
      break;
    }

    if (state.NextIndex != firstIndex)
    {
      FlushCursor(state);
    }
  }

  private static bool FlushCursor(DeliveryState state)
  {

    // Check whether a background server update finished.
    if (state.ServerUpdate != null)
    {
      if (!state.ServerUpdate.IsCompleted)
      {
        return false;
      }

      var completed = state.ServerUpdate;

      state.ServerUpdate = null!;

      try
      {
        int confirmed =
            completed.GetAwaiter().GetResult();

        state.ServerIndex = confirmed;

        state.NextIndex = Math.Max(
            state.NextIndex,
            confirmed
        );
      }
      catch (Exception ex)
      {
        Plugin.ModLog.LogWarning(
            $"Server cursor update failed: {ex.Message}"
        );

        return false;
      }
    }

    // Persist the cursor locally.
    if (state.SavedIndex != state.NextIndex)
    {
      state.Data.OneTimeItemCursor =
          state.NextIndex;

      string directory = Path.Combine(
          BepInEx.Paths.ConfigPath,
          "ScrapScrapAP"
      );

      if (!APRunStore.TrySave(state.Data, directory))
      {
        return false;
      }

      state.SavedIndex = state.NextIndex;
    }

    // Persist the cursor on the server.
    if (state.ServerIndex < state.NextIndex)
    {
      int target = state.NextIndex;

      state.ServerUpdate = Task.Run(
          () => UpdateServerCursor(
              state.Session,
              target
          )
      );

      return false;
    }

    return true;
  }

  private static int UpdateServerCursor(
      ArchipelagoSession session,
      int target)
  {
    int current = session.DataStorage[
        Scope.Slot, CursorKey
    ].To<int>();

    // Avoid overwriting a higher existing cursor.
    if (current < target)
    {
      session.DataStorage[
          Scope.Slot, CursorKey
      ] = target;
    }

    // Read back the saved value to confirm it.
    return session.DataStorage[
        Scope.Slot, CursorKey
    ].To<int>();
  }
}