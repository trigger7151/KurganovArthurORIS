using BunkerGame.Server.Game.Outcomes;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network.Handlers;

public class RevealCardMessageHandler : IMessageHandler
{
    private readonly GameServerContext _context;

    public string Type => MessageType.RevealCard;
    public bool RequiresAuth => true;

    public RevealCardMessageHandler(GameServerContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        RevealCardPayload? payload = ProtocolSerializer.DeserializePayload<RevealCardPayload>(message);
        if (payload is null)
        {
            await _context.Connections.SendErrorAsync(client, "Некорректные данные карты.");
            return;
        }

        if (!_context.Session.TryRevealCard(client.PlayerId!, payload.Category, out RevealOutcome? outcome, out string? error) || outcome is null)
        {
            await _context.Connections.SendErrorAsync(client, error ?? "Не удалось раскрыть карту.");
            return;
        }

        Console.WriteLine($"{outcome.PlayerName} раскрыл карту: {outcome.RevealedCard.Category} — {outcome.RevealedCard.Value}");

        await _context.BroadcastGameStateAsync();
        await _context.BroadcastSystemMessageAsync(
            $"{outcome.PlayerName} открыл характеристику: {outcome.RevealedCard.Value}.");

        if (outcome.StartDiscussionTimer)
        {
            await _context.BeginDiscussionPhaseAsync(serverToken);
        }
    }
}
