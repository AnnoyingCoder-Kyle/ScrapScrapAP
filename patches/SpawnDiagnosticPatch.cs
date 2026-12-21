using BAP.SCRAP;
using HarmonyLib;
using Unity.Mathematics;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(TowerWarp),
    nameof(TowerWarp.TryGetHomeSpawn))]
internal static class SpawnDiagnosticPatch
{
    private static void Postfix(
        bool __result,
        ref float3 __2,
        ref float __3)
    {
        if (Plugin.APSaveSlot != 0 || !__result)
        {
            return;
        }

        Plugin.ModLog.LogInfo(
            $"Home Spawn | X: {__2.x} | Y: {__2.y} | " +
            $"Z: {__2.z} | Yaw: {__3}"
        );
    }
}


[HarmonyPatch(typeof(TowerWarp),
    nameof(TowerWarp.TryGetBase))]
internal static class BaseDiagnosticPatch
{
    private static void Postfix(
        bool __result,
        ref float3 __1,
        ref float __2)
    {
        if (Plugin.APSaveSlot != 0 || !__result)
        {
            return;
        }

        Plugin.ModLog.LogInfo(
            $"Base Position | X: {__1.x} | Y: {__1.y} | " +
            $"Z: {__1.z} | Yaw: {__2}"
        );
    }
}