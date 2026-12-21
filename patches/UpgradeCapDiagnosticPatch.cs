using System.Collections.Generic;
using BAP.SCRAP;
using HarmonyLib;
using System.IO;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.MarkPlaying))]
internal static class UpgradeCapDiagnosticPatch
{
    private static readonly HashSet<(int, int)> LoggedSnapshots = new();

    private static void Postfix()
{
    if (Plugin.APSaveSlot != 0 || GameSave.IsRestoring)
    {
        return;
    }

    int slot = SaveSlots.Active;
    int currentOs = StatUpgrades.PcLevel;
    int maxOs = StatUpgrades.PcLevelMax;

    if (currentOs < 1 || currentOs > maxOs)
    {
        return;
    }

    if (LoggedSnapshots.Contains((slot, currentOs)))
    {
        return;
    }

    var config = StatUpgrades.Config;
    var stats = config.Stats;

    // Prepare our CSV column headers.
    var headers = new List<string>
    {
        "id",
        "opens_at",
        "defined_max",
        "current_cap"
    };

    for (int os = 1; os <= maxOs; os++)
    {
        headers.Add($"os_{os}");
    }

    var rows = new List<string>();
    rows.Add(string.Join(",", headers));

    int mismatches = 0;

    for (int i = 0; i < StatUpgrades.StatCount; i++)
    {
        int actualCap = StatUpgrades.CapOf(i);

        var fields = new List<string>
        {
            stats[i].Id,
            config.OpensAt(i).ToString(),
            stats[i].MaxLevel.ToString(),
            actualCap.ToString()
        };

        for (int os = 1; os <= maxOs; os++)
        {
            int cap = config.MaxLevelAt(i, os);

            fields.Add(cap.ToString());

            if (os == currentOs && cap != actualCap)
            {
                mismatches++;
            }
        }

        rows.Add(string.Join(",", fields));
    }

    // Save the CSV alongside our plugin DLL.
    string directory = Path.GetDirectoryName(
        typeof(Plugin).Assembly.Location
    )!;

    string path = Path.Combine(
        directory,
        $"UpgradeCaps-Slot{slot + 1}-OS{currentOs}.csv"
    );

    File.WriteAllLines(path, rows);

    LoggedSnapshots.Add((slot, currentOs));

    Plugin.ModLog.LogInfo($"Upgrade caps exported: {path}");
    Plugin.ModLog.LogInfo($"Cap mismatches: {mismatches}");
}
}