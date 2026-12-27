namespace ScrapScrapAP.Archipelago;

// The seed, AP team/player and the local native slot jointly identify a binding.
// Server addresses and player aliases can change without changing this identity.
internal sealed class APRunIdentity
{
    public string Seed { get; }
    public int Team { get; }
    public int PlayerSlot { get; }
    public int SaveSlot { get; }

    public APRunIdentity(string seed, int team, int playerSlot, int saveSlot)
    {
        Seed = seed;
        Team = team;
        PlayerSlot = playerSlot;
        SaveSlot = saveSlot;
    }
}
