using BunkerGame.Shared.Models;

namespace BunkerGame.Shared.Protocol.Payloads;

public class GameStatePayload
{
    public GamePhase Phase { get; set; }
    public int RoundNumber { get; set; }
    public DisasterInfo? Disaster { get; set; }
    public BunkerInfo? Bunker { get; set; }
    public List<PlayerInfo> Players { get; set; } = [];
    public string? CurrentTurnPlayerId { get; set; }
    public int CardsRemainingInTurn { get; set; }
    public int DiscussionSecondsLeft { get; set; }
    public List<string> VoteCandidateIds { get; set; } = [];
    public string StatusText { get; set; } = string.Empty;
}
