namespace ScrapScrapAP.Data;

internal static class SatelliteData
{
    // Downloads 1-3 are locations; download 4 is the Satellite goal.
    internal const int MaximumDownloads = 3;

    internal static long LocationIdForDownload(int download)
    {
        return 527991000 + download;
    }
}
