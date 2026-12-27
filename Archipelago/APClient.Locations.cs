using System;
using System.Collections.Generic;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Archipelago;

internal static partial class APClient
{
    // Native completion hooks and save recovery both use this common gate.
    // The seed determines which location IDs are enabled.
    internal static void SendLocation(long locationId)
    {
        if (!APSaveState.IsActive || RunData == null)
        {
            return;
        }

        var session = Session;

        if (session == null || !session.Socket.Connected)
        {
            // The native save is the source for recovering offline checks.
            Plugin.ModLog.LogInfo($"Location {locationId} not submitted: offline.");
            return;
        }

        if (!session.Locations.AllLocations.Contains(locationId) ||
            session.Locations.AllLocationsChecked.Contains(locationId))
        {
            return;
        }

        try
        {
            session.Locations.CompleteLocationChecks(locationId);
            Plugin.ModLog.LogInfo($"Submitted AP location: {locationId}");
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Failed to send location: {ex.Message}");
        }
    }

    // Polling cleanup can discover many milestones at once, especially after
    // reconnecting. Submit only the enabled, unchecked marks that are reached.
    internal static void SendCleanupChecks(int reachedMark)
    {
        if (!APSaveState.IsActive || RunData == null)
        {
            return;
        }

        var session = Session;

        if (session == null || !session.Socket.Connected)
        {
            return;
        }

        long maximumId = CleanupData.LocationIdForMark(reachedMark);
        var locations = new List<long>();

        foreach (long locationId in session.Locations.AllMissingLocations)
        {
            if (locationId > CleanupData.LocationBase && locationId <= maximumId)
            {
                locations.Add(locationId);
            }
        }

        if (locations.Count == 0)
        {
            return;
        }

        try
        {
            session.Locations.CompleteLocationChecksAsync(locations.ToArray());
            Plugin.ModLog.LogInfo($"Queued {locations.Count} cleanup check(s).");
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Cleanup submission failed: {ex.Message}");
        }
    }
}
