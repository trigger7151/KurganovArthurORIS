using BunkerGame.Shared.Protocol;

namespace BunkerGame.Server.Network.Handlers;

public interface IMessageHandler
{
    string Type { get; }
    bool RequiresAuth { get; }
    Task HandleAsync(ClientHandler client, ProtocolMessage message, CancellationToken serverToken);
}
