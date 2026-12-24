using BAP.SCRAP;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP;

using System.Collections.Generic;

internal static class TrinketRewards
{

  private static readonly HashSet<string> ReceivedTrinkets = new();

  internal static bool IsGranting { get; private set; }

  internal static bool TryGrant(string saveId)
  {
    if (!APSaveState.IsActive || IsGranting)
    {
      return false;
    }
    if (ReceivedTrinkets.Contains(saveId))
    {
      return true;
    }

    // Find the original trinket asset.
    if (!GameSave.TryResolveRelic(saveId, out var relic)
        || relic == null)
    {
      Plugin.ModLog.LogWarning(
          $"Could not resolve trinket: {saveId}"
      );

      return false;
    }

    IsGranting = true;

    try
    {
      bool success = SkillGrant.ApplyRelic(relic);

      Plugin.ModLog.LogInfo(
          $"AP trinket grant: {relic.DisplayName} | " +
          $"Success: {success}"
      );

      if (success)
      {
        ReceivedTrinkets.Add(saveId);
      }
      return success;
    }
    finally
    {
      IsGranting = false;

    }
  }

  internal static void RestoreReceived(
    ref SkillGrantContext context)
  {
    foreach (string saveId in ReceivedTrinkets)
    {
      if (!GameSave.TryResolveRelic(saveId, out var relic)
          || relic == null)
      {
        Plugin.ModLog.LogWarning(
            $"Could not restore AP trinket: {saveId}"
        );

        continue;
      }

      relic.Apply(ref context);

      Plugin.ModLog.LogInfo(
          $"Restored AP trinket: {relic.DisplayName}"
      );
    }
  }
  internal static void LoadReceived(APRunData data)
  {
    ReceivedTrinkets.Clear();

    foreach (long itemId in data.ReceivedTrinkets)
    {
      if (TrinketCatalog.ByItemId.TryGetValue(
          itemId, out var definition))
      {
        ReceivedTrinkets.Add(definition.GameId);
      }
      else
      {
        Plugin.ModLog.LogWarning(
            $"Unknown saved Trinket item: {itemId}"
        );
      }
    }

    Plugin.ModLog.LogInfo(
        $"Loaded {ReceivedTrinkets.Count} AP Trinkets"
    );
  }
  internal static bool TryReceive(long itemId)
  {
    if (!APSaveState.IsActive || APClient.RunData == null)
    {
      return false;
    }

    if (!TrinketCatalog.ByItemId.TryGetValue(
        itemId, out var definition))
    {
      return false;
    }

    if (!TryGrant(definition.GameId))
    {
      return false;
    }

    var data = APClient.RunData;

    if (data.ReceivedTrinkets.Contains(itemId))
    {
      return true;
    }

    data.ReceivedTrinkets.Add(itemId);

    string directory = System.IO.Path.Combine(
        BepInEx.Paths.ConfigPath,
        "ScrapScrapAP"
    );

    if (!APRunStore.TrySave(data, directory))
    {
      data.ReceivedTrinkets.Remove(itemId);

      return false;
    }

    Plugin.ModLog.LogInfo(
        $"Saved AP Trinket ownership: {definition.Name}"
    );

    return true;
  }
}
