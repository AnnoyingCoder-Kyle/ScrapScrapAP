using HarmonyLib;
using BAP.SCRAP;

using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.RecordRelic))]
internal static class RelicPatch
{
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