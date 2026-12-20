using HarmonyLib;
using BAP.SCRAP;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(ProgressionLog), nameof(ProgressionLog.RecordSkill))]
internal static class UpgradePatch
{
    [HarmonyPostfix]
    private static void Postfix(string __0, string __1, int __2, int __3)
    {
        if (!APSaveState.IsActive)
{
    return;
}
        Plugin.ModLog.LogInfo($"Upgrade purchased: {__0} | ID: {__1} | Cost: {__2} | Held: {__3}");
    }
}