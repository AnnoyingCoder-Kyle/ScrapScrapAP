using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using BAP.SCRAP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace ScrapScrapAP.Patches;

[HarmonyPatch(typeof(GameSave), nameof(GameSave.MarkPlaying))]
internal static class UpgradeCostDiagnosticPatch
{
    private static bool _exported;

    private static void Postfix()
    {
        if (Plugin.APSaveSlot != 0 ||
            GameSave.IsRestoring ||
            _exported)
        {
            return;
        }

        try
        {
            ExportCosts();
            _exported = true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogWarning(
                $"Upgrade cost export failed: {ex}"
            );
        }
    }
    private static int[] CopyInts(
      Il2CppStructArray<int> source)
  {
      if (source == null)
      {
          return Array.Empty<int>();
      }

      var result = new int[source.Length];

      for (int i = 0; i < source.Length; i++)
      {
          result[i] = source[i];
      }

      return result;
  }

  private static string[] CopyStrings(
      Il2CppStringArray source)
  {
      if (source == null)
      {
          return Array.Empty<string>();
      }

      var result = new string[source.Length];

      for (int i = 0; i < source.Length; i++)
      {
          result[i] = source[i];
      }

      return result;
  }
  private static void ExportCosts()
  {
      var config = StatUpgrades.Config;
      var osCosts = new List<object>();

      for (int os = 1; os <= StatUpgrades.PcLevelMax; os++)
      {
          osCosts.Add(new
          {
              os_level = os,
              version = config.VersionAt(os),
              ram = config.RamFor(os),
              power = config.PowerFor(os),
              floppy = config.FloppyFor(os)
          });
      }
      var upgradeCosts = new List<object>();
      var stats = config.Stats;

      for (int i = 0; i < StatUpgrades.StatCount; i++)
      {
          var stat = stats[i];

          upgradeCosts.Add(new
          {
              id = stat.Id,
              requires = CopyStrings(stat.Requires),
              prices = CopyInts(stat.Prices),
              ram_prices = CopyInts(stat.RamPrices),
              floppy_prices = CopyInts(stat.FloppyPrices)
          });
      }
    var export = new
    {
        use_requirements = config.UseRequirements,
        unlock_everything = config.UnlockEverything,
        os_costs = osCosts,
        upgrade_costs = upgradeCosts
    };

    string directory = Path.GetDirectoryName(
        typeof(Plugin).Assembly.Location
    )!;

    string path = Path.Combine(
        directory, "UpgradeCosts.json"
    );

    File.WriteAllText(
        path,
        JsonSerializer.Serialize(
            export,
            new JsonSerializerOptions
            {
                WriteIndented = true
            }
        )
    );

    Plugin.ModLog.LogInfo(
        $"Exported upgrade costs to {path}"
    );
  }
}