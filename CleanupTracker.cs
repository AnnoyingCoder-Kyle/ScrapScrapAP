using System;
using BAP.SCRAP;
using Unity.Entities;
using UnityEngine;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

namespace ScrapScrapAP;

internal static class CleanupTracker
{
    private static float _nextPollTime;

    internal static void Poll()
    {
        if (Time.unscaledTime < _nextPollTime)
        {
            return;
        }

        _nextPollTime = Time.unscaledTime + 1f;

        // Only process the correct save and game mode.
        if (!APSaveState.IsActive ||
                GameSave.IsRestoring)
        {
            return;
        }

        var session = APClient.Session;

        if (session == null || !session.Socket.Connected)
        {
            return;
        }

        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            return;
        }

        LevelCleanup cleanup =
                LevelCleanup.OrDefault(world.EntityManager);

        if (cleanup.Valid == 0 ||
                cleanup.TargetCubes <= 0)
        {
            return;
        }

        int reachedMark = GetReachedMark(cleanup);

        APClient.SendCleanupChecks(reachedMark);
    }

    private static int GetReachedMark(LevelCleanup cleanup)
    {
        // The game considers the world fully cleaned.
        if (cleanup.Tidied != 0)
        {
            return CleanupData.MaximumMark;
        }

        // Calculate completed tenths of a percent.
        int mark = (int)(
                (long)cleanup.TowerCubes *
                CleanupData.MaximumMark /
                cleanup.TargetCubes
        );

        // Reserve the 100% milestone for actual completion.
        return Math.Clamp(
                mark,
                0,
                CleanupData.MaximumMark - 1
        );
    }
}
