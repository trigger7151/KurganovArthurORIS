namespace BunkerGame.Client.Models;

public class PlayerViewItem
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public Color StatusBadgeColor { get; set; } = Colors.Gray;
    public Color CardBorderColor { get; set; } = Colors.Transparent;
}
