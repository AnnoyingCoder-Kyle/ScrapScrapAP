using BAP.SCRAP;
using ScrapScrapAP.Rewards;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP;

internal static class APSaveState
{
    private static bool _sessionReady = false;

    public static void MarkNotReady(string source)
    {
        _sessionReady = false;
        TrapRewards.ClearStaticInterference();
        Plugin.ModLog.LogInfo(
            $"AP session suspended: {source}"
        );
    }

    public static void MarkReady()
    {
        _sessionReady =
            IsSupportedMode &&
            !GameSave.IsRestoring;

    }
    public static bool IsConfiguredSlot =>
        Plugin.APSaveSlot > 0 &&
        SaveSlots.Active + 1 == Plugin.APSaveSlot;

    internal static void RecoverLocations()
    {
        if (!IsActive || GameSave.IsRestoring)
        {
            return;
        }

        Plugin.ModLog.LogInfo("Recovering saved location checks...");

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
        foreach (var entry in WorldLocationCatalog.BySafeKey)
        {
            if (GameSave.IsDestroyed(entry.Key))
            {
                APClient.SendLocation(
                    entry.Value.LocationId
                );
            }
        }

        var stats = StatUpgrades.Config.Stats;

        for (int i = 0; i < StatUpgrades.StatCount; i++)
        {
            string upgradeId = stats[i].Id;

            // Ignore upgrades that aren't in our catalogue.
            if (!UpgradeCatalog.ById.TryGetValue(upgradeId, out var upgrade))
            {
                continue;
            }

            int purchasedLevel = StatUpgrades.LevelOf(
                StatUpgrades.LocalPeer, i
            );

            // Recover every previously purchased level.
            for (int level = 1;
                 level <= purchasedLevel &&
                 level <= upgrade.LocationIds.Length;
                 level++)
            {
                APClient.SendLocation(upgrade.LocationIds[level - 1]);
            }
        }
        int currentOs = StatUpgrades.PcLevel;

        for (int level = OSUpgradeData.StartingLevel + 1;
             level <= currentOs &&
             level <= OSUpgradeData.MaximumLevel;
             level++)
        {
            APClient.SendLocation(
                OSUpgradeData.LocationIdForLevel(level)
            );
        }

        int downloads = GameSave.SignalDownloads;

        for (int download = 1;
             download <= downloads &&
             download <= SatelliteData.MaximumDownloads;
             download++)
        {
            APClient.SendLocation(
                SatelliteData.LocationIdForDownload(download)
            );
        }

    }

    public static bool IsActive =>
        _sessionReady &&
        IsConfiguredSlot &&
        IsSupportedMode;


    public static bool IsSupportedMode =>
        !GameSave.IsNewGamePlus &&
        !GameSave.IsNoReboot &&
        !GameSave.IsMemorySession &&
        !GameSave.IsGuestSession;
}