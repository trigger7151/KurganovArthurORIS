using BunkerGame.Server.Models;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network.Handlers;

public class JoinMessageHandler : IMessageHandler
{
    private readonly GameServerContext _context;

    public string Type => MessageType.Join;
    public bool RequiresAuth => false;

    public JoinMessageHandler(GameServerContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        if (!string.IsNullOrEmpty(client.PlayerId))
        {
            await _context.Connections.SendErrorAsync(client, "Вы уже вошли в комнату.");
            return;
        }

        JoinPayload? payload = ProtocolSerializer.DeserializePayload<JoinPayload>(message);
        if (payload is null)
        {
            await _context.Connections.SendErrorAsync(client, "Отсутствуют данные для входа.");
            return;
        }

        if (!_context.Session.TryJoin(payload.Name, payload.Email, out ServerPlayer? player, out string? error) || player is null)
        {
            await _context.Connections.SendErrorAsync(client, error ?? "Не удалось войти в комнату.");
            return;
        }

        client.PlayerId = player.Id;
        Console.WriteLine($"Игрок вошёл: {player.Name} ({player.Email}) [{player.Id}]");

        await _context.Connections.SendToAsync(client, MessageType.Welcome, new WelcomePayload { PlayerId = player.Id });
        await _context.BroadcastGameStateAsync();
        await _context.BroadcastSystemMessageAsync($"{player.Name} подключился к лобби.");
    }
}
