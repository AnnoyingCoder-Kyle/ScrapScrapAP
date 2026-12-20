using HarmonyLib;
using BAP.SCRAP;

using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.SwitchSlot))]



[HarmonyPatch(typeof(GameSave), nameof(GameSave.MarkPlaying))]
internal static class MarkPlayingPatch
{
  [HarmonyPostfix]
  private static void PostFix()
  {
    APSaveState.RecoverLocations();
    
  }
}