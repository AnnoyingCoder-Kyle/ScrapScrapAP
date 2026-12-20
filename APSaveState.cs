using BAP.SCRAP;

using ScrapScrapAP.Archipelago;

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

int damageIndex = -1;
var stats = StatUpgrades.Config.Stats;

for (int i = 0; i < StatUpgrades.StatCount; i++)
{
    if (stats[i].Id == "damage")
    {
        damageIndex = i;
        break;
    }
}

if (damageIndex >= 0)
{
    int damageLevel = StatUpgrades.LevelOf(
        StatUpgrades.LocalPeer, damageIndex
    );

    Plugin.ModLog.LogInfo($"Recovered damage level: {damageLevel}");

    if (damageLevel >= 1)
{
    APClient.SendLocation(527985002);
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