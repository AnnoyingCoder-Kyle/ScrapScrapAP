using BAP.SCRAP;
using HarmonyLib;

using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.MarkPlaying))]
internal static class GameModeDiagnosticPatch
{
  [HarmonyPostfix]
  private static void Postfix()
  {
    APSaveState.MarkReady();
    APSaveState.RecoverLocations();
    Plugin.ModLog.LogInfo(
        $"Game Mode | " +
        $"Slot: {SaveSlots.Active + 1} | " +
        $"NewGamePlus: {GameSave.IsNewGamePlus} | " +
        $"NoReboot: {GameSave.IsNoReboot} | " +
        $"MemorySession: {GameSave.IsMemorySession} | " +
        $"GuestSession: {GameSave.IsGuestSession}"
    );

    Plugin.ModLog.LogInfo(
        $"AP Supported Mode: {APSaveState.IsSupportedMode} | " +
        $"AP Active: {APSaveState.IsActive}"
    );
  }
}