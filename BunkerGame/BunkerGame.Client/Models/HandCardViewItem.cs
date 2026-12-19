using BunkerGame.Shared.Models;

namespace BunkerGame.Client.Models;

public class HandCardViewItem
{
    public CardCategory Category { get; set; }
    public string CategoryTitle { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public bool IsRevealed { get; set; }
    public bool CanReveal { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public Color CardBackground { get; set; } = Colors.Transparent;
    public Color CardBorder { get; set; } = Colors.Gray;
    public Color StatusColor { get; set; } = Colors.LightGray;
}
