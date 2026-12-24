using System;
using UnityEngine;
using BAP.SCRAP;
using Unity.Entities;
using Unity.Transforms;

namespace ScrapScrapAP.Rewards;

internal static class TrapRewards
{
    internal static bool TryDropInventory()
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
            if (!em.HasComponent<LocalTransform>(player) ||
                !em.HasComponent<PlayerOxygen>(player))
            {
                return false;
            }

            PlayerOxygen oxygen =
                em.GetComponentData<PlayerOxygen>(player);

            // Avoid activating during fainting or blocked states.
            if (oxygen.IsFaintPending ||
                oxygen.GainBlocked != 0)
            {
                return false;
            }

            LocalTransform transform =
                em.GetComponentData<LocalTransform>(player);

            ActorInventory inventory =
                ActorInventory.Read(em, player);

            Plugin.ModLog.LogInfo(
                $"Inventory Drop | " +
                $"Scrap: {inventory.ScrapCount} | " +
                $"Cubes: {inventory.TrashCubeCount} | " +
                $"Power: {inventory.PowerCount} | " +
                $"RAM: {inventory.RamCount} | " +
                $"Discs: {inventory.FloppyCount}"
            );

            // Ask the game to drop inventory at the player.
            ActorInventoryDump.DumpAllAt(
                em,
                player,
                transform.Position
            );

            Plugin.ModLog.LogInfo("Inventory Drop trap activated.");

            return true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError(
                $"Inventory Drop failed: {ex.Message}"
            );

            return false;
        }
    }
    private static bool _warnedMissingSuperJumpLaunch;
    private static bool _warnedPendingJump;

    internal static bool TrySuperJump()
    {
        if (!APSaveState.IsActive || GameSave.IsRestoring)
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

        if (!em.Exists(player))
        {
            return false;
        }

        try
        {
            if (!em.HasComponent<PlayerOxygen>(player))
            {
                return false;
            }

            var oxygen = em.GetComponentData<PlayerOxygen>(player);

            if (oxygen.IsFaintPending)
            {
                return false;
            }

            if (!em.HasComponent<PlayerSuperJumpLaunch>(player))
            {
                if (!_warnedMissingSuperJumpLaunch)
                {
                    Plugin.ModLog.LogWarning(
                        "Super Jump Trap: Launch component not found."
                    );

                    _warnedMissingSuperJumpLaunch = true;
                }

                return false;
            }

            _warnedMissingSuperJumpLaunch = false;

            // Check whether the component supports enabling and disabling.
            var typeIndex =
                TypeManager.GetTypeIndex<PlayerSuperJumpLaunch>();

            if (!typeIndex.IsEnableable)
            {
                if (!_warnedPendingJump)
                {
                    Plugin.ModLog.LogWarning(
                        "Super Jump Launch is not an enableable component."
                    );

                    _warnedPendingJump = true;
                }

                return false;
            }

            var launch =
                em.GetComponentData<PlayerSuperJumpLaunch>(player);

            bool enabled =
                em.IsComponentEnabled<PlayerSuperJumpLaunch>(player);

            // Only wait if there is an active jump request.
            if (enabled && launch.Height > 0f)
            {
                if (!_warnedPendingJump)
                {
                    Plugin.ModLog.LogWarning(
                        $"Super Jump Trap waiting. Pending height: {launch.Height}"
                    );

                    _warnedPendingJump = true;
                }

                return false;
            }

            _warnedPendingJump = false;

            Plugin.ModLog.LogInfo(
                $"Super Jump | Enabled: {enabled} | Previous height: {launch.Height}"
            );

            // Set the requested jump height.
            launch.Height = 8f;

            em.SetComponentData<PlayerSuperJumpLaunch>(
                player,
                launch
            );

            // Activate the launch component.
            em.SetComponentEnabled<PlayerSuperJumpLaunch>(
                player,
                true
            );

            Plugin.ModLog.LogInfo(
                "Super Jump Trap launch requested."
            );

            return true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError(
                $"Super Jump Trap failed: {ex.Message}"
            );

            return false;
        }
    }
    private static float _staticInterferenceUntil;
    private static bool _staticInterferenceReported;

    internal static bool TryStaticInterference()
    {
        if (!APSaveState.IsActive || GameSave.IsRestoring)
        {
            return false;
        }

        _staticInterferenceUntil = Time.time + 3f;
        _staticInterferenceReported = false;

        Plugin.ModLog.LogInfo(
            "Static Interference Trap requested."
        );

        return true;
    }

    internal static bool IsStaticInterferenceActive()
    {
        return APSaveState.IsActive &&
               !GameSave.IsRestoring &&
               Time.time < _staticInterferenceUntil;
    }

    internal static void ClearStaticInterference()
    {
        _staticInterferenceUntil = 0f;
        _staticInterferenceReported = false;
    }

    internal static void ReportStaticInterference()
    {
        if (_staticInterferenceReported)
        {
            return;
        }

        _staticInterferenceReported = true;

        Plugin.ModLog.LogInfo(
            "Static Interference Trap applied to HUD."
        );
    }
}