using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Game.Outcomes;

public class VoteOutcome
{
    public string VoterName { get; set; } = string.Empty;
    public bool VotingCompleted { get; set; }
    public VoteResultPayload? Summary { get; set; }
    public GameOverPayload? GameOver { get; set; }
    public string? SystemMessage { get; set; }
}
