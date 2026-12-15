using DotAndGame.Shared.Models;
using DotAndGame.Services;
using System.Collections.ObjectModel;
using DotAndGame.Graphics;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();
    public ObservableCollection<Player> Players { get; }
    = new();
    private readonly GameFieldDrawable _gameField = new();


    public MainPage()
    {
        InitializeComponent();
        PlayersCollectionView.ItemsSource = Players;
        _client.MessageReceived += OnMessageReceived;
        GameGraphicsView.Drawable = _gameField;
    }
    private async void ConnectButton_Clicked(
    object sender,
    EventArgs e)
    {
        string userName = UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync(
                "Ошибка",
                "Введите имя пользователя",
                "ОК");

            return;
        }

        try
        {
            await _client.ConnectAsync(
                "127.0.0.1",
                8888,
                userName);

            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка подключения",
                ex.Message,
                "ОК");
        }
    }

    private async void GameGraphicsView_StartInteraction(
        object sender,
        TouchEventArgs e)
    {
        if (e.Touches.Length == 0)
        {
            return;
        }

        PointF touch = e.Touches[0];

        if (GameGraphicsView.Width <= 0 ||
            GameGraphicsView.Height <= 0)
        {
            return;
        }

        float x = (float)(
            touch.X / GameGraphicsView.Width);

        float y = (float)(
            touch.Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1)
        {
            return;
        }

        await _client.SendPointAsync(x, y);
    }


    private void OnMessageReceived(GameMessage message)
    {
        switch (message.Type)
        {
            case "Players":
                HandlePlayersMessage(message);
                break;
            case "PointAdded":
                HandlePointMessage(message);
                break;
            case "GameState":
                HandleGameStateMessage(message);
                break;
        }
    }

    private void HandlePlayersMessage(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Players.Clear();

            foreach (Player player in message.Players ?? [])
            {
                Players.Add(player);
            }
        });

    }

    private void HandlePointMessage(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _gameField.Points.Add(new GamePoint
            {
                X = message.X,
                Y = message.Y,
                PlayerId = message.PlayerId!
            });

            GameGraphicsView.Invalidate();
        });

    }

    private void HandleGameStateMessage(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Players.Clear();
            foreach (Player player in message.Players ?? [])
            {
                Players.Add(player);
            }

            _gameField.Points.Clear();
            foreach (GamePoint point in message.Points ?? [])
            {
                _gameField.Points.Add(point);
            }

            GameGraphicsView.Invalidate();
        });
    }
}
