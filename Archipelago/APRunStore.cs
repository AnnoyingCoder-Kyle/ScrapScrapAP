using System;
using System.IO;
using System.Text.Json;

namespace ScrapScrapAP.Archipelago;

internal static class APRunStore
{
    // AP bindings are separate from native saves and survive mod reinstalls.
    internal static string DirectoryPath =>
        Path.Combine(BepInEx.Paths.ConfigPath, "ScrapScrapAP");

    private static string GetSlotPath(string directory, int saveSlot)
    {
        return Path.Combine(directory, $"slot-{saveSlot}.json");
    }

    // Prepare in memory only; the main thread validates the native slot before
    // creating or replacing a binding. A mismatched binding requires confirmation.
    internal static bool TryPrepareBinding(
        APRunIdentity identity, string directory, out APRunData data,
        out bool existingBinding, out APRunData previousBinding)
    {
        data = null!;
        existingBinding = false;
        previousBinding = null!;

        if (identity.SaveSlot <= 0 || string.IsNullOrWhiteSpace(identity.Seed))
        {
            return false;
        }

        string path = GetSlotPath(directory, identity.SaveSlot);

        if (File.Exists(path))
        {
            if (!TryLoadForSlot(identity.SaveSlot, directory, out var existing))
            {
                return false;
            }

            if (existing.Matches(identity))
            {
                existingBinding = true;
                data = existing;
                return true;
            }

            previousBinding = existing;
        }

        data = new APRunData
        {
            Seed = identity.Seed,
            Team = identity.Team,
            PlayerSlot = identity.PlayerSlot,
            SaveSlot = identity.SaveSlot
        };

        return true;
    }

    internal static bool TryLoadForSlot(int saveSlot, string directory, out APRunData data)
    {
        data = null!;

        if (saveSlot <= 0)
        {
            return false;
        }

        try
        {
            string path = GetSlotPath(directory, saveSlot);

            if (!File.Exists(path))
            {
                return false;
            }

            var loaded = JsonSerializer.Deserialize<APRunData>(File.ReadAllText(path));

            // Reject incompatible or damaged bindings; do not silently reset them.
            if (loaded == null ||
                loaded.SchemaVersion != 1 ||
                loaded.SaveSlot != saveSlot ||
                string.IsNullOrWhiteSpace(loaded.Seed) ||
                loaded.ReceivedTrinkets == null ||
                loaded.OneTimeItemCursor < 0 ||
                loaded.PlayerSlot <= 0 ||
                loaded.Team < 0 ||
                (loaded.UpgradeMode != APUpgradeMode.ProgressivePermission &&
                 loaded.UpgradeMode != APUpgradeMode.OsOnly))
            {
                Plugin.ModLog.LogWarning($"Invalid AP binding for slot {saveSlot}.");
                return false;
            }

            data = loaded;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Failed to load AP data: {ex.Message}");
            return false;
        }
    }

    internal static bool TrySave(APRunData data, string directory, bool overwrite = true)
    {
        try
        {
            Directory.CreateDirectory(directory);
            string path = GetSlotPath(directory, data.SaveSlot);
            string tempPath = path + ".tmp";

            string json = JsonSerializer.Serialize(
                data, new JsonSerializerOptions { WriteIndented = true });

            // Write to a temporary file before replacing the active binding. A new
            // binding uses overwrite=false so an unexpected existing file is protected.
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, path, overwrite);

            return true;
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"Failed to save AP data: {ex.Message}");
            return false;
        }
    }

    internal static bool TryReplaceBinding(
        APRunData newData, APRunData previousBinding, string directory)
    {
        try
        {
            var previousIdentity = new APRunIdentity(
                previousBinding.Seed, previousBinding.Team,
                previousBinding.PlayerSlot, previousBinding.SaveSlot);

            // Re-check the previous identity in case the file changed during login.
            if (!TryLoadForSlot(newData.SaveSlot, directory, out var current) ||
                !current.Matches(previousIdentity))
            {
                return false;
            }

            string path = GetSlotPath(directory, newData.SaveSlot);
            string backupDirectory = Path.Combine(directory, "Backups");
            Directory.CreateDirectory(backupDirectory);

            string backupPath = Path.Combine(
                backupDirectory,
                $"slot-{newData.SaveSlot}-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");

            // Only the AP binding is backed up/replaced here, never the native save.
            File.Copy(path, backupPath, false);
            Plugin.ModLog.LogInfo($"Previous AP binding backed up: {backupPath}");

            return TrySave(newData, directory, overwrite: true);
        }
        catch (Exception ex)
        {
            Plugin.ModLog.LogError($"AP binding replacement failed: {ex.Message}");
            return false;
        }
    }
}
