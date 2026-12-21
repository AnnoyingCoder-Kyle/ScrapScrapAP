using BAP.SCRAP;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;

namespace ScrapScrapAP.Patches;

[HarmonyPatch]
internal static class SaveLifecyclePatch
{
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