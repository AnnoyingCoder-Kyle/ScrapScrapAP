namespace ScrapScrapAP.Data;

internal static class SatelliteData
{
    internal const int MaximumDownloads = 3;

    internal static long LocationIdForDownload(int download)
    {
        return 527991000 + download;
    }
}