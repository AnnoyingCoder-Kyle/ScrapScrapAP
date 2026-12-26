using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using BepInEx.Logging;

namespace ScrapScrapAP;

using System.Threading.Tasks;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

using BepInEx.Configuration;
using UnityEngine.InputSystem;
using ScrapScrapAP.UI;

[BepInPlugin("scrapscrap.archipelago", "SCRAPSCRAP Archipelago", "0.0.1")]
public class Plugin : BasePlugin
{
    internal static ManualLogSource ModLog = null!;

    internal static ConfigEntry<string> ServerSetting
    {
        get; private set;
    } = null!;

    internal static ConfigEntry<string> PlayerSetting
    {
        get; private set;
    } = null!;

    internal static ConfigEntry<string> PasswordSetting
    {
        get; private set;
    } = null!;

    private static ConfigFile _connectionConfig = null!;

    internal static ConfigEntry<string> GameSetting
    {
        get; private set;
    } = null!;

    internal static ConfigEntry<int> SaveSlotSetting
    {
        get; private set;
    } = null!;

    internal static ConfigEntry<bool> AutoConnectSetting
    {
        get; private set;
    } = null!;

    internal static int APSaveSlot { get; private set; }

    internal static ConfigEntry<Key> MenuKey
    {
        get;
        private set;
    } = null!;

    private void BindConnectionSettings()
    {
        _connectionConfig = Config;

        ServerSetting = Config.Bind(
            "Archipelago", "Server", "localhost:38281"
        );

        PlayerSetting = Config.Bind(
            "Archipelago", "Slot", "ScrapTest"
        );

        PasswordSetting = Config.Bind(
            "Archipelago", "Password", ""
        );

        GameSetting = Config.Bind(
            "Archipelago", "Game", "SCRAPSCRAP"
        );

        SaveSlotSetting = Config.Bind(
            "Archipelago", "SaveSlot", 0,
            "Save slot to use for Archipelago. 0 disables randomization."
        );

        AutoConnectSetting = Config.Bind(
            "Archipelago", "AutoConnect", false,
            "Connect automatically when the game launches."
        );

        APSaveSlot = SaveSlotSetting.Value;
    }

    internal static void SaveConnectionSettings(
    string server,
    string game,
    string slot,
    string password,
    int saveSlot,
    bool autoConnect)
    {
        bool previousSaveSetting =
            _connectionConfig.SaveOnConfigSet;

        try
        {
            // Avoid writing the file separately for every setting.
            _connectionConfig.SaveOnConfigSet = false;

            ServerSetting.Value = server;
            GameSetting.Value = game;
            PlayerSetting.Value = slot;
            PasswordSetting.Value = password;
            SaveSlotSetting.Value = saveSlot;
            AutoConnectSetting.Value = autoConnect;

            // Write all settings together.
            _connectionConfig.Save();

            ModLog.LogInfo(
                "Archipelago connection settings saved."
            );
        }
        finally
        {
            _connectionConfig.SaveOnConfigSet =
                previousSaveSetting;
        }
    }

    public override void Load()
    {
        ModLog = Log;
        MenuKey = Config.Bind(
    "Interface",
    "MenuKey",
    Key.F8,
    "Key used to open and close the Archipelago menu."
);

        try
        {
            UpgradeCatalog.Load();
            WorldLocationCatalog.Load();
            TrinketCatalog.Load();
        }
        catch (System.Exception ex)
        {
            Log.LogError($"Failed to load upgrade catalogue: {ex}");
            return;
        }

        BindConnectionSettings();

        string runDirectory = System.IO.Path.Combine(
    BepInEx.Paths.ConfigPath,
    "ScrapScrapAP"
);

        if (APRunStore.TryLoadForSlot(
            APSaveSlot,
            runDirectory,
            out var savedRun))
        {
            TrinketRewards.LoadReceived(savedRun);
            APClient.LoadUpgradeMode(savedRun);
        }

        Harmony harmony = new Harmony("scrapscrap.archipelago");
        harmony.PatchAll();
        AddComponent<APGameThread>();
        AddComponent<APMenu>();

        Log.LogInfo("ScrapScrap Archipelago Patches loaded!");

        if (AutoConnectSetting.Value)
        {
            string server = ServerSetting.Value;
            string game = GameSetting.Value;
            string slot = PlayerSetting.Value;
            string password = PasswordSetting.Value;

            APClient.BeginConnect(
                server,
                game,
                slot,
                password,
                APSaveSlot,
                AutoConnectSetting.Value
            );
        }
    }

}
