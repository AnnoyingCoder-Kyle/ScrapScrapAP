using BAP.SCRAP;
using HarmonyLib;
using ScrapScrapAP.UI;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(
    typeof(SimulationController),
    nameof(SimulationController.LateUpdate)
)]
internal static class APMenuPausePatch
{
    private static SimulationController _ownedSimulation = null!;
    private static bool _changingPause;
    private static bool _nativePaused;
    private static bool _nativeHoldScaledTime;

    private static bool WantsPause =>
            APMenu.IsOpen &&
            APSaveState.IsActive &&
            !GameSave.IsRestoring;

    [HarmonyPrefix]
    private static void Prefix(SimulationController __instance)
    {
        if (_ownedSimulation == __instance)
        {
            if (!WantsPause)
            {
                ReleasePause();
            }

            return;
        }

        if (!WantsPause ||
                _ownedSimulation != null ||
                !__instance.IsSimulationRunning ||
                __instance.IsPaused)
        {
            return;
        }

        // Remember that we are responsible for this pause.
        _ownedSimulation = __instance;
        _nativePaused = false;
        _nativeHoldScaledTime = false;

        ChangePause(__instance, true, false);
    }

    internal static void ReleasePause()
    {
        var simulation = _ownedSimulation;

        _ownedSimulation = null!;

        if (simulation == null)
        {
            return;
        }

        ChangePause(
                simulation,
                _nativePaused,
                _nativeHoldScaledTime
        );
    }

    internal static void ObserveNativeRequest(
            SimulationController simulation,
            ref bool paused,
            bool holdScaledTime
    )
    {
        if (_changingPause ||
                _ownedSimulation != simulation)
        {
            return;
        }

        // Remember what the game actually requested.
        _nativePaused = paused;
        _nativeHoldScaledTime = holdScaledTime;

        if (WantsPause)
        {
            paused = true;
        }
        else
        {
            _ownedSimulation = null!;
        }
    }

    private static void ChangePause(
            SimulationController simulation,
            bool paused,
            bool holdScaledTime
    )
    {
        _changingPause = true;

        try
        {
            simulation.SetPaused(paused, holdScaledTime);
        }
        finally
        {
            _changingPause = false;
        }
    }
}

[HarmonyPatch(
    typeof(SimulationController),
    nameof(SimulationController.SetPaused)
)]
internal static class APMenuPauseRequestPatch
{
    [HarmonyPrefix]
    private static void Prefix(
            SimulationController __instance,
            ref bool __0,
            bool __1
    )
    {
        APMenuPausePatch.ObserveNativeRequest(
                __instance,
                ref __0,
                __1
        );
    }
}
