using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(
    typeof(GameSave),
    nameof(GameSave.GrantSavedRelics)
)]
internal static class TrinketRestorePatch
{
  [HarmonyPrefix]
  private static bool Prefix(ref SkillGrantContext __0)
  {
    if (!APSaveState.IsConfiguredSlot ||
        !APSaveState.IsSupportedMode)
    {
      return true;
    }

    TrinketRewards.RestoreReceived(ref __0);

    return false;
  }
}