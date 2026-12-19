using BunkerGame.Shared.Protocol;

namespace BunkerGame.Server.Network.Handlers;

public class RestartGameMessageHandler : IMessageHandler
{
    private readonly GameServerContext _context;

    public string Type => MessageType.RestartGame;
    public bool RequiresAuth => true;

    public RestartGameMessageHandler(GameServerContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        if (!_context.Session.TryRestartGame(client.PlayerId!, out string? error))
        {
            await _context.Connections.SendErrorAsync(client, error ?? "Не удалось перезапустить игру.");
            return;
        }

        _context.Timer.Cancel();
        Console.WriteLine("Комната возвращена в лобби для новой партии.");

        await _context.BroadcastGameStateAsync();
        await _context.BroadcastSystemMessageAsync(
            "Комната возвращена в лобби. Подтвердите готовность для новой партии.");
    }
}
