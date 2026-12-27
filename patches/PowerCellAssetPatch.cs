using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(
    typeof(LevelScrapBuildBehaviour),
    nameof(LevelScrapBuildBehaviour.OnEnter)
)]
internal static class PowerCellAssetPatch
{
    internal static ActorScrap PowerCellAsset
    {
        get; private set;
    } = null!;

    private static void Postfix(
        LevelScrapBuildBehaviour __instance)
    {
        // Re-resolve the native asset when the level is built; never ship a game asset.
        PowerCellAsset = null!;

        try
        {
            var config = __instance._config;

            if (config == null)
            {
                return;
            }

            var asset = LevelScrap.PowerCellOf(config);

            if (asset == null ||
                asset.Kind != PickupKind.PowerCell)
            {
                return;
            }

            PowerCellAsset = asset;

            Plugin.ModLog.LogInfo(
                $"Power Cell asset found: {asset.SaveId}"
            );
        }
        catch (System.Exception ex)
        {
            Plugin.ModLog.LogError(
                $"Power Cell asset lookup failed: {ex.Message}"
            );
        }
    }
}
