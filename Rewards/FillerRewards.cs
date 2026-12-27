using System;
using BAP.SCRAP;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using ScrapScrapAP.Patches;

namespace ScrapScrapAP.Rewards;

internal static class FillerRewards
{
    private static bool _reportedBatteryError;

    internal static bool TryRefillBattery()
    {
        if (!APSaveState.IsActive ||
                GameSave.IsRestoring)
        {
            return false;
        }

        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            return false;
        }

        EntityManager em = world.EntityManager;

        if (!PlayerLocal.TryGetEntity(em, out Entity player))
        {
            return false;
        }

        try
        {
            if (!em.HasComponent<PlayerOxygen>(player))
            {
                return false;
            }

            PlayerOxygen oxygen =
                    em.GetComponentData<PlayerOxygen>(player);

            if (oxygen.Max <= 0 ||
                    oxygen.GainBlocked != 0 ||
                    oxygen.IsFaintPending)
            {
                return false;
            }

            // Consume the reward if already at full battery.
            if (oxygen.Current >= oxygen.Max)
            {
                Plugin.ModLog.LogInfo(
                        "Battery refill received: Already full."
                );

                return true;
            }

            float previous = oxygen.Current;

            if (!oxygen.TryRefill())
            {
                return false;
            }

            // ECS GetComponentData returns a struct copy. Write it back to update the entity.
            em.SetComponentData<PlayerOxygen>(
                    player, oxygen
            );

            Plugin.ModLog.LogInfo(
                    $"Battery refill | Before: {previous:F2} | " +
                    $"After: {oxygen.Current:F2} | " +
                    $"Maximum: {oxygen.Max:F2}"
            );

            _reportedBatteryError = false;

            return true;
        }
        catch (Exception ex)
        {
            if (!_reportedBatteryError)
            {
                Plugin.ModLog.LogError(
                        $"Battery refill failed: {ex.Message}"
                );

                _reportedBatteryError = true;
            }

            return false;
        }
    }

    internal static bool TrySpawnPowerCell()
    {
        if (!APSaveState.IsActive ||
                GameSave.IsRestoring)
        {
            return false;
        }

        var asset = PowerCellAssetPatch.PowerCellAsset;

        if (asset == null)
        {
            return false;
        }

        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            return false;
        }

        EntityManager em = world.EntityManager;

        if (!PlayerLocal.TryGetEntity(em, out Entity player))
        {
            return false;
        }

        try
        {
            if (!em.HasComponent<LocalTransform>(player) ||
                    !em.HasComponent<PlayerOxygen>(player))
            {
                return false;
            }

            PlayerOxygen oxygen =
                    em.GetComponentData<PlayerOxygen>(player);

            if (oxygen.IsFaintPending ||
                    oxygen.GainBlocked != 0)
            {
                return false;
            }

            LocalTransform transform =
                    em.GetComponentData<LocalTransform>(player);

            // Spawn slightly above and beside the player.
            float3 position = transform.Position +
                    new float3(0.5f, 0.5f, 0f);

            Entity spawned = asset.CreateScrap(
                    em,
                    position,
                    quaternion.identity,
                    new float3(0f, 0f, 0f),
                    new float3(0f, 0f, 0f)
            );

            if (!em.Exists(spawned))
            {
                return false;
            }

            Plugin.ModLog.LogInfo(
                    "AP Power Cell pickup spawned."
            );

            return true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError(
                    $"Power Cell spawn failed: {ex.Message}"
            );

            return false;
        }
    }
}
