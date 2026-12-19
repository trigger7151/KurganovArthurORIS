namespace BunkerGame.Shared.Models;

public class ChatMessageDto
{
    public string SenderName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
}
