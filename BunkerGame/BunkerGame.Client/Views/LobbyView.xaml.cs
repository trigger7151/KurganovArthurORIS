using System.Collections.ObjectModel;
using BunkerGame.Client.Models;
using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Client.Views;

public partial class LobbyView : ContentView
{
    public ObservableCollection<PlayerViewItem> Players { get; } = new();

    public event Action? ReadyToggled;
    public event Action<string>? ChatSubmitted;
    public event Action? DisconnectRequested;

    public LobbyView()
    {
        InitializeComponent();
        LobbyPlayersCollectionView.ItemsSource = Players;
    }

    public void BindChat(ObservableCollection<ChatViewItem> chatMessages)
    {
        LobbyChatCollectionView.ItemsSource = chatMessages;
    }

    public bool UpdateState(GameStatePayload state, string? myPlayerId)
    {
        LobbyStatusLabel.Text = state.StatusText;
        Players.Clear();

        bool isReady = false;
        foreach (PlayerInfo player in state.Players)
        {
            bool isMe = player.Id == myPlayerId;
            if (isMe)
            {
                isReady = player.IsReady;
            }

            Players.Add(new PlayerViewItem
            {
                Id = player.Id,
                DisplayName = isMe ? $"{player.Name} (Вы)" : player.Name,
                StatusText = player.IsReady ? "Готов" : "Не готов",
                StatusBadgeColor = player.IsReady
                    ? Color.FromArgb("#10B981")
                    : Color.FromArgb("#64748B"),
                CardBorderColor = isMe
                    ? Color.FromArgb("#F59E0B")
                    : Color.FromArgb("#334155")
            });
        }

        UpdateReadyButton(isReady);
        return isReady;
    }

    public void UpdateReadyButton(bool isReady)
    {
        if (isReady)
        {
            ReadyButton.Text = "Отменить готовность";
            ReadyButton.BackgroundColor = Color.FromArgb("#EF4444");
            ReadyButton.TextColor = Colors.White;
        }
        else
        {
            ReadyButton.Text = "Я готов";
            ReadyButton.BackgroundColor = Color.FromArgb("#10B981");
            ReadyButton.TextColor = Color.FromArgb("#0F172A");
        }
    }

    public void ScrollChatToEnd(int count)
    {
        if (count > 0 && IsVisible)
        {
            LobbyChatCollectionView.ScrollTo(count - 1, position: ScrollToPosition.End, animate: false);
        }
    }

    public void Clear()
    {
        Players.Clear();
        UpdateReadyButton(false);
    }

    private void ReadyButton_Clicked(object? sender, EventArgs e)
    {
        ReadyToggled?.Invoke();
    }

    private void SendChatButton_Clicked(object? sender, EventArgs e)
    {
        string text = LobbyChatEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        LobbyChatEntry.Text = string.Empty;
        ChatSubmitted?.Invoke(text);
    }

    private void DisconnectButton_Clicked(object? sender, EventArgs e)
    {
        DisconnectRequested?.Invoke();
    }
}
