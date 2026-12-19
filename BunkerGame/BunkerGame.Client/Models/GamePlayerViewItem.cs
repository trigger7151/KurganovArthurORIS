namespace BunkerGame.Client.Models;

public class GamePlayerViewItem
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string StatusBadge { get; set; } = string.Empty;
    public Color StatusBadgeColor { get; set; } = Colors.Gray;
    public Color CardBorderColor { get; set; } = Colors.Gray;
    public double CardOpacity { get; set; } = 1.0;
    public string RevealedTraitsText { get; set; } = string.Empty;
    public bool CanVoteFor { get; set; }
    public string VoteButtonText { get; set; } = "Изгнать";
}
