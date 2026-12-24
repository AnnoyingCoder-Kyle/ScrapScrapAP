namespace ScrapScrapAP.Archipelago;

internal sealed class APRunIdentity
{
  public string Seed { get; }
  public int Team { get; }
  public int PlayerSlot { get; }
  public int SaveSlot { get; }

  public APRunIdentity(
      string seed,
      int team,
      int playerSlot,
      int saveSlot)
  {
    Seed = seed;
    Team = team;
    PlayerSlot = playerSlot;
    SaveSlot = saveSlot;
  }
}