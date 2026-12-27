using System;
using BAP.SCRAP;
using UnityEngine;
using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP;

// BepInEx registers this MonoBehaviour so Unity calls Update on its main thread.
public class APGameThread : MonoBehaviour
{
    public APGameThread(IntPtr pointer) : base(pointer)
    {
    }

    private void Update()
    {
        // Connection activation and pure permission counters can run in the main menu.
        Plugin.TryAutoConnect();
        APClient.ProcessPendingActivation();
        APClient.ProcessPendingPermissions();

        // Native ECS operations and location checks require an active Standard AP save.
        if (!APSaveState.IsActive || GameSave.IsRestoring)
        {
            return;
        }

        CleanupTracker.Poll();
        APGoalTracker.CheckGoal();
        APOneTimeItems.Poll();
        APClient.ProcessPendingTrinkets();
    }
}
