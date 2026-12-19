using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network;

public class ConnectionManager
{
    private readonly object _clientsLock = new();
    private readonly List<ClientHandler> _clients = [];

    public void Add(ClientHandler client)
    {
        lock (_clientsLock)
        {
            _clients.Add(client);
        }
    }

    public void Remove(ClientHandler client)
    {
        lock (_clientsLock)
        {
            _clients.Remove(client);
        }
    }

    public ClientHandler? FindByPlayerId(string playerId)
    {
        lock (_clientsLock)
        {
            return _clients.FirstOrDefault(c => c.PlayerId == playerId);
        }
    }

    public Task SendToAsync<T>(ClientHandler client, string type, T payload)
    {
        string json = ProtocolSerializer.Serialize(type, payload);
        return client.SendAsync(json);
    }

    public Task SendErrorAsync(ClientHandler client, string errorMessage)
    {
        return SendToAsync(client, MessageType.Error, new ErrorPayload { Message = errorMessage });
    }

    public async Task BroadcastAsync<T>(string type, T payload)
    {
        string json = ProtocolSerializer.Serialize(type, payload);
        List<ClientHandler> snapshot;

        lock (_clientsLock)
        {
            snapshot = [.. _clients];
        }

        List<Task> tasks = snapshot
            .Where(c => !string.IsNullOrEmpty(c.PlayerId))
            .Select(c => c.SendAsync(json))
            .ToList();

        await Task.WhenAll(tasks);
    }

    public void DisposeAll()
    {
        List<ClientHandler> snapshot;
        lock (_clientsLock)
        {
            snapshot = [.. _clients];
            _clients.Clear();
        }

        foreach (ClientHandler client in snapshot)
        {
            client.Dispose();
        }
    }
}
