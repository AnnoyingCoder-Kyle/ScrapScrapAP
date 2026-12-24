using HarmonyLib;
using BAP.SCRAP;

using System.Collections.Generic;
using BepInEx.Configuration;

using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(StatUpgrades), nameof(StatUpgrades.TryBuy))]
internal static class UpgradePurchasePatch
{


    [HarmonyPrefix]
    private static bool Prefix(
      byte __1, int __2, ref bool __result)
    {
        if (!APSaveState.IsActive)
        {
            return true;
        }
        // OS Only mode uses vanilla upgrade purchase requirements.
        if (APClient.UpgradeMode == APUpgradeMode.OsOnly)
        {
            return true;
        }
        string upgradeId = StatUpgrades.Config.Stats[__2].Id;
        int currentLevel = StatUpgrades.LevelOf(__1, __2);

        // Find the maximum permitted level.

        int maxLevel = UpgradePermissions.GetAllowedLevel(upgradeId);

        if (currentLevel < maxLevel)
        {
            Plugin.ModLog.LogInfo(
                $"Allowed: {upgradeId} | Level {currentLevel + 1}"
            );

            return true;
        }

        // Permission is missing or the maximum has been reached.
        Plugin.ModLog.LogInfo(
            $"Blocked: {upgradeId} | Current level {currentLevel}"
        );

        __result = false;
        return false;
    }

    [HarmonyPostfix]
    private static void Postfix(
        byte __1, int __2, bool __result)
    {
        if (!APSaveState.IsActive)
        {
            return;
        }
        // Ignore unsuccessful purchases.
        if (!__result)
        {
            return;
        }

        string upgradeId = StatUpgrades.Config.Stats[__2].Id;
        int purchasedLevel = StatUpgrades.LevelOf(__1, __2);

        if (UpgradeCatalog.ById.TryGetValue(upgradeId, out var upgrade))
        {
            if (purchasedLevel > 0 &&
                purchasedLevel <= upgrade.LocationIds.Length)
            {
                long locationId = upgrade.LocationIds[purchasedLevel - 1];

                APClient.SendLocation(locationId);
            }
        }

        Plugin.ModLog.LogInfo(
            $"Location checked: {upgradeId}_{purchasedLevel}"
        );
    }

}