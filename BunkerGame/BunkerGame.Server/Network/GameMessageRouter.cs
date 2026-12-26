using BunkerGame.Server.Game.Outcomes;
using BunkerGame.Server.Network.Handlers;
using BunkerGame.Shared.Protocol;

namespace BunkerGame.Server.Network;

public class GameMessageRouter
{
    private readonly GameServerContext _context;
    private readonly Dictionary<string, IMessageHandler> _handlers;

    public GameMessageRouter(GameServerContext context, IEnumerable<IMessageHandler> handlers)
    {
        _context = context;
        _handlers = handlers.ToDictionary(h => h.Type, StringComparer.Ordinal);
    }

    public async Task RouteMessageAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        if (!_handlers.TryGetValue(message.Type, out IMessageHandler? handler))
        {
            await _context.Connections.SendErrorAsync(client, $"Неподдерживаемый тип сообщения: {message.Type}");
            return;
        }

        if (handler.RequiresAuth && string.IsNullOrEmpty(client.PlayerId))
        {
            await _context.Connections.SendErrorAsync(client, "Сначала выполните вход (Join).");
            return;
        }

        await handler.HandleAsync(client, message, serverToken);
    }

    public async Task HandleDisconnectedAsync(ClientHandler client, CancellationToken serverToken)
    {
        _context.Connections.Remove(client);

        if (string.IsNullOrEmpty(client.PlayerId))
        {
            Console.WriteLine("Отключился неавторизованный клиент.");
            return;
        }

        DisconnectOutcome outcome = _context.Session.HandleDisconnect(client.PlayerId);
        if (!outcome.Found)
        {
            return;
        }

        Console.WriteLine($"Игрок отключился: {outcome.PlayerName}");

        if (outcome.CancelDiscussionTimer)
        {
            _context.Timer.Cancel();
        }

        if (outcome.VoteResult is not null)
        {
            await _context.Connections.BroadcastAsync(MessageType.VoteResult, outcome.VoteResult);
        }

        await _context.BroadcastGameStateAsync();

        if (!string.IsNullOrEmpty(outcome.SystemMessage))
        {
            await _context.BroadcastSystemMessageAsync(outcome.SystemMessage);
        }

        if (outcome.GameOver is not null)
        {
            await _context.Connections.BroadcastAsync(MessageType.GameOver, outcome.GameOver);
        }
        else if (outcome.StartDiscussionTimer)
        {
            await _context.BeginDiscussionPhaseAsync(serverToken);
        }
    }
}
