using System.Net;
using System.Net.Sockets;
using BunkerGame.Server.Game;
using BunkerGame.Server.Network.Handlers;

namespace BunkerGame.Server.Network;

public class TcpGameServer
{
    private readonly IPAddress _address;
    private readonly int _port;
    private readonly GameServerContext _context;
    private readonly GameMessageRouter _router;

    public TcpGameServer(int port, IPAddress? address = null)
    {
        _port = port;
        _address = address ?? IPAddress.Loopback;

        _context = new GameServerContext(
            new GameSession(),
            new ConnectionManager(),
            new DiscussionTimer());

        IMessageHandler[] handlers =
        [
            new JoinMessageHandler(_context),
            new SetReadyMessageHandler(_context),
            new RevealCardMessageHandler(_context),
            new ChatMessageHandler(_context),
            new CastVoteMessageHandler(_context),
            new RestartGameMessageHandler(_context)
        ];

        _router = new GameMessageRouter(_context, handlers);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var listener = new TcpListener(_address, _port);
        listener.Start();
        Console.WriteLine($"TCP-сервер «Бункер» запущен на {_address}:{_port}.");

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient tcpClient = await listener.AcceptTcpClientAsync(cancellationToken);
                var handler = new ClientHandler(
                    tcpClient,
                    (client, message) => _router.RouteMessageAsync(client, message, cancellationToken),
                    client => _router.HandleDisconnectedAsync(client, cancellationToken));

                _context.Connections.Add(handler);
                Console.WriteLine($"Новое подключение: {tcpClient.Client.RemoteEndPoint}");
                _ = Task.Run(() => handler.StartListeningAsync(cancellationToken), cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _context.Timer.Cancel();
            listener.Stop();
            _context.Connections.DisposeAll();
            Console.WriteLine("Сервер остановлен.");
        }
    }
}
