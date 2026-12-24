using BAP.SCRAP;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;

namespace ScrapScrapAP.Patches;

[HarmonyPatch]
internal static class SaveResetDiagnosticPatch
{
  private static IEnumerable<MethodBase> TargetMethods()
  {
    yield return AccessTools.Method(
        typeof(GameSaveData),
        nameof(GameSaveData.NewGame)
    );

    yield return AccessTools.Method(
        typeof(GameSave),
        nameof(GameSave.WipeActiveSlot)
    );

    yield return AccessTools.Method(
        typeof(GameSave),
        nameof(GameSave.WipeSession)
    );
  }

  [HarmonyPrefix]
  private static void Prefix(MethodBase __originalMethod)
  {
    Plugin.ModLog.LogInfo(
        $"[Save Reset] {__originalMethod.Name} | " +
        $"Active slot: {SaveSlots.Active + 1}"
    );
  }
}

[HarmonyPatch(typeof(GameSave), nameof(GameSave.DeleteSlot))]
internal static class DeleteSlotDiagnosticPatch
{
  [HarmonyPrefix]
  private static void Prefix(int __0)
  {
    Plugin.ModLog.LogInfo(
        $"[Save Reset] Deleting slot: {__0 + 1}"
    );
  }
}