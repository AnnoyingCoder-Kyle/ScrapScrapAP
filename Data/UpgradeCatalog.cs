using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ScrapScrapAP.Data;

internal static class UpgradeCatalog
{
    // Purchases report native upgrade IDs, while AP item receipt uses numeric IDs.
    internal static Dictionary<string, UpgradeDefinition> ById { get; private set; } = new();
    internal static Dictionary<long, UpgradeDefinition> ByItemId { get; private set; } = new();

    internal static void Load()
    {
        var upgrades = CatalogFiles.Load<UpgradeDefinition>("upgrades.json");

        foreach (var upgrade in upgrades)
        {
            // Some raw native levels cannot be bought. Keep their reserved IDs,
            // but only treat the purchasable prefix as actual location checks.
            if (upgrade.PurchasableMax < 0 ||
                upgrade.PurchasableMax > upgrade.MaxLevel ||
                upgrade.LocationIds == null ||
                upgrade.LocationIds.Length < upgrade.PurchasableMax)
            {
                throw new InvalidDataException($"Invalid upgrade levels: {upgrade.Id}");
            }
        }

        // ToDictionary also rejects duplicate native or AP item IDs.
        ById = upgrades.ToDictionary(u => u.Id);
        ByItemId = upgrades.ToDictionary(u => u.ItemId);

        Plugin.ModLog.LogInfo(
            $"Loaded {upgrades.Count} upgrade categories with " +
            $"{upgrades.Sum(u => u.PurchasableMax)} purchasable levels " +
            $"({upgrades.Sum(u => u.MaxLevel)} defined).");
    }
}
