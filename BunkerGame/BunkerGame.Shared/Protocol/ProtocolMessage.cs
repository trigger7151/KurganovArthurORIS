namespace BunkerGame.Shared.Protocol;

public class ProtocolMessage
{
    public string Type { get; set; } = string.Empty;
    public string? Payload { get; set; }
}
