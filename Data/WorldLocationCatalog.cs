using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ScrapScrapAP.Data;

internal static class WorldLocationCatalog
{
    internal static Dictionary<string, WorldLocationDefinition> ByGameId { get; private set; } =
        new();

    // Safes use numeric destroyed-object keys rather than puzzle/relic string IDs.
    internal static Dictionary<ulong, WorldLocationDefinition> BySafeKey { get; private set; } =
        new();

    internal static void Load()
    {
        var locations = CatalogFiles.Load<WorldLocationDefinition>("world_locations.json");
        ByGameId = locations.ToDictionary(location => location.GameId);

        var safes = new Dictionary<ulong, WorldLocationDefinition>();

        foreach (var location in locations)
        {
            if (location.Type != "safe")
            {
                continue;
            }

            if (!location.GameId.StartsWith("safe:") ||
                !ulong.TryParse(location.GameId.Substring(5), out ulong saveKey))
            {
                throw new InvalidDataException($"Invalid safe ID: {location.GameId}");
            }

            safes.Add(saveKey, location);
        }

        BySafeKey = safes;

        Plugin.ModLog.LogInfo(
            $"Loaded {locations.Count} world locations, including {BySafeKey.Count} safes.");
    }
}
