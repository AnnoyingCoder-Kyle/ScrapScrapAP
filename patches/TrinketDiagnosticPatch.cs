using BAP.SCRAP;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;

namespace ScrapScrapAP.Patches;

[HarmonyPatch]
internal static class TrinketDiagnosticPatch
{
  private static IEnumerable<MethodBase> TargetMethods()
  {
    // Find both ApplyRelic overloads.
    foreach (var method in typeof(SkillGrant).GetMethods(
        BindingFlags.Public |
        BindingFlags.Static |
        BindingFlags.DeclaredOnly))
    {
      if (method.Name == nameof(SkillGrant.ApplyRelic) ||
          method.Name == nameof(SkillGrant.ApplySavedRelics))
      {
        yield return method;
      }
    }

    yield return AccessTools.Method(
        typeof(GameSave),
        nameof(GameSave.RecordRelic)
    );

    yield return AccessTools.Method(
        typeof(GameSave),
        nameof(GameSave.GrantSavedRelics)
    );

    yield return AccessTools.Method(
        typeof(ActorRelicScrapBot),
        nameof(ActorRelicScrapBot.Apply)
    );
  }

  [HarmonyPrefix]
  private static void Prefix(MethodBase __originalMethod)
  {
    Plugin.ModLog.LogInfo(
        $"[Trinket] Enter: " +
        $"{__originalMethod.DeclaringType.Name}." +
        $"{__originalMethod.Name} | " +
        $"Parameters: {__originalMethod.GetParameters().Length}"
    );
    if (__originalMethod.Name == nameof(GameSave.GrantSavedRelics))
    {
      Plugin.ModLog.LogInfo(
          $"[Trinket Restore] " +
          $"Slot: {SaveSlots.Active + 1} | " +
          $"NewGamePlus: {GameSave.IsNewGamePlus} | " +
          $"NoReboot: {GameSave.IsNoReboot} | " +
          $"Restoring: {GameSave.IsRestoring} | " +
          $"AP Active: {APSaveState.IsActive}"
      );
    }
  }

  [HarmonyPostfix]
  private static void Postfix(MethodBase __originalMethod)
  {
    Plugin.ModLog.LogInfo(
        $"[Trinket] Exit: " +
        $"{__originalMethod.DeclaringType.Name}." +
        $"{__originalMethod.Name}"
    );
  }
}