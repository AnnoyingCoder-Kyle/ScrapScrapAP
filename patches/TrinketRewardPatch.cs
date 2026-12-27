using System.Collections.Generic;
using System.Reflection;
using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

[HarmonyPatch]
internal static class TrinketRewardPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var method in typeof(SkillGrant).GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly))
        {
            if (method.Name == nameof(SkillGrant.ApplyRelic))
            {
                yield return method;
            }
        }
    }

    [HarmonyPrefix]
    private static bool Prefix(ActorRelic relic, ref bool __result)
    {
        // Allow vanilla rewards and deliberate AP grants.
        if (!APSaveState.IsActive || TrinketRewards.IsGranting)
        {
            return true;
        }

        Plugin.ModLog.LogInfo(
                $"Blocked original trinket reward: " +
                $"{relic.DisplayName} | ID: {relic.SaveId}"
        );

        // Let the native collection succeed without granting the vanilla effect.
        __result = true;

        return false;
    }
}
