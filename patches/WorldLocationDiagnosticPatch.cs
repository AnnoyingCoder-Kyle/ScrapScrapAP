using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using BAP.SCRAP;
using HarmonyLib;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.MarkPlaying))]
internal static class WorldLocationDiagnosticPatch
{
    private static void Postfix()
    {
        // Only run when AP integration is disabled.
        if (Plugin.APSaveSlot != 0 || GameSave.IsRestoring)
        {
            return;
        }

        try
        {
            ExportLocations();
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning(
                $"World location export failed: {ex}"
            );
        }
    }

    private static void ExportLocations()
    {
        var registered = WorldScan._sRegistered;

        if (registered == null)
        {
            return;
        }

        var rows = new List<string>
        {
            "game_id,type,x,y,z"
        };

        for (int i = 0; i < registered.Count; i++)
        {
            var scannable = registered[i];

            if (scannable == null ||
                WorldScan.IsDestroyed(scannable))
            {
                continue;
            }

            var type = scannable.ScannableType;

            // Only export objects we're interested in.
            if (type != ScannableType.Puzzle &&
                type != ScannableType.Relic &&
                type != ScannableType.Safe &&
                type != ScannableType.Satellite)
            {
                continue;
            }

            string id = scannable.SaveId;
            var position = scannable.WorldPosition;

            rows.Add(string.Join(",",
                id,
                type.ToString(),
                position.x.ToString(CultureInfo.InvariantCulture),
                position.y.ToString(CultureInfo.InvariantCulture),
                position.z.ToString(CultureInfo.InvariantCulture)
            ));
        }

        string directory = Path.GetDirectoryName(
            typeof(Plugin).Assembly.Location
        )!;

        string path = Path.Combine(
            directory,
            $"WorldScannables-Slot{SaveSlots.Active + 1}.csv"
        );

        File.WriteAllLines(path, rows);

        Plugin.ModLog.LogInfo(
            $"Exported {rows.Count - 1} world scannables to {path}"
        );
    }
}