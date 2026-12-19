using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network.Handlers;

public class SetReadyMessageHandler : IMessageHandler
{
    private readonly GameServerContext _context;

    public string Type => MessageType.SetReady;
    public bool RequiresAuth => true;

    public SetReadyMessageHandler(GameServerContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        SetReadyPayload? payload = ProtocolSerializer.DeserializePayload<SetReadyPayload>(message);
        if (payload is null)
        {
            await _context.Connections.SendErrorAsync(client, "Некорректные данные готовности.");
            return;
        }

        if (!_context.Session.TrySetReady(client.PlayerId!, payload.IsReady, out bool allReady, out string? error))
        {
            await _context.Connections.SendErrorAsync(client, error ?? "Не удалось обновить готовность.");
            return;
        }

        if (allReady)
        {
            await StartGameAsync();
        }
        else
        {
            await _context.BroadcastGameStateAsync();
        }
    }

    private async Task StartGameAsync()
    {
        Console.WriteLine("Все 4 игрока готовы. Запуск партии «Бункер»!");
        Dictionary<string, List<TraitCard>> hands = _context.Session.StartGame();

        foreach (KeyValuePair<string, List<TraitCard>> pair in hands)
        {
            ClientHandler? targetClient = _context.Connections.FindByPlayerId(pair.Key);
            if (targetClient is not null)
            {
                await _context.Connections.SendToAsync(
                    targetClient,
                    MessageType.PrivateHand,
                    new PrivateHandPayload { Cards = pair.Value });
            }
        }

        await _context.BroadcastGameStateAsync();
        await _context.BroadcastSystemMessageAsync(
            "Партия началась! Раунд 1: игроки по очереди открывают по 2 характеристики.");
    }
}
