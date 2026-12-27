using System.Collections.Generic;
using System.IO;

namespace ScrapScrapAP.Data;

internal static class TrinketCatalog
{
    internal static Dictionary<long, TrinketDefinition> ByItemId { get; } = new();

    internal static void Load()
    {
        var trinkets = CatalogFiles.Load<TrinketDefinition>("trinkets.json");

        ByItemId.Clear();
        var gameIds = new HashSet<string>();

        foreach (var trinket in trinkets)
        {
            ByItemId.Add(trinket.ItemId, trinket);

            if (!gameIds.Add(trinket.GameId))
            {
                throw new InvalidDataException($"Duplicate Trinket game ID: {trinket.GameId}");
            }
        }

        Plugin.ModLog.LogInfo($"Loaded {ByItemId.Count} Trinket definitions.");
    }
}
