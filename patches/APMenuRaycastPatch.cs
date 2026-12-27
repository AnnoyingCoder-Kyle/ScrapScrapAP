using HarmonyLib;
using UnityEngine.EventSystems;
using ScrapScrapAP.UI;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(
    typeof(EventSystem),
    nameof(EventSystem.RaycastAll)
)]
internal static class APMenuRaycastPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
            Il2CppSystem.Collections.Generic.List<RaycastResult> __1
    )
    {
        if (!APMenu.BlocksNativePointerInput)
        {
            return true;
        }

        // Prevent native UI from finding a clickable target.
        __1.Clear();

        return false;
    }
}
