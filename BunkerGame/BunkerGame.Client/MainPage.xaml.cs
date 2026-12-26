using System.Collections.ObjectModel;
using BunkerGame.Client.Models;
using BunkerGame.Client.Services;
using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Client;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();

    private string? _myPlayerId;
    private bool _isReady;
    private bool _viewingGameOver;
    private GamePhase _lastPhase = GamePhase.Lobby;

    public ObservableCollection<ChatViewItem> ChatMessages { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        LobbyView.BindChat(ChatMessages);
        GameView.BindChat(ChatMessages);

        LoginView.ConnectRequested += OnConnectRequested;

        LobbyView.ReadyToggled += OnReadyToggled;
        LobbyView.ChatSubmitted += OnChatSubmitted;
        LobbyView.DisconnectRequested += OnDisconnectRequested;

        GameView.CardRevealRequested += OnCardRevealRequested;
        GameView.VoteRequested += OnVoteRequested;
        GameView.ChatSubmitted += OnChatSubmitted;
        GameView.DisconnectRequested += OnDisconnectRequested;

        GameOverView.RestartRequested += OnRestartRequested;
        GameOverView.DisconnectRequested += OnDisconnectRequested;

        _client.MessageReceived += OnMessageReceived;
        _client.Disconnected += OnDisconnected;
    }

    private async void OnConnectRequested(string name, string host, string portText)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Ошибка", "Введите никнейм.", "ОК");
            return;
        }

        if (!int.TryParse(portText, out int port) || port <= 0 || port > 65535)
        {
            await DisplayAlertAsync("Ошибка", "Введите корректный порт (1–65535).", "ОК");
            return;
        }

        LoginView.SetConnectingState(true);
        try
        {
            await _client.ConnectAsync(host, port, name);
        }
        catch (Exception ex)
        {
            LoginView.SetConnectingState(false);
            await DisplayAlertAsync("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void OnReadyToggled()
    {
        await _client.SendSetReadyAsync(!_isReady);
    }

    private async void OnChatSubmitted(string text)
    {
        await _client.SendChatMessageAsync(text);
    }

    private async void OnCardRevealRequested(CardCategory category)
    {
        await _client.SendRevealCardAsync(category);
    }

    private async void OnVoteRequested(string targetPlayerId)
    {
        await _client.SendCastVoteAsync(targetPlayerId);
    }

    private async void OnRestartRequested()
    {
        _viewingGameOver = false;

        if (_lastPhase == GamePhase.Lobby)
        {
            ShowView(GamePhase.Lobby);
            return;
        }

        await _client.SendRestartGameAsync();
    }

    private void OnDisconnectRequested()
    {
        _client.Disconnect();
        ResetToLogin();
    }

    private void OnMessageReceived(ProtocolMessage message)
    {
        switch (message.Type)
        {
            case MessageType.Welcome:
                HandleWelcome(message);
                break;

            case MessageType.PrivateHand:
                HandlePrivateHand(message);
                break;

            case MessageType.GameState:
                HandleGameState(message);
                break;

            case MessageType.ChatBroadcast:
                HandleChatBroadcast(message);
                break;

            case MessageType.TimerTick:
                HandleTimerTick(message);
                break;

            case MessageType.VoteResult:
                HandleVoteResult(message);
                break;

            case MessageType.GameOver:
                HandleGameOver(message);
                break;

            case MessageType.Error:
                HandleError(message);
                break;
        }
    }

    private void HandleWelcome(ProtocolMessage message)
    {
        WelcomePayload? payload = ProtocolSerializer.DeserializePayload<WelcomePayload>(message);
        if (payload is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _myPlayerId = payload.PlayerId;
            _isReady = false;
            _viewingGameOver = false;
            _lastPhase = GamePhase.Lobby;
            ChatMessages.Clear();
            GameView.Clear();
            LoginView.SetConnectingState(false);
            ShowView(GamePhase.Lobby);
            LobbyView.UpdateReadyButton(false);
        });
    }

    private void HandlePrivateHand(ProtocolMessage message)
    {
        PrivateHandPayload? payload = ProtocolSerializer.DeserializePayload<PrivateHandPayload>(message);
        if (payload is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            GameView.SetPrivateHand(payload.Cards, _myPlayerId);
        });
    }

    private void HandleGameState(ProtocolMessage message)
    {
        GameStatePayload? state = ProtocolSerializer.DeserializePayload<GameStatePayload>(message);
        if (state is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            bool phaseChanged = state.Phase != _lastPhase;
            _lastPhase = state.Phase;

            if (state.Phase == GamePhase.Lobby)
            {
                GameView.Clear();
                _isReady = LobbyView.UpdateState(state, _myPlayerId);
                if (!_viewingGameOver)
                {
                    ShowView(GamePhase.Lobby);
                }
                return;
            }

            if (state.Phase == GamePhase.GameOver)
            {
                _viewingGameOver = true;
                ShowView(GamePhase.GameOver);
                if (phaseChanged)
                {
                    await GameOverView.AnimateShowAsync();
                }
                return;
            }

            _viewingGameOver = false;
            ShowView(state.Phase);
            GameView.UpdateState(state, _myPlayerId);

            if (phaseChanged)
            {
                await GameView.AnimatePhaseBannerAsync();
            }
        });
    }

    private void HandleTimerTick(ProtocolMessage message)
    {
        TimerTickPayload? payload = ProtocolSerializer.DeserializePayload<TimerTickPayload>(message);
        if (payload is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            GameView.UpdateTimerDisplay(payload.SecondsLeft);
        });
    }

    private void HandleVoteResult(ProtocolMessage message)
    {
        VoteResultPayload? summary = ProtocolSerializer.DeserializePayload<VoteResultPayload>(message);
        if (summary is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            string title;
            string body;

            if (summary.IsTie)
            {
                title = "НИЧЬЯ В ГОЛОСОВАНИИ";
                body = "Назначено переголосование между лидерами.";
            }
            else if (summary.WasRandomTieBreak)
            {
                title = "СЛУЧАЙНЫЙ ВЫБОР ПРИ НИЧЬЕЙ";
                body = $"Игрок {summary.EliminatedPlayerName} изгнан из бункера!";
            }
            else
            {
                title = "РЕШЕНИЕ ПРИНЯТО";
                body = $"Игрок {summary.EliminatedPlayerName} изгнан из бункера!";
            }

            await GameView.AnimateVoteResultBannerAsync(title, body);
        });
    }

    private void HandleGameOver(ProtocolMessage message)
    {
        GameOverPayload? payload = ProtocolSerializer.DeserializePayload<GameOverPayload>(message);
        if (payload is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            _viewingGameOver = true;
            GameOverView.ShowResults(payload, _myPlayerId);
            ShowView(GamePhase.GameOver);
            await GameOverView.AnimateShowAsync();
        });
    }

    private void HandleChatBroadcast(ProtocolMessage message)
    {
        ChatBroadcastPayload? payload = ProtocolSerializer.DeserializePayload<ChatBroadcastPayload>(message);
        if (payload is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ChatMessages.Add(new ChatViewItem
            {
                HeaderText = $"[{payload.Timestamp}] {payload.SenderName}",
                Text = payload.Text,
                HeaderColor = payload.IsSystem
                    ? Color.FromArgb("#F59E0B")
                    : Color.FromArgb("#38BDF8"),
                TextColor = payload.IsSystem
                    ? Color.FromArgb("#FDE68A")
                    : Color.FromArgb("#F8FAFC")
            });

            LobbyView.ScrollChatToEnd(ChatMessages.Count);
            GameView.ScrollChatToEnd(ChatMessages.Count);
        });
    }

    private void HandleError(ProtocolMessage message)
    {
        ErrorPayload? payload = ProtocolSerializer.DeserializePayload<ErrorPayload>(message);
        if (payload is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (string.IsNullOrEmpty(_myPlayerId))
            {
                _client.Disconnect();
                LoginView.SetConnectingState(false);
            }

            await DisplayAlertAsync("Сообщение сервера", payload.Message, "ОК");
        });
    }

    private void OnDisconnected(string reason)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            ResetToLogin();
            await DisplayAlertAsync("Отключение", reason, "ОК");
        });
    }

    private void ShowView(GamePhase phase)
    {
        LoginView.IsVisible = false;
        LobbyView.IsVisible = phase == GamePhase.Lobby;
        GameView.IsVisible = phase is GamePhase.Reveal or GamePhase.Discussion or GamePhase.Voting or GamePhase.Revote;
        GameOverView.IsVisible = phase == GamePhase.GameOver;
    }

    private void ResetToLogin()
    {
        _myPlayerId = null;
        _isReady = false;
        _viewingGameOver = false;
        _lastPhase = GamePhase.Lobby;
        ChatMessages.Clear();
        LobbyView.Clear();
        GameView.Clear();
        GameOverView.Clear();
        LoginView.SetConnectingState(false);
        LoginView.IsVisible = true;
        LobbyView.IsVisible = false;
        GameView.IsVisible = false;
        GameOverView.IsVisible = false;
    }
}
