using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ScrapScrapAP.Data;

internal static class CatalogFiles
{
    internal static List<T> Load<T>(string filename)
    {
        // Data travels with the mod DLL, not with the user's config or native save.
        string directory = Path.GetDirectoryName(typeof(Plugin).Assembly.Location)
                           ?? BepInEx.Paths.PluginPath;
        string path = Path.Combine(directory, "Data", filename);

        return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path))
               ?? throw new InvalidDataException($"Invalid catalogue: {filename}");
    }
}
