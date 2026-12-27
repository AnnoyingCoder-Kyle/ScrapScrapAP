using System;
using System.Text.Json.Serialization;

namespace ScrapScrapAP.Data;

public sealed class UpgradeDefinition
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("max_level")]
    public int MaxLevel { get; set; }

    [JsonPropertyName("item_id")]
    public long ItemId { get; set; }

    [JsonPropertyName("location_ids")]
    public long[] LocationIds { get; set; } = Array.Empty<long>();

    [JsonPropertyName("opens_at")]
    public int OpensAt { get; set; }

    [JsonPropertyName("os_caps")]
    public int[] OsCaps { get; set; } = Array.Empty<int>();

    [JsonPropertyName("purchasable_max")]
    public int PurchasableMax { get; set; }
}
