using System;
using System.IO;
using System.Text.Json;

namespace ScrapScrapAP.Archipelago;

internal static class APRunStore
{
  internal static bool TryPrepareBinding(
    APRunIdentity identity,
    string directory,
    out APRunData data,
    out bool existingBinding,
    out APRunData previousBinding)
  {
    existingBinding = false;
    previousBinding = null!;
    data = null!;
    existingBinding = false;

    if (identity.SaveSlot <= 0 ||
        string.IsNullOrWhiteSpace(identity.Seed))
    {
      return false;
    }

    string path = Path.Combine(
        directory,
        $"slot-{identity.SaveSlot}.json"
    );

    if (File.Exists(path))
    {
      if (!TryLoadForSlot(
          identity.SaveSlot,
          directory,
          out var existing))
      {
        return false;
      }

      if (existing.Matches(identity))
      {
        existingBinding = true;
        data = existing;

        return true;
      }

      // Remember the existing binding.
      // Do not overwrite it yet.
      previousBinding = existing;
    }

    // Prepare a new binding in memory only.
    data = new APRunData
    {
      Seed = identity.Seed,
      Team = identity.Team,
      PlayerSlot = identity.PlayerSlot,
      SaveSlot = identity.SaveSlot
    };

    return true;
  }

  internal static bool TryReplaceBinding(
    APRunData newData,
    APRunData previousBinding,
    string directory)
  {
    try
    {
      var previousIdentity = new APRunIdentity(
          previousBinding.Seed,
          previousBinding.Team,
          previousBinding.PlayerSlot,
          previousBinding.SaveSlot
      );

      // Ensure the original binding has not changed.
      if (!TryLoadForSlot(
          newData.SaveSlot,
          directory,
          out var current) ||
          !current.Matches(previousIdentity))
      {
        return false;
      }

      string path = Path.Combine(
          directory,
          $"slot-{newData.SaveSlot}.json"
      );

      string backupDirectory = Path.Combine(
          directory,
          "Backups"
      );

      Directory.CreateDirectory(backupDirectory);

      string backupPath = Path.Combine(
          backupDirectory,
          $"slot-{newData.SaveSlot}-" +
          $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-" +
          $"{Guid.NewGuid():N}.json"
      );

      // Copy the old binding before replacing it.
      File.Copy(path, backupPath, false);

      Plugin.ModLog.LogInfo(
          $"Previous AP binding backed up: {backupPath}"
      );

      return TrySave(
          newData,
          directory,
          overwrite: true
      );
    }
    catch (Exception ex)
    {
      Plugin.ModLog.LogError(
          $"AP binding replacement failed: {ex.Message}"
      );

      return false;
    }
  }

  internal static bool TrySave(
    APRunData data,
    string directory,
    bool overwrite = true)
  {
    try
    {
      Directory.CreateDirectory(directory);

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

      File.Move(tempPath, path, overwrite);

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