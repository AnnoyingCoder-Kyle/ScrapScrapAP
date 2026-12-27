using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.RecordRelic))]
internal static class TrinketLocationPatch
{
    // Recording a native Trinket is a location; the effect is granted separately.
    [HarmonyPostfix]
    private static void Postfix(string __0)
    {
        if (!APSaveState.IsActive)
        {
                return;
        }

        if (WorldLocationCatalog.ByGameId.TryGetValue(
                __0, out var location) &&
                location.Type == "relic")
        {
                APClient.SendLocation(location.LocationId);
        }
    }
}
