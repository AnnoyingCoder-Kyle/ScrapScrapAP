using System;
using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave),
    nameof(GameSave.RecordSignalDownloads))]
internal static class SatellitePatch
{
    private static void Prefix(out int __state)

    {
        __state = GameSave.SignalDownloads;
    }

    private static void Postfix(int __state)
    {
        if (!APSaveState.IsActive || GameSave.IsRestoring)
        {
            return;
        }

        int current = GameSave.SignalDownloads;

        Plugin.ModLog.LogInfo(
            $"Satellite goal diagnostic | Previous: {__state} | " +
            $"Current: {current}"
        );

        for (int download = Math.Max(1, __state + 1);
             download <= current &&
             download <= SatelliteData.MaximumDownloads;
             download++)
        {
            APClient.SendLocation(
                SatelliteData.LocationIdForDownload(download)
            );
        }
    }
}