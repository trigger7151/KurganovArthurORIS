using BunkerGame.Shared.Models;

namespace BunkerGame.Shared.Protocol.Payloads;

public class GameOverPayload
{
    public List<PlayerInfo> Winners { get; set; } = [];
    public List<PlayerInfo> Eliminated { get; set; } = [];
    public string Summary { get; set; } = string.Empty;
}
