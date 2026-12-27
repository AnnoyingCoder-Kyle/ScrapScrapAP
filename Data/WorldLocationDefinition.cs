using System.Text.Json.Serialization;

namespace ScrapScrapAP.Data;

internal sealed class WorldLocationDefinition
{
    [JsonPropertyName("game_id")]
    public string GameId { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("location_id")]
    public long LocationId { get; set; }
}
