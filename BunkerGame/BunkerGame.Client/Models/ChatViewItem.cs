namespace BunkerGame.Client.Models;

public class ChatViewItem
{
    public string HeaderText { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public Color HeaderColor { get; set; } = Colors.LightGray;
    public Color TextColor { get; set; } = Colors.White;
}
