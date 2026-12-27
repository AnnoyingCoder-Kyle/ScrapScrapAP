using BAP.SCRAP;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;
using ScrapScrapAP.Rewards;

namespace ScrapScrapAP;

internal static class APSaveState
{
    private static bool _sessionReady;

    // SaveSlots.Active is zero-based. The menu/configuration uses one-based slots.
    public static bool IsConfiguredSlot =>
        Plugin.APSaveSlot > 0 && SaveSlots.Active + 1 == Plugin.APSaveSlot;

    public static bool IsSupportedMode =>
        !GameSave.IsNewGamePlus &&
        !GameSave.IsNoReboot &&
        !GameSave.IsMemorySession &&
        !GameSave.IsGuestSession;

    // Network connectivity is intentionally not part of this gate: offline play
    // must keep AP purchase restrictions and received Trinket effects in place.
    public static bool IsActive =>
        _sessionReady && IsConfiguredSlot && IsSupportedMode && !GameSave.IsRestoring;

    public static void MarkNotReady(string source)
    {
        _sessionReady = false;
        TrapRewards.ClearStaticInterference();
        Plugin.ModLog.LogDebug($"AP session suspended: {source}");
    }

    public static void MarkReady()
    {
        _sessionReady = IsSupportedMode && !GameSave.IsRestoring;
    }

    internal static void RecoverLocations()
    {
        if (!IsActive || APClient.Session == null || !APClient.Session.Socket.Connected)
        {
            return;
        }

        // Native saves record completed gameplay independently of AP. Re-sending
        // only server-missing checks recovers progress made while disconnected.
        Plugin.ModLog.LogDebug("Recovering saved location checks...");
        RecoverWorldLocations();
        RecoverUpgradeLocations();
        RecoverSatelliteLocations();
    }

    private static void RecoverWorldLocations()
    {
        foreach (var location in WorldLocationCatalog.ByGameId.Values)
        {
            bool collected = location.Type switch
            {
                "puzzle" => GameSave.HasSolvedPuzzle(location.GameId),
                "relic" => GameSave.HasRelic(location.GameId),
                _ => false
            };

            if (collected)
            {
                APClient.SendLocation(location.LocationId);
            }
        }

        // Safes use a different native persistence API: destroyed-object keys.
        foreach (var entry in WorldLocationCatalog.BySafeKey)
        {
            if (GameSave.IsDestroyed(entry.Key))
            {
                APClient.SendLocation(entry.Value.LocationId);
            }
        }
    }

    private static void RecoverUpgradeLocations()
    {
        var stats = StatUpgrades.Config.Stats;

        for (int i = 0; i < StatUpgrades.StatCount; i++)
        {
            string upgradeId = stats[i].Id;

            if (!UpgradeCatalog.ById.TryGetValue(upgradeId, out var upgrade))
            {
                continue;
            }

            // Recover purchased levels, not received permission counts.
            int purchasedLevel = StatUpgrades.LevelOf(StatUpgrades.LocalPeer, i);

            for (int level = 1;
                 level <= purchasedLevel &&
                 level <= upgrade.PurchasableMax &&
                 level <= upgrade.LocationIds.Length;
                 level++)
            {
                APClient.SendLocation(upgrade.LocationIds[level - 1]);
            }
        }

        int currentOs = StatUpgrades.PcLevel;

        for (int level = OSUpgradeData.StartingLevel + 1;
             level <= currentOs && level <= OSUpgradeData.MaximumLevel;
             level++)
        {
            APClient.SendLocation(OSUpgradeData.LocationIdForLevel(level));
        }
    }

    private static void RecoverSatelliteLocations()
    {
        int downloads = GameSave.SignalDownloads;

        // The fourth scan is a goal rather than a numbered AP location.
        for (int download = 1;
             download <= downloads && download <= SatelliteData.MaximumDownloads;
             download++)
        {
            APClient.SendLocation(SatelliteData.LocationIdForDownload(download));
        }
    }
}
