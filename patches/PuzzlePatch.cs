using HarmonyLib;
using BAP.SCRAP;

using System.Collections.Generic;

using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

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

        if (WorldLocationCatalog.ByGameId.TryGetValue(
            __0, out var location) &&
            location.Type == "puzzle")
        {
            APClient.SendLocation(location.LocationId);
        }
    }
}