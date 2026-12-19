using BunkerGame.Server.Network;

namespace BunkerGame.Server;

internal class Program
{
    private static async Task Main(string[] args)
    {
        using var cts = new CancellationTokenSource();

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        var server = new TcpGameServer(8888);
        await server.StartAsync(cts.Token);
    }
}
