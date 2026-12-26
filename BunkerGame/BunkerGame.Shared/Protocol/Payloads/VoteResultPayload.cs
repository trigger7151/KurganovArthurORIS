namespace BunkerGame.Shared.Protocol.Payloads;

public class VoteResultPayload
{
    public Dictionary<string, int> VotesByPlayerId { get; set; } = new();
    public string? EliminatedPlayerId { get; set; }
    public string? EliminatedPlayerName { get; set; }
    public bool IsTie { get; set; }
    public List<string> TieCandidateIds { get; set; } = [];
    public bool WasRandomTieBreak { get; set; }
}
