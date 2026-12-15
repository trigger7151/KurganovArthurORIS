namespace Server;
using DotAndGame.Shared.Models;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using System.Text.Json;
// запускаем сервер

class ServerObject
{
    TcpListener tcpListener = new TcpListener(IPAddress.Any, 8888);
    private List<PlayerObject> players = new List<PlayerObject>();
    private readonly object _lock = new();
    private readonly List<GamePoint> _points = new();

    protected internal async Task ListenConnectionsAsync()
    {
        try
        {
            tcpListener.Start();
            Console.WriteLine("Сервер запущен. Ожидание подключений...");

            while (true)
            {
                TcpClient tcpClient = await tcpListener.AcceptTcpClientAsync();
                PlayerObject playerObject = new PlayerObject(tcpClient, this);
                lock (_lock)
                {
                    players.Add(playerObject);
                }
                Task.Run(playerObject.ProcessMessagesAsync);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            Disconnect();
        }
    }

    private void Disconnect()
    {
        throw new NotImplementedException();
    }

    internal async Task RegisterPlayerAsync(PlayerObject player)
    {
        List<Player>? playerModels;
        List<GamePoint> pointsSnapshot;
        lock (_lock)
        {
            playerModels = players.Select(p => new Player() { Id = p.PlayerId, Name = p.Name }).ToList();
            pointsSnapshot = _points.ToList();
        }
        var stateMessage = new GameMessage
        {
            Type = "GameState",
            Players = playerModels,
            Points = pointsSnapshot
        };
        await player.Writer.WriteLineAsync(JsonSerializer.Serialize(stateMessage));
        await player.Writer.FlushAsync();

        var messageModel = new GameMessage() { Type = "Players", Players = playerModels };
        var messageJson = JsonSerializer.Serialize(messageModel);

        await BroadcastMessageAsync(messageJson);


    }

    internal async Task BroadcastMessageAsync(string json)
    {
        List<PlayerObject> recipients;
        lock (_lock)
        {
            recipients = players.ToList();
        }
        foreach (var client in recipients)
        {
            try
            {
                await client.Writer.WriteLineAsync(json);
                await client.Writer.FlushAsync();
            }
            catch
            {
            }
        }
    }

    protected internal async Task RemoveConnection(string id)
    {
        PlayerObject? playerObject;
        List<Player>? playerModels;
        lock (_lock)
        {
            // получаем по id закрытое подключение
            playerObject = players.FirstOrDefault(c => c.PlayerId == id);
            // и удаляем его из списка подключений
            if (playerObject != null) players.Remove(playerObject);
            playerObject?.Close();
            playerModels = players.Select(p => new Player() { Id = p.PlayerId, Name = p.Name }).ToList();
        }
        var gameMessageModel = new GameMessage() { Type = "Players", Players = playerModels };
        var gameMessageJson = JsonSerializer.Serialize(gameMessageModel);
        await BroadcastMessageAsync(gameMessageJson);
    }

    internal async Task AddPointAsync(GamePoint point)
    {
        lock (_lock)
        {
            _points.Add(point);
        }

        var response = new GameMessage()
        {
            Type = "PointAdded",
            PlayerId = point.PlayerId,
            X = point.X,
            Y = point.Y,
        };
        var responseJson = JsonSerializer.Serialize(response);
        await BroadcastMessageAsync(responseJson);
    }
}
class PlayerObject
{
    protected internal string PlayerId { get; } = Guid.NewGuid().ToString();
    protected internal string Name { get; private set; }
    protected internal StreamWriter Writer { get; }
    protected internal StreamReader Reader { get; }
    TcpClient client;
    ServerObject server; // объект сервера

    public PlayerObject(TcpClient tcpClient, ServerObject serverObject)
    {
        client = tcpClient;
        server = serverObject;
        // получаем NetworkStream для взаимодействия с сервером
        var stream = client.GetStream();
        // создаем StreamReader для чтения данных
        Reader = new StreamReader(stream);
        // создаем StreamWriter для отправки данных
        Writer = new StreamWriter(stream);
    }

    public async Task ProcessMessagesAsync()
    {
        try
        {
            await ProcessJoinMessage();
            await ProcessPlacePointMessages();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            await server.RemoveConnection(PlayerId);
        }
    }

    private async Task ProcessJoinMessage()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var gameMessageModel = await GetMessageModel(cts.Token);
        if (gameMessageModel is null)
            throw new IOException("Соединение было разорвано");
        if (gameMessageModel.Type != "Join")
            throw new ArgumentException("Тип сообщения был неверным. Ожидается тип: Join");
        Name = gameMessageModel.Name;
        await server.RegisterPlayerAsync(this);
    }

    private async Task ProcessPlacePointMessages()
    {
        while (true)
        {
            GameMessage? gameMessageModel;
            try
            {
                gameMessageModel = await GetMessageModel();
            }
            catch (JsonException)
            {
                continue;
            }
            if (gameMessageModel is null)
                throw new IOException("Соединение было разорвано");
            if (gameMessageModel.Type != "PlacePoint")
                continue;
            if (!float.IsFinite(gameMessageModel.X) ||
                !float.IsFinite(gameMessageModel.Y) ||
                gameMessageModel.X < 0 || gameMessageModel.X > 1 ||
                gameMessageModel.Y < 0 || gameMessageModel.Y > 1)
            {
                continue;
            }

            var point = new GamePoint
            {
                X = gameMessageModel.X,
                Y = gameMessageModel.Y,
                PlayerId = PlayerId
            };

            await server.AddPointAsync(point);
        }
    }

    private async Task<GameMessage> GetMessageModel(CancellationToken token = default)
    {
        string? gameMessageJson = await Reader.ReadLineAsync(token);
        if (gameMessageJson is null)
            return null;
        var gameMessageModel = JsonSerializer.Deserialize<GameMessage>(gameMessageJson);
        return gameMessageModel;
    }

    protected internal void Close()
    {
        Writer.Close();
        Reader.Close();
        client.Close();
    }
}
class Program
{
    static async Task Main(string[] args)
    {
        ServerObject server = new ServerObject();// создаем сервер
        await server.ListenConnectionsAsync();
        Console.WriteLine("Hello, World!");
    }
}
