using BunkerGame.Shared.Models;

namespace BunkerGame.Server.Models;

public class ServerPlayer
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsReady { get; set; }
    public bool IsAlive { get; set; } = true;
    public bool IsConnected { get; set; } = true;
    public bool HasVoted { get; set; }
    public List<TraitCard> Hand { get; set; } = [];

    public PlayerInfo ToPlayerInfo()
    {
        return new PlayerInfo
        {
            Id = Id,
            Name = Name,
            Email = Email,
            IsReady = IsReady,
            IsAlive = IsAlive,
            IsConnected = IsConnected,
            HasVoted = HasVoted,
            RevealedCards = Hand
                .Where(c => c.IsRevealed)
                .Select(c => new TraitCard
                {
                    Category = c.Category,
                    Value = c.Value,
                    IsRevealed = true
                })
                .ToList()
        };
    }
}
