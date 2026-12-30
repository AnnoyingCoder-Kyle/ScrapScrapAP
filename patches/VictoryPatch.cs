using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(EndSequenceController),
    nameof(EndSequenceController.TryBeginAfterSatelliteScan))]
internal static class VictoryPatch
{
    [HarmonyPostfix]
    private static void Postfix(bool __result)
    {
        // Only record successful attempts to begin the ending.
        if (!__result || !APSaveState.IsActive)
        {
            return;
        }

        APGoalTracker.RecordSatelliteCompletion();
    }
}