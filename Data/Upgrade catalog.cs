using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ScrapScrapAP.Data;

internal static class UpgradeCatalog
{
    internal static Dictionary<string, UpgradeDefinition> ById

        { get; private set; } = new();

    internal static Dictionary<long, UpgradeDefinition> ByItemId
        { get; private set; } = new();

    internal static void Load()
    {
        string directory = Path.GetDirectoryName(
            typeof(Plugin).Assembly.Location
        )!;

        string path = Path.Combine(
            directory, "Data", "upgrades.json"
        );

        var upgrades = JsonSerializer.Deserialize<List<UpgradeDefinition>>(
            File.ReadAllText(path)
        ) ?? throw new InvalidDataException("Invalid upgrade database.");

        ById = upgrades.ToDictionary(u => u.Id);
        ByItemId = upgrades.ToDictionary(u => u.ItemId);

        Plugin.ModLog.LogInfo(
            $"Loaded {upgrades.Count} upgrade categories with " +
            $"{upgrades.Sum(u => u.PurchasableMax)} purchasable levels " +
            $"({upgrades.Sum(u => u.MaxLevel)} defined)."
        );
    }
}