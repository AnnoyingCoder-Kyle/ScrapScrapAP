using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(EndSequenceController),
    nameof(EndSequenceController.TryBeginAfterSatelliteScan))]
internal static class VictoryDiagnosticPatch
{
    private static void Postfix(bool __result)
    {
        if (Plugin.APSaveSlot != 0 || !__result)
        {
            return;
        }

        Plugin.ModLog.LogInfo(
            $"Victory sequence started! " +
            $"Saved downloads: {GameSave.SignalDownloads}"
        );
    }
}