using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Game.Outcomes;

public class DisconnectOutcome
{
    public bool Found { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public bool CancelDiscussionTimer { get; set; }
    public bool StartDiscussionTimer { get; set; }
    public VoteResultPayload? VoteResult { get; set; }
    public GameOverPayload? GameOver { get; set; }
    public string? SystemMessage { get; set; }
}
