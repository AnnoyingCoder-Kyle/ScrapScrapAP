using HarmonyLib;
using BAP.SCRAP;

using ScrapScrapAP.Archipelago;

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
    Plugin.ModLog.LogInfo($"Relic found: {__0}");
    if (__0 == "c1b8c36e501a41c29d0acf5856f509cc")
{
    APClient.SendLocation(527985001);
}
  }
}