using System.Collections.ObjectModel;
using BunkerGame.Client.Models;
using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Client.Views;

public partial class GameOverView : ContentView
{
    public ObservableCollection<FinalPlayerViewItem> Winners { get; } = new();
    public ObservableCollection<FinalPlayerViewItem> Eliminated { get; } = new();

    public event Action? RestartRequested;
    public event Action? DisconnectRequested;

    public GameOverView()
    {
        InitializeComponent();
        WinnersCollectionView.ItemsSource = Winners;
        EliminatedCollectionView.ItemsSource = Eliminated;
    }

    public void ShowResults(GameOverPayload payload, string? myPlayerId)
    {
        GameOverSummaryLabel.Text = payload.Summary;

        Winners.Clear();
        foreach (PlayerInfo winner in payload.Winners)
        {
            Winners.Add(BuildFinalPlayerItem(winner, myPlayerId));
        }

        Eliminated.Clear();
        foreach (PlayerInfo player in payload.Eliminated)
        {
            Eliminated.Add(BuildFinalPlayerItem(player, myPlayerId));
        }
    }

    public async Task AnimateShowAsync()
    {
        RootBorder.Opacity = 0;
        RootBorder.Scale = 0.94;
        await Task.WhenAll(
            RootBorder.FadeToAsync(1, 260, Easing.CubicOut),
            RootBorder.ScaleToAsync(1, 260, Easing.CubicOut));
    }

    public void Clear()
    {
        Winners.Clear();
        Eliminated.Clear();
    }

    private static FinalPlayerViewItem BuildFinalPlayerItem(PlayerInfo player, string? myPlayerId)
    {
        bool isMe = player.Id == myPlayerId;
        string traits = string.Join("\n", player.RevealedCards.Select(c => $"• {CardCategoryNames.GetTitle(c.Category)}: {c.Value}"));
        return new FinalPlayerViewItem
        {
            DisplayName = isMe ? $"{player.Name} (Вы)" : player.Name,
            AllTraitsText = traits
        };
    }

    private void RestartGameButton_Clicked(object? sender, EventArgs e)
    {
        RestartRequested?.Invoke();
    }

    private void DisconnectButton_Clicked(object? sender, EventArgs e)
    {
        DisconnectRequested?.Invoke();
    }
}
