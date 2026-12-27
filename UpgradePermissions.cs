using System.Collections.Concurrent;

namespace ScrapScrapAP;

internal static class UpgradePermissions
{
    private static readonly ConcurrentDictionary<string, int>
        AllowedLevels = new();

    internal static int GetAllowedLevel(string upgradeId)
    {
        if (AllowedLevels.TryGetValue(upgradeId, out int level))
        {
            return level;
        }

        return 0;
    }

    internal static void SetAllowedLevel(string upgradeId, int level)
    {
        AllowedLevels[upgradeId] = level;

        Plugin.ModLog.LogInfo(
            $"Permission updated: {upgradeId} | Level {level}"
        );
    }

    internal static void Clear()
    {
        AllowedLevels.Clear();

        Plugin.ModLog.LogInfo(
            "Previous AP upgrade permissions cleared."
        );
    }
}