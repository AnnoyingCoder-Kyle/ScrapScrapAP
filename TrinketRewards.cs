using System;
using System.Collections.Generic;
using BAP.SCRAP;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP;

internal static class TrinketRewards
{
    // Native game IDs are used to resolve the original reward assets. AP item IDs
    // are stored separately in APRunData and are stable across game saves.
    private static readonly HashSet<string> ReceivedTrinkets = new();

    internal static bool IsGranting { get; private set; }

    internal static void LoadReceived(APRunData data)
    {
        // Never carry the previous run's native effects into the new binding.
        ReceivedTrinkets.Clear();

        foreach (long itemId in data.ReceivedTrinkets)
        {
            if (TrinketCatalog.ByItemId.TryGetValue(itemId, out var definition))
            {
                ReceivedTrinkets.Add(definition.GameId);
            }
            else
            {
                Plugin.ModLog.LogWarning($"Unknown saved Trinket item: {itemId}");
            }
        }

        Plugin.ModLog.LogInfo($"Loaded {ReceivedTrinkets.Count} AP Trinkets");
    }

    internal static void RestoreReceived(ref SkillGrantContext context)
    {
        // The native save restoration hook calls this before MarkPlaying.
        // Use its provided context rather than waiting for an active player entity.
        foreach (string saveId in ReceivedTrinkets)
        {
            if (!GameSave.TryResolveRelic(saveId, out var relic) || relic == null)
            {
                Plugin.ModLog.LogWarning($"Could not restore AP Trinket: {saveId}");
                continue;
            }

            relic.Apply(ref context);
            Plugin.ModLog.LogDebug($"Restored AP Trinket: {relic.DisplayName}");
        }
    }

    internal static bool TryReceive(long itemId)
    {
        if (!APSaveState.IsActive || APClient.RunData == null)
        {
            return false;
        }

        if (!TrinketCatalog.ByItemId.TryGetValue(itemId, out var definition))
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

        // If saving fails, retry ownership persistence next time. TryGrant's
        // runtime HashSet prevents applying the native effect twice in this session.
        if (!APRunStore.TrySave(data, APRunStore.DirectoryPath))
        {
            data.ReceivedTrinkets.Remove(itemId);
            return false;
        }

        Plugin.ModLog.LogInfo($"Saved AP Trinket ownership: {definition.Name}");
        return true;
    }

    private static bool TryGrant(string saveId)
    {
        if (!APSaveState.IsActive || IsGranting)
        {
            return false;
        }

        if (ReceivedTrinkets.Contains(saveId))
        {
            return true;
        }

        if (!GameSave.TryResolveRelic(saveId, out var relic) || relic == null)
        {
            Plugin.ModLog.LogWarning($"Could not resolve Trinket: {saveId}");
            return false;
        }

        // The Harmony patch blocks vanilla pickup rewards, but intentionally
        // allows this AP-requested call through while IsGranting is true.
        IsGranting = true;

        try
        {
            bool success = SkillGrant.ApplyRelic(relic);
            Plugin.ModLog.LogInfo($"AP Trinket grant: {relic.DisplayName} | Success: {success}");

            if (success)
            {
                ReceivedTrinkets.Add(saveId);
            }

            return success;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning($"AP Trinket grant failed: {ex.Message}");
            return false;
        }
        finally
        {
            IsGranting = false;
        }
    }
}
