using System.Collections.ObjectModel;
using BunkerGame.Client.Models;
using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol.Payloads;
using Microsoft.Maui.Controls.Shapes;

namespace BunkerGame.Client.Views;

public partial class GameView : ContentView
{
    private readonly List<GamePlayerViewItem> _gamePlayers = [];
    private readonly List<HandCardViewItem> _handItems = [];
    private List<TraitCard> _myHand = [];
    private GameStatePayload? _latestState;
    private string? _myPlayerId;

    public event Action<CardCategory>? CardRevealRequested;
    public event Action<string>? VoteRequested;
    public event Action<string>? ChatSubmitted;
    public event Action? DisconnectRequested;

    public GameView()
    {
        InitializeComponent();
    }

    public void BindChat(ObservableCollection<ChatViewItem> chatMessages)
    {
        GameChatCollectionView.ItemsSource = chatMessages;
    }

    public void SetPrivateHand(List<TraitCard> cards, string? myPlayerId)
    {
        _myPlayerId = myPlayerId;
        _myHand = cards;
        RefreshMyHandUI();
    }

    public void UpdateState(GameStatePayload state, string? myPlayerId)
    {
        _myPlayerId = myPlayerId;
        _latestState = state;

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

        _gamePlayers.Clear();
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

            _gamePlayers.Add(new GamePlayerViewItem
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

        RebuildGamePlayersGrid();
        SyncRevealedFlagsWithMyHand(state);
        RefreshMyHandUI();
    }

    public void UpdateTimerDisplay(int secondsLeft)
    {
        TimeSpan span = TimeSpan.FromSeconds(Math.Max(0, secondsLeft));
        TimerLabel.Text = $"{span.Minutes:D2}:{span.Seconds:D2}";
        TimerBadgeBorder.BackgroundColor = secondsLeft <= 15
            ? Color.FromArgb("#DC2626")
            : Color.FromArgb("#1D4ED8");
    }

    public void ScrollChatToEnd(int count)
    {
        if (count > 0 && IsVisible)
        {
            GameChatCollectionView.ScrollTo(count - 1, position: ScrollToPosition.End, animate: false);
        }
    }

    public async Task AnimatePhaseBannerAsync()
    {
        await PhaseBannerBorder.ScaleToAsync(1.02, 110, Easing.CubicOut);
        await PhaseBannerBorder.ScaleToAsync(1.0, 110, Easing.CubicIn);
    }

    public async Task AnimateVoteResultBannerAsync(string title, string body)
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

    public void Clear()
    {
        _latestState = null;
        _myHand.Clear();
        _gamePlayers.Clear();
        _handItems.Clear();
        GamePlayersGrid.Children.Clear();
        MyHandGrid.Children.Clear();
        EliminationBannerBorder.IsVisible = false;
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

        _handItems.Clear();
        foreach (TraitCard card in _myHand)
        {
            bool canReveal = isMyRevealTurn && !card.IsRevealed;
            _handItems.Add(new HandCardViewItem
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

        RebuildMyHandGrid();
    }

    private void RebuildGamePlayersGrid()
    {
        GamePlayersGrid.Children.Clear();

        for (int i = 0; i < _gamePlayers.Count; i++)
        {
            GamePlayerViewItem item = _gamePlayers[i];
            int row = i / 2;
            int col = i % 2;

            var headerGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 6
            };

            headerGrid.Add(new Label
            {
                Text = item.DisplayName,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F8FAFC"),
                LineBreakMode = LineBreakMode.TailTruncation,
                VerticalTextAlignment = TextAlignment.Center
            }, 0, 0);

            headerGrid.Add(new Border
            {
                BackgroundColor = item.StatusBadgeColor,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 5 },
                Padding = new Thickness(6, 2),
                VerticalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = item.StatusBadge,
                    FontSize = 9,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#0F172A")
                }
            }, 1, 0);

            var contentGrid = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Star),
                    new RowDefinition(GridLength.Auto)
                },
                RowSpacing = 5
            };
            contentGrid.Add(headerGrid, 0, 0);
            contentGrid.Add(new Label
            {
                Text = item.RevealedTraitsText,
                FontSize = 11,
                TextColor = Color.FromArgb("#CBD5E1"),
                LineHeight = 1.2,
                LineBreakMode = LineBreakMode.WordWrap
            }, 0, 1);

            if (item.CanVoteFor)
            {
                var voteButton = new Button
                {
                    Text = item.VoteButtonText,
                    BackgroundColor = Color.FromArgb("#EF4444"),
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 11,
                    CornerRadius = 6,
                    HeightRequest = 28,
                    Padding = new Thickness(6, 0),
                    CommandParameter = item.Id
                };
                voteButton.Clicked += VotePlayerButton_Clicked;
                contentGrid.Add(voteButton, 0, 2);
            }

            var cardBorder = new Border
            {
                BackgroundColor = Color.FromArgb("#0F172A"),
                Stroke = item.CardBorderColor,
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Opacity = item.CardOpacity,
                Padding = 8,
                Content = contentGrid
            };

            GamePlayersGrid.Add(cardBorder, col, row);
        }
    }

    private void RebuildMyHandGrid()
    {
        MyHandGrid.Children.Clear();

        for (int i = 0; i < _handItems.Count; i++)
        {
            HandCardViewItem item = _handItems[i];
            int row = i / 3;
            int col = i % 3;

            var topGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 4
            };
            topGrid.Add(new Label
            {
                Text = item.CategoryTitle,
                FontSize = 9,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#94A3B8")
            }, 0, 0);
            topGrid.Add(new Label
            {
                Text = item.StatusText,
                FontSize = 9,
                FontAttributes = FontAttributes.Bold,
                TextColor = item.StatusColor
            }, 1, 0);

            var stack = new VerticalStackLayout { Spacing = 2 };
            stack.Add(topGrid);
            stack.Add(new Label
            {
                Text = item.Value,
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F8FAFC"),
                LineBreakMode = LineBreakMode.WordWrap
            });

            var cardBorder = new Border
            {
                BackgroundColor = item.CardBackground,
                Stroke = item.CardBorder,
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Padding = new Thickness(7, 5),
                BindingContext = item,
                Content = stack
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += HandCard_Tapped;
            cardBorder.GestureRecognizers.Add(tap);

            MyHandGrid.Add(cardBorder, col, row);
        }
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

        await cardView.RotateYToAsync(90, 140, Easing.CubicIn);
        await cardView.RotateYToAsync(0, 140, Easing.CubicOut);
        CardRevealRequested?.Invoke(item.Category);
    }

    private void VotePlayerButton_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not string targetPlayerId)
        {
            return;
        }

        VoteRequested?.Invoke(targetPlayerId);
    }

    private void SendChatButton_Clicked(object? sender, EventArgs e)
    {
        string text = GameChatEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        GameChatEntry.Text = string.Empty;
        ChatSubmitted?.Invoke(text);
    }

    private void DisconnectButton_Clicked(object? sender, EventArgs e)
    {
        DisconnectRequested?.Invoke();
    }
}
