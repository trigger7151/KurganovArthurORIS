using BunkerGame.Shared.Models;

namespace BunkerGame.Shared.Protocol.Payloads;

public class PrivateHandPayload
{
    public List<TraitCard> Cards { get; set; } = [];
}
