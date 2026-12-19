namespace BunkerGame.Shared.Models;

public class TraitCard
{
    public CardCategory Category { get; set; }
    public string Value { get; set; } = string.Empty;
    public bool IsRevealed { get; set; }
}
