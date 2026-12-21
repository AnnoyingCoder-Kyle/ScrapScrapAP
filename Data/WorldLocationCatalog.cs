using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

namespace ScrapScrapAP.Data;

internal static class WorldLocationCatalog
{
    internal static Dictionary<string, WorldLocationDefinition>
        ByGameId { get; private set; } = new();

        internal static Dictionary<ulong, WorldLocationDefinition>
        BySafeKey { get; private set; } = new();

    internal static void Load()
    {
        string directory = Path.GetDirectoryName(
            typeof(Plugin).Assembly.Location
        )!;

        string path = Path.Combine(
            directory, "Data", "world_locations.json"
        );

        var locations = JsonSerializer.Deserialize<
            List<WorldLocationDefinition>
        >(File.ReadAllText(path))
            ?? throw new InvalidDataException(
                "Invalid world location catalogue."
            );

        ByGameId = locations.ToDictionary(
            location => location.GameId
        );

        var safes = new Dictionary<ulong, WorldLocationDefinition>();

        foreach (var location in locations)
        {
            if (location.Type != "safe")
            {
                continue;
            }

            if (!location.GameId.StartsWith("safe:") ||
                !ulong.TryParse(
                    location.GameId.Substring(5),
                    out ulong saveKey))
            {
                throw new InvalidDataException(
                    $"Invalid safe ID: {location.GameId}"
                );
            }

            safes.Add(saveKey, location);
        }

        BySafeKey = safes;

        Plugin.ModLog.LogInfo(
            $"Loaded {locations.Count} world locations, " +
            $"including {BySafeKey.Count} safes."
        );
    }
}