using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ScrapScrapAP.Archipelago;

// On-disk schema for slot-N.json. Keep the property names and schema version
// stable for existing Alpha bindings.
internal sealed class APRunData
{
    // The final satellite scan is not recorded as a fourth download.
    [JsonPropertyName("satellite_completed")]
    public bool SatelliteCompleted { get; set; }

    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("seed")]
    public string Seed { get; set; } = string.Empty;

    [JsonPropertyName("team")]
    public int Team { get; set; }

    [JsonPropertyName("player_slot")]
    public int PlayerSlot { get; set; }

    [JsonPropertyName("save_slot")]
    public int SaveSlot { get; set; }

    [JsonPropertyName("upgrade_mode")]
    public APUpgradeMode UpgradeMode { get; set; } = APUpgradeMode.ProgressivePermission;

    [JsonPropertyName("received_trinkets")]
    public List<long> ReceivedTrinkets { get; set; } = new();

    // Index of the next history entry, not an item ID or a count of applied traps.
    [JsonPropertyName("one_time_item_cursor")]
    public int OneTimeItemCursor { get; set; }

    internal bool Matches(APRunIdentity identity)
    {
        return Seed == identity.Seed &&
               Team == identity.Team &&
               PlayerSlot == identity.PlayerSlot &&
               SaveSlot == identity.SaveSlot;
    }
}
