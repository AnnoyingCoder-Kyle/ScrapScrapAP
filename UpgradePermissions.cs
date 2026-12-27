using System;
using System.Collections.Concurrent;

namespace ScrapScrapAP;

internal static class UpgradePermissions
{
    // Counts represent permission to purchase levels, not the levels already bought.
    private static readonly ConcurrentDictionary<string, int> AllowedLevels = new();

    internal static int GetAllowedLevel(string upgradeId)
    {
        return AllowedLevels.TryGetValue(upgradeId, out int level) ? level : 0;
    }

    internal static void SetAllowedLevel(string upgradeId, int level)
    {
        // A replayed or delayed item update must not lower an existing permission.
        // Clear() is called when the native slot is assigned to a different run.
        int allowed = AllowedLevels.AddOrUpdate(
            upgradeId, level, (_, previous) => Math.Max(previous, level));

        Plugin.ModLog.LogDebug($"Permission updated: {upgradeId} | Level {allowed}");
    }

    internal static void Clear()
    {
        AllowedLevels.Clear();
        Plugin.ModLog.LogInfo("Previous AP upgrade permissions cleared.");
    }
}
