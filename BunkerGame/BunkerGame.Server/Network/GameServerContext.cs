using BunkerGame.Server.Game;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network;

public class GameServerContext
{
    public GameSession Session { get; }
    public ConnectionManager Connections { get; }
    public DiscussionTimer Timer { get; }

    public GameServerContext(
        GameSession session,
        ConnectionManager connections,
        DiscussionTimer timer)
    {
        Session = session;
        Connections = connections;
        Timer = timer;
    }

    public Task BroadcastGameStateAsync()
    {
        GameStatePayload state = Session.BuildGameState();
        return Connections.BroadcastAsync(MessageType.GameState, state);
    }

    public Task BroadcastSystemMessageAsync(string text)
    {
        return Connections.BroadcastAsync(
            MessageType.ChatBroadcast,
            Session.CreateSystemMessage(text));
    }

    public async Task BeginDiscussionPhaseAsync(CancellationToken serverToken)
    {
        await BroadcastSystemMessageAsync(
            $"Начинается обсуждение! У вас {GameSession.DiscussionDurationSeconds} секунд.");

        Timer.Start(serverToken, OnDiscussionTickAsync);
    }

    private async Task<bool> OnDiscussionTickAsync()
    {
        if (!Session.TickDiscussion(out int secondsLeft, out bool movedToVoting))
        {
            return false;
        }

        await Connections.BroadcastAsync(
            MessageType.TimerTick,
            new TimerTickPayload { SecondsLeft = secondsLeft });

        if (movedToVoting)
        {
            await BroadcastGameStateAsync();
            await BroadcastSystemMessageAsync(
                "Время обсуждения вышло! Начинается голосование на изгнание.");
            return false;
        }

        return true;
    }
}
