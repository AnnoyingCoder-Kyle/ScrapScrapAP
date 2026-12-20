using BAP.SCRAP;

using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP;

internal static class APSaveState
{

internal static void RecoverLocations()
{
    if (!IsActive || GameSave.IsRestoring)
    {
        return;
    }

    Plugin.ModLog.LogInfo("Recovering saved location checks...");

    // Recover completed puzzles.
    if (GameSave.HasSolvedPuzzle(
        "ea22cc4adf31441483675aeb32726900"))
    {
        APClient.SendLocation(527985000);
    }

    // Recover collected trinkets.
    if (GameSave.HasRelic(
        "c1b8c36e501a41c29d0acf5856f509cc"))
    {
        APClient.SendLocation(527985001);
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

}

    internal static bool IsActive
    {
        get
        {
            return Plugin.APSaveSlot > 0 &&
                   SaveSlots.Active + 1 == Plugin.APSaveSlot;
        }
    }
}