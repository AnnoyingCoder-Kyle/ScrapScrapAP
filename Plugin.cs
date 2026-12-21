using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using BepInEx.Logging;

namespace ScrapScrapAP;

using System.Threading.Tasks;
using ScrapScrapAP.Archipelago;
using ScrapScrapAP.Data;

[BepInPlugin("scrapscrap.archipelago", "SCRAPSCRAP Archipelago", "0.0.1")]
public class Plugin : BasePlugin
{
    internal static ManualLogSource ModLog = null!;

    internal static int APSaveSlot { get; private set; }

  public override void Load()
  {
    ModLog = Log;

    try
{
    UpgradeCatalog.Load();
    WorldLocationCatalog.Load();
}
catch (System.Exception ex)
{
    Log.LogError($"Failed to load upgrade catalogue: {ex}");
    return;
}

    APSaveSlot = Config.Bind(
        "Archipelago", "SaveSlot", 0,
        "Save slot to use for Archipelago. 0 disables randomization."
    ).Value;

    Harmony harmony = new Harmony("scrapscrap.archipelago");
    harmony.PatchAll();

    Log.LogInfo("ScrapScrap Archipelago Patches loaded!");

    bool connect = Config.Bind(
    "Archipelago", "AutoConnect", false,
    "Connect automatically when the game launches."
).Value;

string server = Config.Bind(
    "Archipelago", "Server", "localhost:38281"
).Value;

string game = Config.Bind(
    "Archipelago", "Game", "SCRAPSCRAP"
).Value;

string slot = Config.Bind(
    "Archipelago", "Slot", "ScrapTest"
).Value;

string password = Config.Bind(
    "Archipelago", "Password", ""
).Value;

if (connect)
{
    _ = Task.Run(() =>
        APClient.Connect(server, game, slot, password));
}
  }

}
