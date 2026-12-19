namespace BunkerGame.Shared.Models;

public class PlayerInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsReady { get; set; }
    public bool IsAlive { get; set; } = true;
    public bool IsConnected { get; set; } = true;
    public bool HasVoted { get; set; }
    public List<TraitCard> RevealedCards { get; set; } = [];
}
