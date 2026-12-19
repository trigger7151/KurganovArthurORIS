using BunkerGame.Shared.Models;

namespace BunkerGame.Shared.Protocol.Payloads;

public class RevealCardPayload
{
    public CardCategory Category { get; set; }
}
