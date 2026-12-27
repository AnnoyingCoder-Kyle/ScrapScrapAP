using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.RecordSolvedPuzzle))]
internal static class PuzzlePatch
{
    // RecordSolvedPuzzle supplies the native puzzle ID after completion.
    // The normal RAM/disc rewards are left untouched.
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
