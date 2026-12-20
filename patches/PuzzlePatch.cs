using HarmonyLib;
using BAP.SCRAP;

using System.Collections.Generic;

using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.RecordSolvedPuzzle))]
internal static class PuzzlePatch
{
  private static readonly HashSet<string> RewardedPuzzles = new();
  
[HarmonyPostfix]
private static void Postfix(string __0)
{
    if (!APSaveState.IsActive)
{
    return;
}
    Plugin.ModLog.LogInfo($"Puzzle solved: {__0}");

    if (__0 == "ea22cc4adf31441483675aeb32726900")
    {
        
        APClient.SendLocation(527985000);
    }
}
}