using System;
using BAP.SCRAP;
using UnityEngine;

using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP;

public class APGameThread : MonoBehaviour
{
  public APGameThread(IntPtr pointer)
      : base(pointer)
  {
  }

  private void Update()
  {
    Plugin.TryAutoConnect();
    APClient.ProcessPendingConnectionSettings();
    CleanupTracker.Poll();
    APGoalTracker.CheckGoal();
    APOneTimeItems.Poll();

    if (GameThreadQueue.IsEmpty &&
        !APClient.HasPendingTrinkets)
    {
      return;
    }

    if (!APSaveState.IsActive || GameSave.IsRestoring)
    {
      return;
    }

    GameThreadQueue.ProcessPending();

    APClient.ProcessPendingTrinkets();
  }
}