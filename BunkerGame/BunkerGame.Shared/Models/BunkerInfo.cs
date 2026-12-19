namespace BunkerGame.Shared.Models;

public class BunkerInfo
{
    public string Area { get; set; } = string.Empty;
    public int Capacity { get; set; } = 2;
    public List<string> Features { get; set; } = [];
}
