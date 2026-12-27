using System.Collections.Generic;
using System.Reflection;
using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

[HarmonyPatch]
internal static class SaveLifecyclePatch
{
    // Suspend AP hooks during native slot changes and save restoration.
    // Do not clear the AP binding: a native reload can still be the same run.
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(
                typeof(GameSave),
                nameof(GameSave.HoldWrites)
        );

        yield return AccessTools.Method(
                typeof(GameSave),
                nameof(GameSave.HoldWritesUntilPlay)
        );

        yield return AccessTools.Method(
                typeof(GameSave),
                nameof(GameSave.SwitchSlot)
        );

        yield return AccessTools.Method(
                typeof(GameSave),
                nameof(GameSave.WipeSession)
        );

        yield return AccessTools.Method(
                typeof(GameSave),
                nameof(GameSave.WriteSeededSession)
        );
    }

    [HarmonyPrefix]
    private static void Prefix(MethodBase __originalMethod)
    {
        APSaveState.MarkNotReady(__originalMethod.Name);
    }
}
