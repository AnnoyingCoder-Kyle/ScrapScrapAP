using System;
using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(StatUpgrades), nameof(StatUpgrades.TryBuyPc))]
internal static class OSUpgradePatch
{
    private static bool Prefix(
        out int __state,
        ref bool __result)
    {
        // Harmony carries the pre-purchase level into Postfix via __state.
        __state = StatUpgrades.PcLevel;

        // Allow normal behaviour in non-AP saves.
        if (!APSaveState.IsActive)
        {
            return true;
        }

        int permissions = UpgradePermissions.GetAllowedLevel(
            OSUpgradeData.PermissionId
        );

        int allowedOs = Math.Min(
            OSUpgradeData.MaximumLevel,
            OSUpgradeData.StartingLevel + permissions
        );

        if (__state < allowedOs)
        {
            return true;
        }

        Plugin.ModLog.LogInfo(
            $"OS purchase blocked. " +
            $"Current OS: {__state} | Allowed OS: {allowedOs}"
        );

        __result = false;
        return false;
    }

    private static void Postfix(bool __result, int __state)
    {
        if (!APSaveState.IsActive || !__result)
        {
            return;
        }

        int currentOs = StatUpgrades.PcLevel;

        if (currentOs > __state &&
            currentOs <= OSUpgradeData.MaximumLevel)
        {
            Plugin.ModLog.LogInfo(
                $"Purchased OS Level {currentOs}"
            );

            APClient.SendLocation(
                OSUpgradeData.LocationIdForLevel(currentOs)
            );
        }
    }
}
