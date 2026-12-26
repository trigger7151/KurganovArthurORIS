using BunkerGame.Server.Game.Outcomes;
using BunkerGame.Server.Models;
using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Game;

/// <summary>
/// Хранит потокобезопасное состояние игровой комнаты и реализует конечный автомат партии «Бункер».
/// </summary>
public class GameSession
{
    /// <summary>
    /// Максимальное количество игроков в комнате.
    /// </summary>
    public const int MaxPlayers = 4;

    /// <summary>
    /// Количество мест в бункере (количество победителей).
    /// </summary>
    public const int BunkerCapacity = 2;

    /// <summary>
    /// Количество характеристик, которое игрок открывает за один ход.
    /// </summary>
    public const int CardsPerTurn = 2;

    /// <summary>
    /// Длительность фазы обсуждения в секундах.
    /// </summary>
    public const int DiscussionDurationSeconds = 120;

    private readonly object _syncLock = new();
    private readonly GameContentGenerator _generator = new();
    private readonly TurnManager _turns = new();
    private readonly VotingManager _voting = new();
    private readonly List<ServerPlayer> _players = [];

    private GamePhase _phase = GamePhase.Lobby;
    private int _roundNumber;
    private DisasterInfo? _disaster;
    private BunkerInfo? _bunker;
    private int _discussionSecondsLeft;
    private string _statusText = "Ожидание игроков в лобби (0/4)";

    #region Player commands

    /// <summary>
    /// Проверяет данные и добавляет нового игрока в лобби.
    /// </summary>
    /// <param name="rawName">Имя игрока.</param>
    /// <param name="player">Созданный объект игрока при успешном входе.</param>
    /// <param name="error">Текст ошибки валидации при отказе.</param>
    /// <returns><c>true</c>, если игрок успешно добавлен в комнату.</returns>
    public bool TryJoin(string rawName, out ServerPlayer? player, out string? error)
    {
        lock (_syncLock)
        {
            player = null;

            string name = rawName.Trim();

            if (name.Length < 2 || name.Length > 24)
            {
                error = "Имя должно содержать от 2 до 24 символов.";
                return false;
            }

            if (_phase != GamePhase.Lobby)
            {
                error = "Игра уже началась. Подключение невозможно.";
                return false;
            }

            if (_players.Count >= MaxPlayers)
            {
                error = "Комната заполнена (максимум 4 игрока).";
                return false;
            }

            if (_players.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Игрок с таким именем уже находится в комнате.";
                return false;
            }

            player = new ServerPlayer
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                IsReady = false,
                IsAlive = true,
                IsConnected = true
            };

            _players.Add(player);
            UpdateLobbyStatusText();
            error = null;
            return true;
        }
    }

    /// <summary>
    /// Обновляет статус готовности игрока в лобби и проверяет, готовы ли все 4 участника.
    /// </summary>
    /// <param name="playerId">Идентификатор игрока.</param>
    /// <param name="isReady">Новый флаг готовности.</param>
    /// <param name="allReady"><c>true</c>, если в комнате 4 игрока и все подтвердили готовность.</param>
    /// <param name="error">Текст ошибки при отказе.</param>
    /// <returns><c>true</c>, если готовность успешно обновлена.</returns>
    public bool TrySetReady(string playerId, bool isReady, out bool allReady, out string? error)
    {
        lock (_syncLock)
        {
            allReady = false;

            if (_phase != GamePhase.Lobby)
            {
                error = "Изменять готовность можно только в лобби.";
                return false;
            }

            ServerPlayer? player = _players.FirstOrDefault(p => p.Id == playerId);
            if (player is null)
            {
                error = "Игрок не найден.";
                return false;
            }

            player.IsReady = isReady;
            allReady = _players.Count == MaxPlayers && _players.All(p => p.IsReady);
            UpdateLobbyStatusText();
            error = null;
            return true;
        }
    }

    /// <summary>
    /// Раскрывает выбранную характеристику текущего игрока и при завершении хода передаёт очередь дальше.
    /// </summary>
    /// <param name="playerId">Идентификатор игрока, совершающего ход.</param>
    /// <param name="category">Категория открываемой характеристики.</param>
    /// <param name="outcome">Данные об открытой карте и необходимости запустить таймер обсуждения.</param>
    /// <param name="error">Текст ошибки при нарушении правил.</param>
    /// <returns><c>true</c>, если карта успешно раскрыта.</returns>
    public bool TryRevealCard(string playerId, CardCategory category, out RevealOutcome? outcome, out string? error)
    {
        lock (_syncLock)
        {
            outcome = null;

            if (_phase != GamePhase.Reveal)
            {
                error = "Раскрывать карты можно только в фазе раскрытия.";
                return false;
            }

            ServerPlayer? player = _players.FirstOrDefault(p => p.Id == playerId);
            if (player is null || !player.IsAlive)
            {
                error = "Вы не можете раскрывать карты.";
                return false;
            }

            if (_turns.CurrentPlayerId != playerId)
            {
                error = "Сейчас ход другого игрока.";
                return false;
            }

            TraitCard? card = player.Hand.FirstOrDefault(c => c.Category == category);
            if (card is null)
            {
                error = "Карта этой категории не найдена.";
                return false;
            }

            if (card.IsRevealed)
            {
                error = "Эта характеристика уже открыта.";
                return false;
            }

            card.IsRevealed = true;
            _turns.ConsumeCard();

            bool hasMoreHidden = player.Hand.Any(c => !c.IsRevealed);
            bool startDiscussion = false;

            if (_turns.CardsRemaining <= 0 || !hasMoreHidden)
            {
                startDiscussion = AdvanceTurnOrStartDiscussionLocked();
            }
            else
            {
                UpdateRevealStatusTextLocked();
            }

            outcome = new RevealOutcome
            {
                PlayerName = player.Name,
                RevealedCard = new TraitCard
                {
                    Category = card.Category,
                    Value = card.Value,
                    IsRevealed = true
                },
                StartDiscussionTimer = startDiscussion
            };

            error = null;
            return true;
        }
    }

    /// <summary>
    /// Регистрирует голос живого игрока на изгнание и при сборе всех голосов подводит итоги раунда.
    /// </summary>
    /// <param name="playerId">Идентификатор голосующего игрока.</param>
    /// <param name="targetPlayerId">Идентификатор игрока-кандидата на изгнание.</param>
    /// <param name="outcome">Итог обработки голоса (включая возможные результаты голосования или финал игры).</param>
    /// <param name="error">Текст ошибки при недопустимом голосе.</param>
    /// <returns><c>true</c>, если голос успешно принят.</returns>
    public bool TryCastVote(string playerId, string targetPlayerId, out VoteOutcome? outcome, out string? error)
    {
        lock (_syncLock)
        {
            outcome = null;

            if (_phase != GamePhase.Voting && _phase != GamePhase.Revote)
            {
                error = "Сейчас не идёт голосование.";
                return false;
            }

            ServerPlayer? voter = _players.FirstOrDefault(p => p.Id == playerId);
            if (voter is null || !voter.IsAlive || !voter.IsConnected)
            {
                error = "Голосовать могут только живые игроки.";
                return false;
            }

            if (!_voting.TryRecordVote(voter, targetPlayerId, out error))
            {
                return false;
            }

            outcome = new VoteOutcome
            {
                VoterName = voter.Name
            };

            if (_voting.VotingComplete(GetAliveConnectedPlayersLocked()))
            {
                ResolveVotingLocked(outcome);
            }
            else
            {
                UpdateVotingStatusTextLocked();
            }

            return true;
        }
    }

    /// <summary>
    /// Сбрасывает завершённую партию, удаляет отключившихся игроков и возвращает комнату в лобби.
    /// </summary>
    /// <param name="playerId">Идентификатор игрока, запросившего перезапуск.</param>
    /// <param name="error">Текст ошибки при отказе.</param>
    /// <returns><c>true</c>, если комната успешно возвращена в лобби.</returns>
    public bool TryRestartGame(string playerId, out string? error)
    {
        lock (_syncLock)
        {
            if (_phase != GamePhase.GameOver)
            {
                error = "Начать новую игру можно только после завершения текущей.";
                return false;
            }

            if (_players.All(p => p.Id != playerId))
            {
                error = "Игрок не найден.";
                return false;
            }

            _players.RemoveAll(p => !p.IsConnected);
            foreach (ServerPlayer player in _players)
            {
                player.IsReady = false;
                player.IsAlive = true;
                player.HasVoted = false;
                player.Hand.Clear();
            }

            _phase = GamePhase.Lobby;
            _roundNumber = 0;
            _disaster = null;
            _bunker = null;
            _discussionSecondsLeft = 0;
            _turns.Reset();
            _voting.Reset();
            UpdateLobbyStatusText();

            error = null;
            return true;
        }
    }

    /// <summary>
    /// Проверяет и формирует сообщение чата от имени указанного игрока.
    /// </summary>
    /// <param name="playerId">Идентификатор отправителя.</param>
    /// <param name="rawText">Исходный текст сообщения.</param>
    /// <param name="chatMessage">Готовый объект сообщения для рассылки.</param>
    /// <param name="error">Текст ошибки при пустом сообщении или неизвестном игроке.</param>
    /// <returns><c>true</c>, если сообщение прошло валидацию.</returns>
    public bool TryCreateChatMessage(string playerId, string rawText, out ChatBroadcastPayload? chatMessage, out string? error)
    {
        lock (_syncLock)
        {
            chatMessage = null;

            ServerPlayer? player = _players.FirstOrDefault(p => p.Id == playerId);
            if (player is null)
            {
                error = "Игрок не найден.";
                return false;
            }

            string text = rawText.Trim();
            if (string.IsNullOrEmpty(text))
            {
                error = "Сообщение не может быть пустым.";
                return false;
            }

            if (text.Length > 300)
            {
                text = text[..300];
            }

            chatMessage = new ChatBroadcastPayload
            {
                SenderName = player.Name,
                Text = text,
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                IsSystem = false
            };

            error = null;
            return true;
        }
    }

    #endregion

    #region Server system calls

    /// <summary>
    /// Выполняет один секундный шаг таймера обсуждения и при достижении нуля переводит игру в фазу голосования.
    /// </summary>
    /// <param name="secondsLeft">Оставшееся количество секунд обсуждения.</param>
    /// <param name="movedToVoting"><c>true</c>, если время вышло и игра перешла в фазу голосования.</param>
    /// <returns><c>true</c>, если игра находилась в фазе обсуждения.</returns>
    public bool TickDiscussion(out int secondsLeft, out bool movedToVoting)
    {
        lock (_syncLock)
        {
            secondsLeft = 0;
            movedToVoting = false;

            if (_phase != GamePhase.Discussion)
            {
                return false;
            }

            _discussionSecondsLeft--;
            if (_discussionSecondsLeft <= 0)
            {
                _discussionSecondsLeft = 0;
                StartVotingPhaseLocked();
                movedToVoting = true;
            }

            secondsLeft = _discussionSecondsLeft;
            return true;
        }
    }

    /// <summary>
    /// Генерирует сценарий катастрофы, бункер, раздаёт уникальные карты и переводит партию в 1-й раунд раскрытия.
    /// </summary>
    /// <returns>Словарь личных рук игроков (PlayerId → список из 6 скрытых карт) для адресной отправки.</returns>
    public Dictionary<string, List<TraitCard>> StartGame()
    {
        lock (_syncLock)
        {
            _disaster = _generator.GenerateDisaster();
            _bunker = _generator.GenerateBunker();
            _roundNumber = 1;
            _voting.Reset();

            List<List<TraitCard>> hands = _generator.DealHands(_players.Count);
            var privateHands = new Dictionary<string, List<TraitCard>>();

            for (int i = 0; i < _players.Count; i++)
            {
                ServerPlayer player = _players[i];
                player.IsAlive = true;
                player.IsConnected = true;
                player.HasVoted = false;
                player.Hand = hands[i];

                privateHands[player.Id] = CloneCards(player.Hand);
            }

            StartRevealRoundLocked();
            return privateHands;
        }
    }

    /// <summary>
    /// Обрабатывает разрыв соединения с игроком и при необходимости продвигает текущую фазу или завершает партию.
    /// </summary>
    /// <param name="playerId">Идентификатор отключившегося игрока.</param>
    /// <returns>Описание последствий отключения для рассылки клиентам.</returns>
    public DisconnectOutcome HandleDisconnect(string playerId)
    {
        lock (_syncLock)
        {
            ServerPlayer? player = _players.FirstOrDefault(p => p.Id == playerId);
            if (player is null)
            {
                return new DisconnectOutcome { Found = false };
            }

            var outcome = new DisconnectOutcome
            {
                Found = true,
                PlayerName = player.Name
            };

            if (_phase == GamePhase.Lobby)
            {
                _players.Remove(player);
                UpdateLobbyStatusText();
                outcome.SystemMessage = $"{player.Name} покинул лобби.";
                return outcome;
            }

            bool wasAlive = player.IsAlive;
            player.IsConnected = false;

            if (_phase == GamePhase.GameOver)
            {
                outcome.SystemMessage = $"{player.Name} отключился.";
                return outcome;
            }

            if (!wasAlive)
            {
                outcome.SystemMessage = $"Наблюдатель {player.Name} отключился.";
                return outcome;
            }

            player.IsAlive = false;
            outcome.SystemMessage = $"{player.Name} отключился и выбывает из партии.";

            List<ServerPlayer> alivePlayers = GetAliveConnectedPlayersLocked();
            if (alivePlayers.Count <= BunkerCapacity)
            {
                outcome.CancelDiscussionTimer = true;
                outcome.GameOver = FinishGameLocked("Игра завершена досрочно из-за отключения игрока.");
                return outcome;
            }

            if (_phase == GamePhase.Reveal && _turns.CurrentPlayerId == playerId)
            {
                outcome.StartDiscussionTimer = AdvanceTurnOrStartDiscussionLocked();
            }
            else if (_phase == GamePhase.Voting || _phase == GamePhase.Revote)
            {
                bool needsRestart = _voting.HandlePlayerDisconnected(playerId, _players);
                if (needsRestart)
                {
                    StartVotingPhaseLocked();
                }
                else if (_voting.VotingComplete(alivePlayers))
                {
                    var voteOutcome = new VoteOutcome();
                    ResolveVotingLocked(voteOutcome);
                    outcome.VoteResult = voteOutcome.Summary;
                    outcome.GameOver = voteOutcome.GameOver;
                    if (!string.IsNullOrEmpty(voteOutcome.SystemMessage))
                    {
                        outcome.SystemMessage = $"{outcome.SystemMessage} {voteOutcome.SystemMessage}";
                    }
                }
                else
                {
                    UpdateVotingStatusTextLocked();
                }
            }

            return outcome;
        }
    }

    /// <summary>
    /// Создаёт системное сообщение чата с текущим временем сервера.
    /// </summary>
    /// <param name="text">Текст системного уведомления.</param>
    /// <returns>Объект системного сообщения чата.</returns>
    public ChatBroadcastPayload CreateSystemMessage(string text)
    {
        return new ChatBroadcastPayload
        {
            SenderName = "Система",
            Text = text,
            Timestamp = DateTime.Now.ToString("HH:mm:ss"),
            IsSystem = true
        };
    }

    /// <summary>
    /// Формирует публичный снимок текущего состояния игры для рассылки всем клиентам.
    /// </summary>
    /// <returns>Объект <see cref="GameStatePayload"/> с открытыми данными партии.</returns>
    public GameStatePayload BuildGameState()
    {
        lock (_syncLock)
        {
            return new GameStatePayload
            {
                Phase = _phase,
                RoundNumber = _roundNumber,
                Disaster = _disaster,
                Bunker = _bunker,
                Players = _players.Select(p => p.ToPlayerInfo()).ToList(),
                CurrentTurnPlayerId = _turns.CurrentPlayerId,
                CardsRemainingInTurn = _turns.CardsRemaining,
                DiscussionSecondsLeft = _discussionSecondsLeft,
                VoteCandidateIds = [.. _voting.CandidateIds],
                StatusText = _statusText
            };
        }
    }

    #endregion

    #region Private methods

    private void StartRevealRoundLocked()
    {
        _phase = GamePhase.Reveal;
        _voting.Reset();
        _discussionSecondsLeft = 0;

        foreach (ServerPlayer player in _players)
        {
            player.HasVoted = false;
        }

        _turns.StartRound(GetAliveConnectedPlayersLocked(), CardsPerTurn);
        UpdateRevealStatusTextLocked();
    }

    private bool AdvanceTurnOrStartDiscussionLocked()
    {
        if (_turns.AdvanceToNextPlayer(_players, CardsPerTurn))
        {
            UpdateRevealStatusTextLocked();
            return false;
        }

        StartDiscussionPhaseLocked();
        return true;
    }

    private void StartDiscussionPhaseLocked()
    {
        _phase = GamePhase.Discussion;
        _turns.Reset();
        _discussionSecondsLeft = DiscussionDurationSeconds;
        _statusText = $"Раунд {_roundNumber}: обсуждение в чате ({_discussionSecondsLeft} сек.)";
    }

    private void StartVotingPhaseLocked()
    {
        _phase = GamePhase.Voting;
        List<string> candidates = GetAliveConnectedPlayersLocked()
            .Select(p => p.Id)
            .ToList();

        _voting.StartVoting(_players, candidates);
        UpdateVotingStatusTextLocked();
    }

    private void ResolveVotingLocked(VoteOutcome outcome)
    {
        outcome.VotingCompleted = true;

        bool allowRevote = _phase == GamePhase.Voting;
        VoteResultPayload summary = _voting.Tally(allowRevote, out List<string> topCandidates, out string? eliminatedId);

        if (summary.IsTie)
        {
            outcome.Summary = summary;
            _phase = GamePhase.Revote;
            _voting.StartVoting(_players, topCandidates);

            string candidateNames = string.Join(", ", topCandidates.Select(GetPlayerNameLocked));
            _statusText = $"Ничья! Переголосование между: {candidateNames}";
            outcome.SystemMessage = $"Ничья в голосовании! Переголосование между: {candidateNames}.";
            return;
        }

        ServerPlayer eliminatedPlayer = _players.First(p => p.Id == eliminatedId);
        eliminatedPlayer.IsAlive = false;

        summary.EliminatedPlayerId = eliminatedPlayer.Id;
        summary.EliminatedPlayerName = eliminatedPlayer.Name;
        outcome.Summary = summary;

        outcome.SystemMessage = summary.WasRandomTieBreak
            ? $"Повторная ничья! Случайный выбор изгнал игрока {eliminatedPlayer.Name}."
            : $"По итогам голосования изгнан игрок {eliminatedPlayer.Name}.";

        List<ServerPlayer> alivePlayers = GetAliveConnectedPlayersLocked();
        if (alivePlayers.Count <= BunkerCapacity)
        {
            outcome.GameOver = FinishGameLocked("Бункер закрыт! Определены выжившие.");
        }
        else
        {
            _roundNumber++;
            StartRevealRoundLocked();
        }
    }

    private GameOverPayload FinishGameLocked(string summaryText)
    {
        _phase = GamePhase.GameOver;
        _discussionSecondsLeft = 0;
        _turns.Reset();
        _voting.Reset();

        foreach (ServerPlayer player in _players)
        {
            foreach (TraitCard card in player.Hand)
            {
                card.IsRevealed = true;
            }
        }

        List<PlayerInfo> winners = _players
            .Where(p => p.IsAlive && p.IsConnected)
            .Select(p => p.ToPlayerInfo())
            .ToList();

        List<PlayerInfo> eliminated = _players
            .Where(p => !p.IsAlive || !p.IsConnected)
            .Select(p => p.ToPlayerInfo())
            .ToList();

        string winnerNames = string.Join(", ", winners.Select(w => w.Name));
        _statusText = $"Игра окончена! В бункер попали: {winnerNames}";

        return new GameOverPayload
        {
            Winners = winners,
            Eliminated = eliminated,
            Summary = summaryText
        };
    }

    private List<ServerPlayer> GetAliveConnectedPlayersLocked()
    {
        return _players.Where(p => p.IsAlive && p.IsConnected).ToList();
    }

    private string GetPlayerNameLocked(string playerId)
    {
        return _players.FirstOrDefault(p => p.Id == playerId)?.Name ?? "Игрок";
    }

    private void UpdateLobbyStatusText()
    {
        int readyCount = _players.Count(p => p.IsReady);
        if (_players.Count == MaxPlayers && readyCount == MaxPlayers)
        {
            _statusText = "Все игроки готовы! Запуск игры...";
        }
        else
        {
            _statusText = $"Ожидание игроков в лобби ({_players.Count}/{MaxPlayers}, готовы: {readyCount})";
        }
    }

    private void UpdateRevealStatusTextLocked()
    {
        string currentName = _turns.CurrentPlayerId is not null ? GetPlayerNameLocked(_turns.CurrentPlayerId) : string.Empty;
        _statusText = $"Раунд {_roundNumber}: ход игрока {currentName} (открыть карт: {_turns.CardsRemaining})";
    }

    private void UpdateVotingStatusTextLocked()
    {
        List<ServerPlayer> alive = GetAliveConnectedPlayersLocked();
        int votedCount = alive.Count(p => p.HasVoted);
        string title = _phase == GamePhase.Revote ? "Переголосование" : "Голосование";
        _statusText = $"Раунд {_roundNumber}: {title} ({votedCount}/{alive.Count})";
    }

    private static List<TraitCard> CloneCards(List<TraitCard> cards)
    {
        return cards.Select(c => new TraitCard
        {
            Category = c.Category,
            Value = c.Value,
            IsRevealed = c.IsRevealed
        }).ToList();
    }


    #endregion
}
