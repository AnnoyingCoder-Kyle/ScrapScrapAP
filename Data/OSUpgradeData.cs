namespace ScrapScrapAP.Data;

internal static class OSUpgradeData
{
    internal const string PermissionId = "os";
    internal const long ItemId = 527984200;

    internal const int StartingLevel = 1;
    internal const int MaximumLevel = 7;

    // Match catalogs.py; OS 2 is the first purchasable level.
    internal static long LocationIdForLevel(int level)
    {
        return 527987000 + level;
    }
}
