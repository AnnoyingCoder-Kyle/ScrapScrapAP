using System;
using BAP.SCRAP;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine.InputSystem;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;
using ScrapScrapAP.UI;

namespace ScrapScrapAP;

[BepInPlugin("scrapscrap.archipelago", "SCRAPSCRAP Archipelago", "0.1.0")]
public class Plugin : BasePlugin
{
    internal static ManualLogSource ModLog = null!;

    private static ConfigFile _connectionConfig = null!;
    private static bool _autoConnectPending;

    internal static ConfigEntry<string> ServerSetting { get; private set; } = null!;
    internal static ConfigEntry<string> PlayerSetting { get; private set; } = null!;
    internal static ConfigEntry<string> PasswordSetting { get; private set; } = null!;
    internal static ConfigEntry<string> GameSetting { get; private set; } = null!;
    internal static ConfigEntry<int> SaveSlotSetting { get; private set; } = null!;
    internal static ConfigEntry<bool> AutoConnectSetting { get; private set; } = null!;
    internal static ConfigEntry<Key> MenuKey { get; private set; } = null!;

    // This is the validated AP slot, not necessarily the slot selected in the native menu.
    // Zero disables randomization. The configuration entry is only the requested slot.
    internal static int APSaveSlot { get; private set; }

    public override void Load()
    {
        ModLog = Log;

        MenuKey = Config.Bind(
            "Interface", "MenuKey", Key.F8,
            "Key used to open and close the Archipelago menu.");

        // Fail before installing any patches if a required table is missing or malformed.
        try
        {
            UpgradeCatalog.Load();
            WorldLocationCatalog.Load();
            TrinketCatalog.Load();
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to load AP catalogues: {ex}");
            return;
        }

        BindConnectionSettings();

        // Restore permanent Trinket ownership for offline native save restoration.
        // An unbound slot cannot be randomized until it passes a successful login.
        if (APRunStore.TryLoadForSlot(
            SaveSlotSetting.Value, APRunStore.DirectoryPath, out var savedRun))
        {
            TrinketRewards.LoadReceived(savedRun);
            APClient.LoadUpgradeMode(savedRun);
            APSaveSlot = SaveSlotSetting.Value;
        }

        var harmony = new Harmony("scrapscrap.archipelago");
        harmony.PatchAll();

        // Both MonoBehaviours are registered through the IL2CPP BepInEx plugin.
        AddComponent<APGameThread>();
        AddComponent<APMenu>();

        Log.LogInfo("ScrapScrap Archipelago patches loaded. Press " + MenuKey.Value +
                     " to open the connection menu.");

        _autoConnectPending = AutoConnectSetting.Value;
    }

    private void BindConnectionSettings()
    {
        _connectionConfig = Config;

        ServerSetting = Config.Bind("Archipelago", "Server", "localhost:38281");
        PlayerSetting = Config.Bind("Archipelago", "Slot", "ScrapTest");
        PasswordSetting = Config.Bind("Archipelago", "Password", "");
        GameSetting = Config.Bind("Archipelago", "Game", "SCRAPSCRAP");

        SaveSlotSetting = Config.Bind(
            "Archipelago", "SaveSlot", 0,
            "Native save slot to use for Archipelago. 0 disables randomization.");

        AutoConnectSetting = Config.Bind(
            "Archipelago", "AutoConnect", false,
            "Connect automatically when the game launches.");
    }

    internal static void TryAutoConnect()
    {
        // BepInEx Load can run before SCRAPSCRAP has initialized its slot system.
        if (!_autoConnectPending || !MainMenu.IsShowingMenu || GameSave.IsRestoring)
        {
            return;
        }

        _autoConnectPending = false;

        APClient.BeginConnect(
            ServerSetting.Value, GameSetting.Value, PlayerSetting.Value,
            PasswordSetting.Value, SaveSlotSetting.Value, AutoConnectSetting.Value);
    }

    internal static void SetActiveAPSaveSlot(int saveSlot)
    {
        APSaveSlot = saveSlot;
        ModLog.LogInfo($"Active Archipelago save slot: {saveSlot}");
    }

    // Called only after the connection and native binding have been accepted.
    // Passwords are masked by the menu but BepInEx stores the config in plain text.
    internal static void SaveConnectionSettings(
        string server, string game, string slot, string password,
        int saveSlot, bool autoConnect)
    {
        bool previousSaveSetting = _connectionConfig.SaveOnConfigSet;

        try
        {
            // Commit all entries with a single config file write.
            _connectionConfig.SaveOnConfigSet = false;

            ServerSetting.Value = server;
            GameSetting.Value = game;
            PlayerSetting.Value = slot;
            PasswordSetting.Value = password;
            SaveSlotSetting.Value = saveSlot;
            AutoConnectSetting.Value = autoConnect;

            _connectionConfig.Save();
            ModLog.LogInfo("Archipelago connection settings saved.");
        }
        finally
        {
            _connectionConfig.SaveOnConfigSet = previousSaveSetting;
        }
    }
}
