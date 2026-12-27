using BAP.SCRAP;
using HarmonyLib;
using UnityEngine;
using ScrapScrapAP.Rewards;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(
    typeof(PlayerFaintWarningView),
    nameof(PlayerFaintWarningView.LateUpdate)
)]
internal static class StaticInterferencePatch
{
    private const float TrapIntensity = 0.8f;

    private static PlayerFaintWarningView _affectedView = null!;
    private static float _naturalIntensity;
    private static bool _writingOverride;

    [HarmonyPostfix]
    private static void Postfix(PlayerFaintWarningView __instance)
    {
        if (!TrapRewards.IsStaticInterferenceActive())
        {
            // Restore the genuine battery warning.
            if (_affectedView == __instance)
            {
                WriteIntensity(__instance, _naturalIntensity);
                _affectedView = null!;
            }

            return;
        }

        // Preserve genuine low-battery warnings even if they are stronger than the trap.
        if (_affectedView != __instance)
        {
            _affectedView = __instance;
            _naturalIntensity = __instance.Intensity;
        }

        WriteIntensity(
                __instance,
                Mathf.Max(_naturalIntensity, TrapIntensity)
        );

        TrapRewards.ReportStaticInterference();
    }

    internal static void CaptureGameIntensity(
            PlayerFaintWarningView view,
            ref float intensity
    )
    {
        // Ignore changes made by our own patch.
        if (_writingOverride)
        {
            return;
        }

        if (TrapRewards.IsStaticInterferenceActive())
        {
            _affectedView = view;
            _naturalIntensity = intensity;

            intensity = Mathf.Max(
                    intensity,
                    TrapIntensity
            );
        }
        else if (_affectedView == view)
        {
            _naturalIntensity = intensity;
        }
    }

    private static void WriteIntensity(
            PlayerFaintWarningView view,
            float intensity
    )
    {
        if (Mathf.Approximately(view.Intensity, intensity))
        {
            return;
        }

        _writingOverride = true;

        try
        {
            view.Intensity = intensity;
        }
        finally
        {
            _writingOverride = false;
        }
    }
}

[HarmonyPatch(
    typeof(PlayerFaintWarningView),
    nameof(PlayerFaintWarningView.Intensity),
    MethodType.Setter
)]
internal static class StaticInterferenceIntensityPatch
{
    [HarmonyPrefix]
    private static void Prefix(
            PlayerFaintWarningView __instance,
            ref float __0
    )
    {
        StaticInterferencePatch.CaptureGameIntensity(
                __instance,
                ref __0
        );
    }
}
