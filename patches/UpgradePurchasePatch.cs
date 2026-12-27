using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(StatUpgrades), nameof(StatUpgrades.TryBuy))]
internal static class UpgradePurchasePatch
{
    // Harmony positional parameters: __1 = peer, __2 = stat index.
    // Returning false skips the original purchase and uses __result instead.
    [HarmonyPrefix]
    private static bool Prefix(byte __1, int __2, ref bool __result)
    {
        if (!APSaveState.IsActive || APClient.UpgradeMode == APUpgradeMode.OsOnly)
        {
            return true;
        }

        string upgradeId = StatUpgrades.Config.Stats[__2].Id;
        int currentLevel = StatUpgrades.LevelOf(__1, __2);
        int maxLevel = UpgradePermissions.GetAllowedLevel(upgradeId);

        // Receiving permission does not pay the native purchase costs or bypass
        // the game's OS caps and prerequisite upgrades.
        if (currentLevel < maxLevel)
        {
            return true;
        }

        Plugin.ModLog.LogInfo($"Blocked: {upgradeId} | Current level {currentLevel}");
        __result = false;
        return false;
    }

    [HarmonyPostfix]
    private static void Postfix(byte __1, int __2, bool __result)
    {
        if (!APSaveState.IsActive || !__result)
        {
            return;
        }

        string upgradeId = StatUpgrades.Config.Stats[__2].Id;
        int purchasedLevel = StatUpgrades.LevelOf(__1, __2);

        if (UpgradeCatalog.ById.TryGetValue(upgradeId, out var upgrade) &&
            purchasedLevel > 0 &&
            purchasedLevel <= upgrade.PurchasableMax &&
            purchasedLevel <= upgrade.LocationIds.Length)
        {
            // The first purchasable level is array index zero.
            APClient.SendLocation(upgrade.LocationIds[purchasedLevel - 1]);
        }
    }
}
