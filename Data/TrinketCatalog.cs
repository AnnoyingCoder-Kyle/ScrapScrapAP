using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ScrapScrapAP.Data;

internal static class TrinketCatalog
{
  internal static Dictionary<long, TrinketDefinition>
      ByItemId
  { get; } = new();

  internal static Dictionary<string, TrinketDefinition>
      ByGameId
  { get; } = new();

  internal static void Load()
  {
    string directory = Path.GetDirectoryName(
        typeof(Plugin).Assembly.Location
    ) ?? BepInEx.Paths.PluginPath;

    string path = Path.Combine(
        directory, "Data", "trinkets.json"
    );

    var trinkets = JsonSerializer.Deserialize<
        List<TrinketDefinition>
    >(File.ReadAllText(path));

    if (trinkets == null)
    {
      throw new InvalidDataException(
          "Failed to deserialize trinket catalogue."
      );
    }

    ByItemId.Clear();
    ByGameId.Clear();

    foreach (var trinket in trinkets)
    {
      ByItemId.Add(trinket.ItemId, trinket);
      ByGameId.Add(trinket.GameId, trinket);
    }

    Plugin.ModLog.LogInfo(
        $"Loaded {ByItemId.Count} trinket definitions."
    );
  }
}