using System;
using System.IO;
using System.Text.Json;

namespace ScrapScrapAP.Archipelago;

internal static class APRunStore
{
  internal static bool TryBind(
      APRunIdentity identity,
      string directory,
      out APRunData data)

  {
    data = null!;

    if (identity.SaveSlot <= 0 ||
        string.IsNullOrWhiteSpace(identity.Seed))
    {
      return false;
    }

    try
    {
      Directory.CreateDirectory(directory);

      string path = Path.Combine(
          directory,
          $"slot-{identity.SaveSlot}.json"
      );

      if (File.Exists(path))
      {
        var existing = JsonSerializer.Deserialize<
            APRunData
        >(File.ReadAllText(path));

        if (existing == null ||
            existing.SchemaVersion != 1)
        {
          Plugin.ModLog.LogError(
              "Invalid AP save data."
          );

          return false;
        }

        if (!existing.Matches(identity))
        {
          Plugin.ModLog.LogWarning(
              "AP binding refused: " +
              "This save belongs to another run."
          );

          return false;
        }

        data = existing;

        Plugin.ModLog.LogInfo(
            $"Existing AP binding loaded: {path}"
        );

        return true;
      }

      var created = new APRunData
      {
        Seed = identity.Seed,
        Team = identity.Team,
        PlayerSlot = identity.PlayerSlot,
        SaveSlot = identity.SaveSlot
      };

      string json = JsonSerializer.Serialize(
          created,
          new JsonSerializerOptions
          {
            WriteIndented = true
          }
      );

      string temporaryPath = path + ".tmp";

      File.WriteAllText(temporaryPath, json);

      // Don't overwrite an existing binding.
      File.Move(temporaryPath, path);

      data = created;

      Plugin.ModLog.LogInfo(
          $"Created AP binding: {path}"
      );

      return true;
    }
    catch (Exception ex)
    {
      Plugin.ModLog.LogError(
          $"AP storage error: {ex}"
      );

      return false;
    }
  }
  internal static bool TrySave(APRunData data, string directory)
  {
    try
    {
      string path = Path.Combine(
          directory,
          $"slot-{data.SaveSlot}.json"
      );

      string tempPath = path + ".tmp";

      string json = JsonSerializer.Serialize(
          data,
          new JsonSerializerOptions
          {
            WriteIndented = true
          }
      );

      File.WriteAllText(tempPath, json);

      File.Move(tempPath, path, true);

      return true;
    }
    catch (Exception ex)
    {
      Plugin.ModLog.LogError(
          $"Failed to save AP data: {ex.Message}"
      );

      return false;
    }
  }
  internal static bool TryLoadForSlot(
    int saveSlot,
    string directory,
    out APRunData data)
  {
    data = null!;

    if (saveSlot <= 0)
    {
      return false;
    }

    try
    {
      string path = Path.Combine(
          directory,
          $"slot-{saveSlot}.json"
      );

      if (!File.Exists(path))
      {
        return false;
      }

      var loaded = JsonSerializer.Deserialize<APRunData>(
          File.ReadAllText(path)
      );

      if (loaded == null ||
          loaded.SchemaVersion != 1 ||
          loaded.SaveSlot != saveSlot ||
          string.IsNullOrWhiteSpace(loaded.Seed) ||
          loaded.ReceivedTrinkets == null)
      {
        return false;
      }

      data = loaded;

      return true;
    }
    catch (Exception ex)
    {
      Plugin.ModLog.LogError(
          $"Failed to load AP data: {ex.Message}"
      );

      return false;
    }
  }
}