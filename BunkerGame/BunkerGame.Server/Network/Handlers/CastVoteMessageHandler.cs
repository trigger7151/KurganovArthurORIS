using BunkerGame.Server.Game.Outcomes;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network.Handlers;

public class CastVoteMessageHandler : IMessageHandler
{
    private readonly GameServerContext _context;

    public string Type => MessageType.CastVote;
    public bool RequiresAuth => true;

    public CastVoteMessageHandler(GameServerContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        CastVotePayload? payload = ProtocolSerializer.DeserializePayload<CastVotePayload>(message);
        if (payload is null || string.IsNullOrWhiteSpace(payload.TargetPlayerId))
        {
            await _context.Connections.SendErrorAsync(client, "Некорректные данные голосования.");
            return;
        }

        if (!_context.Session.TryCastVote(client.PlayerId!, payload.TargetPlayerId, out VoteOutcome? outcome, out string? error) || outcome is null)
        {
            await _context.Connections.SendErrorAsync(client, error ?? "Не удалось учесть голос.");
            return;
        }

        Console.WriteLine($"Игрок {outcome.VoterName} проголосовал.");

        if (outcome.VotingCompleted && outcome.Summary is not null)
        {
            await _context.Connections.BroadcastAsync(MessageType.VoteResult, outcome.Summary);

            if (!string.IsNullOrEmpty(outcome.SystemMessage))
            {
                await _context.BroadcastSystemMessageAsync(outcome.SystemMessage);
            }
        }

        await _context.BroadcastGameStateAsync();

        if (outcome.GameOver is not null)
        {
            await _context.Connections.BroadcastAsync(MessageType.GameOver, outcome.GameOver);
        }
    }
}
