using System;
using System.Collections.Generic;
using Archipelago.MultiClient.Net;
using BAP.SCRAP;
using ScrapScrapAP.Data;

namespace ScrapScrapAP.Archipelago;

internal static class APGoalTracker
{
    private static long _nextCheck;

    // Keep the report tied to this connection. A new seed/session must be checked again.
    private static ArchipelagoSession _reportedSession = null!;

    internal static void CheckGoal()
    {
        long now = Environment.TickCount64;
        if (now < _nextCheck)
        {
            return;
        }

        _nextCheck = now + 1000;

        var session = APClient.Session;
        var settings = APClient.GoalSettings;
        var data = APClient.RunData;

        if (session == null || settings == null || data == null ||
            !session.Socket.Connected || ReferenceEquals(_reportedSession, session) ||
            !APSaveState.IsActive || GameSave.IsRestoring)
        {
            return;
        }

        bool satelliteComplete = GameSave.SignalDownloads >= 4;

        // Count unique recognised AP Trinkets, not native pickup locations.
        var ownedTrinkets = new HashSet<long>();

        foreach (long itemId in data.ReceivedTrinkets)
        {
            if (TrinketCatalog.ByItemId.ContainsKey(itemId))
            {
                ownedTrinkets.Add(itemId);
            }
        }

        bool trinketsComplete = ownedTrinkets.Count >= settings.RequiredTrinkets;

        bool goalComplete = settings.Mode switch
        {
            APGoalMode.Satellite => satelliteComplete,
            APGoalMode.Trinkets => trinketsComplete,
            APGoalMode.Both => satelliteComplete && trinketsComplete,
            _ => false
        };

        if (!goalComplete)
        {
            return;
        }

        try
        {
            // The fourth scan is represented by AP's goal status, not a location ID.
            session.SetGoalAchieved();
            _reportedSession = session;

            Plugin.ModLog.LogInfo(
                $"Archipelago goal reported! Goal: {settings.Mode} | " +
                $"Satellite: {satelliteComplete} | " +
                $"Trinkets: {ownedTrinkets.Count}/{settings.RequiredTrinkets}");
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Failed to report AP goal: {ex.Message}");
        }
    }
}
