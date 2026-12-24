namespace ScrapScrapAP.Data;

internal static class CleanupData
{
    internal const long LocationBase = 528000000;

    internal const int MaximumMark = 1000;

    internal static long LocationIdForMark(int mark)
    {
        return LocationBase + mark;
    }
}