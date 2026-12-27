using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.RecordDestroyed))]
internal static class SafePatch
{
    private static void Postfix(ulong __0)
    {
        // Immediately ignore ordinary destroyed objects.
        if (!WorldLocationCatalog.BySafeKey.TryGetValue(
            __0, out var location))
        {
            return;
        }

        if (!APSaveState.IsActive || GameSave.IsRestoring)
        {
            return;
        }

        APClient.SendLocation(location.LocationId);
    }
}
