using BunkerGame.Shared.Models;

namespace BunkerGame.Server.Game.Outcomes;

public class RevealOutcome
{
    public string PlayerName { get; set; } = string.Empty;
    public TraitCard RevealedCard { get; set; } = new();
    public bool StartDiscussionTimer { get; set; }
}
