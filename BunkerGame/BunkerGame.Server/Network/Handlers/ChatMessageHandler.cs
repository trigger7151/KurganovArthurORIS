using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network.Handlers;

public class ChatMessageHandler : IMessageHandler
{
    private readonly GameServerContext _context;

    public string Type => MessageType.ChatMessage;
    public bool RequiresAuth => true;

    public ChatMessageHandler(GameServerContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken)
    {
        ChatMessagePayload? payload = ProtocolSerializer.DeserializePayload<ChatMessagePayload>(message);
        if (payload is null)
        {
            await _context.Connections.SendErrorAsync(client, "Некорректное сообщение чата.");
            return;
        }

        if (!_context.Session.TryCreateChatMessage(client.PlayerId!, payload.Text, out ChatMessageDto? chatMessage, out string? error) || chatMessage is null)
        {
            await _context.Connections.SendErrorAsync(client, error ?? "Не удалось отправить сообщение.");
            return;
        }

        await _context.Connections.BroadcastAsync(MessageType.ChatBroadcast, chatMessage);
    }
}
