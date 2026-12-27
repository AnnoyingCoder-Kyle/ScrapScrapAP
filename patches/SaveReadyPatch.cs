using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

// MarkPlaying can run twice while loading. Recovery is safe to repeat:
// APClient only submits locations that are enabled and still missing.
[HarmonyPatch(typeof(GameSave), nameof(GameSave.MarkPlaying))]
internal static class SaveReadyPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        APSaveState.MarkReady();

        if (APSaveState.IsConfiguredSlot)
        {
            Plugin.ModLog.LogDebug(
                $"Save slot {SaveSlots.Active + 1} | Standard mode: {APSaveState.IsSupportedMode} | " +
                $"AP active: {APSaveState.IsActive}");
        }

        if (APSaveState.IsActive)
        {
            APSaveState.RecoverLocations();
        }
    }
}
