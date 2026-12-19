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
    private GamePhase _lastPhase = GamePhase.Lobby;
    private GameStatePayload? _latestState;
    private List<TraitCard> _myHand = [];

    public ObservableCollection<PlayerViewItem> LobbyPlayers { get; } = new();
    public ObservableCollection<GamePlayerViewItem> GamePlayers { get; } = new();
    public ObservableCollection<HandCardViewItem> MyHandItems { get; } = new();
    public ObservableCollection<ChatViewItem> ChatMessages { get; } = new();
    public ObservableCollection<FinalPlayerViewItem> Winners { get; } = new();
    public ObservableCollection<FinalPlayerViewItem> Eliminated { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        LobbyPlayersCollectionView.ItemsSource = LobbyPlayers;
        LobbyChatCollectionView.ItemsSource = ChatMessages;
        GamePlayersCollectionView.ItemsSource = GamePlayers;
        MyHandCollectionView.ItemsSource = MyHandItems;
        GameChatCollectionView.ItemsSource = ChatMessages;
        WinnersCollectionView.ItemsSource = Winners;
        EliminatedCollectionView.ItemsSource = Eliminated;

        _client.MessageReceived += OnMessageReceived;
        _client.Disconnected += OnDisconnected;
    }

    private async void ConnectButton_Clicked(object? sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? string.Empty;
        string email = EmailEntry.Text?.Trim() ?? string.Empty;
        string host = HostEntry.Text?.Trim() ?? "127.0.0.1";
        string portText = PortEntry.Text?.Trim() ?? "8888";

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Ошибка", "Введите никнейм.", "ОК");
            return;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            await DisplayAlertAsync("Ошибка", "Введите email.", "ОК");
            return;
        }

        if (!int.TryParse(portText, out int port) || port <= 0 || port > 65535)
        {
            await DisplayAlertAsync("Ошибка", "Введите корректный порт (1–65535).", "ОК");
            return;
        }

        SetConnectingState(true);
        try
        {
            await _client.ConnectAsync(host, port, name, email);
        }
        catch (Exception ex)
        {
            SetConnectingState(false);
            await DisplayAlertAsync("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void ReadyButton_Clicked(object? sender, EventArgs e)
    {
        await _client.SendSetReadyAsync(!_isReady);
    }

    private async void SendLobbyChatButton_Clicked(object? sender, EventArgs e)
    {
        await SendChatFromEntryAsync(LobbyChatEntry);
    }

    private async void SendGameChatButton_Clicked(object? sender, EventArgs e)
    {
        await SendChatFromEntryAsync(GameChatEntry);
    }

    private async Task SendChatFromEntryAsync(Entry entry)
    {
        string text = entry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        entry.Text = string.Empty;
        await _client.SendChatMessageAsync(text);
    }

    private async void HandCard_Tapped(object? sender, TappedEventArgs e)
    {
        if (sender is not VisualElement cardView || cardView.BindingContext is not HandCardViewItem item)
        {
            return;
        }

        if (!item.CanReveal)
        {
            return;
        }

        await AnimateCardFlipAsync(cardView);
        await _client.SendRevealCardAsync(item.Category);
    }

    private async void VotePlayerButton_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not string targetPlayerId)
        {
            return;
        }

        await _client.SendCastVoteAsync(targetPlayerId);
    }

    private async void RestartGameButton_Clicked(object? sender, EventArgs e)
    {
        await _client.SendRestartGameAsync();
    }

    private void DisconnectButton_Clicked(object? sender, EventArgs e)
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
            _lastPhase = GamePhase.Lobby;
            _myHand.Clear();
            ChatMessages.Clear();
            SetConnectingState(false);
            ShowPanel(GamePhase.Lobby);
            UpdateReadyButton();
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
            _myHand = payload.Cards;
            RefreshMyHandUI();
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
            _latestState = state;

            if (state.Phase == GamePhase.Lobby)
            {
                _myHand.Clear();
                ShowPanel(GamePhase.Lobby);
                UpdateLobbyUI(state);
                return;
            }

            if (state.Phase == GamePhase.GameOver)
            {
                ShowPanel(GamePhase.GameOver);
                if (phaseChanged)
                {
                    await AnimateGameOverAsync();
                }
                return;
            }

            ShowPanel(state.Phase);
            UpdateGameUI(state);
            SyncRevealedFlagsWithMyHand(state);
            RefreshMyHandUI();

            if (phaseChanged)
            {
                await AnimatePhaseBannerAsync();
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
            UpdateTimerDisplay(payload.SecondsLeft);
        });
    }

    private void HandleVoteResult(ProtocolMessage message)
    {
        VoteSummary? summary = ProtocolSerializer.DeserializePayload<VoteSummary>(message);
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

            await AnimateVoteResultBannerAsync(title, body);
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
            GameOverSummaryLabel.Text = payload.Summary;

            Winners.Clear();
            foreach (PlayerInfo winner in payload.Winners)
            {
                Winners.Add(BuildFinalPlayerItem(winner));
            }

            Eliminated.Clear();
            foreach (PlayerInfo player in payload.Eliminated)
            {
                Eliminated.Add(BuildFinalPlayerItem(player));
            }

            ShowPanel(GamePhase.GameOver);
            await AnimateGameOverAsync();
        });
    }

    private void HandleChatBroadcast(ProtocolMessage message)
    {
        ChatMessageDto? dto = ProtocolSerializer.DeserializePayload<ChatMessageDto>(message);
        if (dto is null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ChatMessages.Add(new ChatViewItem
            {
                HeaderText = $"[{dto.Timestamp}] {dto.SenderName}",
                Text = dto.Text,
                HeaderColor = dto.IsSystem
                    ? Color.FromArgb("#F59E0B")
                    : Color.FromArgb("#38BDF8"),
                TextColor = dto.IsSystem
                    ? Color.FromArgb("#FDE68A")
                    : Color.FromArgb("#F8FAFC")
            });

            if (ChatMessages.Count > 0)
            {
                int lastIndex = ChatMessages.Count - 1;
                if (LobbyPanel.IsVisible)
                {
                    LobbyChatCollectionView.ScrollTo(lastIndex, position: ScrollToPosition.End, animate: false);
                }
                if (GamePanel.IsVisible)
                {
                    GameChatCollectionView.ScrollTo(lastIndex, position: ScrollToPosition.End, animate: false);
                }
            }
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
                SetConnectingState(false);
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

    private void UpdateLobbyUI(GameStatePayload state)
    {
        LobbyStatusLabel.Text = state.StatusText;
        LobbyPlayers.Clear();

        foreach (PlayerInfo player in state.Players)
        {
            bool isMe = player.Id == _myPlayerId;
            if (isMe)
            {
                _isReady = player.IsReady;
            }

            LobbyPlayers.Add(new PlayerViewItem
            {
                Id = player.Id,
                DisplayName = isMe ? $"{player.Name} (Вы)" : player.Name,
                Email = player.Email,
                StatusText = player.IsReady ? "Готов" : "Не готов",
                StatusBadgeColor = player.IsReady
                    ? Color.FromArgb("#10B981")
                    : Color.FromArgb("#64748B"),
                CardBorderColor = isMe
                    ? Color.FromArgb("#F59E0B")
                    : Color.FromArgb("#334155")
            });
        }

        UpdateReadyButton();
    }

    private void UpdateGameUI(GameStatePayload state)
    {
        RoundBadgeLabel.Text = $"РАУНД {state.RoundNumber}";
        GameStatusLabel.Text = state.StatusText;

        TimerBadgeBorder.IsVisible = state.Phase == GamePhase.Discussion;
        if (state.Phase == GamePhase.Discussion)
        {
            UpdateTimerDisplay(state.DiscussionSecondsLeft);
        }

        if (state.Disaster is not null)
        {
            DisasterTitleLabel.Text = state.Disaster.Title;
            DisasterDurationLabel.Text = $"({state.Disaster.StayDuration})";
            DisasterDescriptionLabel.Text = state.Disaster.Description;
        }

        if (state.Bunker is not null)
        {
            BunkerMetaLabel.Text = $"{state.Bunker.Area} • Мест: {state.Bunker.Capacity}";
            BunkerFeaturesLabel.Text = string.Join(" • ", state.Bunker.Features);
        }

        PlayerInfo? me = state.Players.FirstOrDefault(p => p.Id == _myPlayerId);
        bool iCanVote = (state.Phase == GamePhase.Voting || state.Phase == GamePhase.Revote)
            && me is not null
            && me.IsAlive
            && !me.HasVoted;

        GamePlayers.Clear();
        foreach (PlayerInfo player in state.Players)
        {
            bool isMe = player.Id == _myPlayerId;
            bool isCurrentTurn = state.Phase == GamePhase.Reveal && state.CurrentTurnPlayerId == player.Id;
            bool isCandidate = state.VoteCandidateIds.Contains(player.Id);

            string badge;
            Color badgeColor;
            Color borderColor;

            if (!player.IsAlive)
            {
                badge = "Изгнан";
                badgeColor = Color.FromArgb("#EF4444");
                borderColor = Color.FromArgb("#7F1D1D");
            }
            else if (isCurrentTurn)
            {
                badge = "Ходит";
                badgeColor = Color.FromArgb("#F59E0B");
                borderColor = Color.FromArgb("#F59E0B");
            }
            else if ((state.Phase == GamePhase.Voting || state.Phase == GamePhase.Revote) && player.HasVoted)
            {
                badge = "Проголосовал";
                badgeColor = Color.FromArgb("#38BDF8");
                borderColor = Color.FromArgb("#334155");
            }
            else
            {
                badge = "В игре";
                badgeColor = Color.FromArgb("#10B981");
                borderColor = isMe ? Color.FromArgb("#38BDF8") : Color.FromArgb("#334155");
            }

            string traitsText = player.RevealedCards.Count == 0
                ? "Пока нет открытых карт"
                : string.Join("\n", player.RevealedCards.Select(c => $"• {CardCategoryNames.GetTitle(c.Category)}: {c.Value}"));

            GamePlayers.Add(new GamePlayerViewItem
            {
                Id = player.Id,
                DisplayName = isMe ? $"{player.Name} (Вы)" : player.Name,
                StatusBadge = badge,
                StatusBadgeColor = badgeColor,
                CardBorderColor = borderColor,
                CardOpacity = player.IsAlive ? 1.0 : 0.55,
                RevealedTraitsText = traitsText,
                CanVoteFor = iCanVote && !isMe && player.IsAlive && isCandidate,
                VoteButtonText = state.Phase == GamePhase.Revote ? "Изгнать (переголосование)" : "Изгнать"
            });
        }
    }

    private void SyncRevealedFlagsWithMyHand(GameStatePayload state)
    {
        PlayerInfo? me = state.Players.FirstOrDefault(p => p.Id == _myPlayerId);
        if (me is null)
        {
            return;
        }

        HashSet<CardCategory> revealedSet = me.RevealedCards
            .Select(c => c.Category)
            .ToHashSet();

        foreach (TraitCard card in _myHand)
        {
            if (revealedSet.Contains(card.Category))
            {
                card.IsRevealed = true;
            }
        }
    }

    private void RefreshMyHandUI()
    {
        bool isMyRevealTurn = _latestState is not null
            && _latestState.Phase == GamePhase.Reveal
            && _latestState.CurrentTurnPlayerId == _myPlayerId;

        HandHintLabel.Text = isMyRevealTurn
            ? $"Ваш ход! Нажмите на закрытую карту (осталось: {_latestState!.CardsRemainingInTurn})"
            : "Закрытые карты видны только вам";
        HandHintLabel.TextColor = isMyRevealTurn
            ? Color.FromArgb("#F59E0B")
            : Color.FromArgb("#94A3B8");

        MyHandItems.Clear();
        foreach (TraitCard card in _myHand)
        {
            bool canReveal = isMyRevealTurn && !card.IsRevealed;
            MyHandItems.Add(new HandCardViewItem
            {
                Category = card.Category,
                CategoryTitle = CardCategoryNames.GetTitle(card.Category),
                Value = card.Value,
                IsRevealed = card.IsRevealed,
                CanReveal = canReveal,
                StatusText = card.IsRevealed ? "Открыта" : (canReveal ? "Открыть" : "Скрыта"),
                CardBackground = card.IsRevealed
                    ? Color.FromArgb("#064E3B")
                    : Color.FromArgb("#0F172A"),
                CardBorder = canReveal
                    ? Color.FromArgb("#F59E0B")
                    : (card.IsRevealed ? Color.FromArgb("#10B981") : Color.FromArgb("#334155")),
                StatusColor = card.IsRevealed
                    ? Color.FromArgb("#34D399")
                    : (canReveal ? Color.FromArgb("#FBBF24") : Color.FromArgb("#64748B"))
            });
        }
    }

    private void UpdateTimerDisplay(int secondsLeft)
    {
        TimeSpan span = TimeSpan.FromSeconds(Math.Max(0, secondsLeft));
        TimerLabel.Text = $"{span.Minutes:D2}:{span.Seconds:D2}";
        TimerBadgeBorder.BackgroundColor = secondsLeft <= 15
            ? Color.FromArgb("#DC2626")
            : Color.FromArgb("#1D4ED8");
    }

    private FinalPlayerViewItem BuildFinalPlayerItem(PlayerInfo player)
    {
        bool isMe = player.Id == _myPlayerId;
        string traits = string.Join("\n", player.RevealedCards.Select(c => $"• {CardCategoryNames.GetTitle(c.Category)}: {c.Value}"));
        return new FinalPlayerViewItem
        {
            DisplayName = isMe ? $"{player.Name} (Вы)" : player.Name,
            Email = player.Email,
            AllTraitsText = traits
        };
    }

    private async Task AnimateCardFlipAsync(VisualElement cardView)
    {
        await cardView.RotateYToAsync(90, 140, Easing.CubicIn);
        await cardView.RotateYToAsync(0, 140, Easing.CubicOut);
    }

    private async Task AnimatePhaseBannerAsync()
    {
        await PhaseBannerBorder.ScaleToAsync(1.02, 110, Easing.CubicOut);
        await PhaseBannerBorder.ScaleToAsync(1.0, 110, Easing.CubicIn);
    }

    private async Task AnimateVoteResultBannerAsync(string title, string body)
    {
        EliminationBannerTitle.Text = title;
        EliminationBannerText.Text = body;
        EliminationBannerBorder.Opacity = 0;
        EliminationBannerBorder.TranslationX = 0;
        EliminationBannerBorder.IsVisible = true;

        await EliminationBannerBorder.FadeToAsync(1, 180);
        await EliminationBannerBorder.TranslateToAsync(-10, 0, 60);
        await EliminationBannerBorder.TranslateToAsync(10, 0, 60);
        await EliminationBannerBorder.TranslateToAsync(-6, 0, 60);
        await EliminationBannerBorder.TranslateToAsync(6, 0, 60);
        await EliminationBannerBorder.TranslateToAsync(0, 0, 60);

        await Task.Delay(2600);
        await EliminationBannerBorder.FadeToAsync(0, 260);
        EliminationBannerBorder.IsVisible = false;
    }

    private async Task AnimateGameOverAsync()
    {
        GameOverPanel.Opacity = 0;
        GameOverPanel.Scale = 0.94;
        await Task.WhenAll(
            GameOverPanel.FadeToAsync(1, 260, Easing.CubicOut),
            GameOverPanel.ScaleToAsync(1, 260, Easing.CubicOut));
    }

    private void ShowPanel(GamePhase phase)
    {
        LoginPanel.IsVisible = false;
        LobbyPanel.IsVisible = phase == GamePhase.Lobby;
        GamePanel.IsVisible = phase is GamePhase.Reveal or GamePhase.Discussion or GamePhase.Voting or GamePhase.Revote;
        GameOverPanel.IsVisible = phase == GamePhase.GameOver;
    }

    private void SetConnectingState(bool isConnecting)
    {
        ConnectButton.IsEnabled = !isConnecting;
        ConnectIndicator.IsVisible = isConnecting;
        ConnectIndicator.IsRunning = isConnecting;
    }

    private void UpdateReadyButton()
    {
        if (_isReady)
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

    private void ResetToLogin()
    {
        _myPlayerId = null;
        _isReady = false;
        _lastPhase = GamePhase.Lobby;
        _latestState = null;
        _myHand.Clear();
        LobbyPlayers.Clear();
        GamePlayers.Clear();
        MyHandItems.Clear();
        ChatMessages.Clear();
        Winners.Clear();
        Eliminated.Clear();
        SetConnectingState(false);
        LoginPanel.IsVisible = true;
        LobbyPanel.IsVisible = false;
        GamePanel.IsVisible = false;
        GameOverPanel.IsVisible = false;
        EliminationBannerBorder.IsVisible = false;
    }
}
