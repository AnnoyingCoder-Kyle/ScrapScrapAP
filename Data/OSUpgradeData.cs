namespace ScrapScrapAP.Data;

internal static class OSUpgradeData
{
    internal const string PermissionId = "os";
    internal const long ItemId = 527984200;

    internal const int StartingLevel = 1;
    internal const int MaximumLevel = 7;

    internal static long LocationIdForLevel(int level)
    {
        return 527987000 + level;
    }
}