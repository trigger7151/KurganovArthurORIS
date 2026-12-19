using System.Net.Sockets;
using System.Text.Json;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Network;

public class ClientHandler : IDisposable
{
    private readonly TcpClient _tcpClient;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly Func<ClientHandler, ProtocolMessage, Task> _onMessage;
    private readonly Func<ClientHandler, Task> _onDisconnected;
    private bool _disposed;

    public string? PlayerId { get; set; }

    public ClientHandler(
        TcpClient tcpClient,
        Func<ClientHandler, ProtocolMessage, Task> onMessage,
        Func<ClientHandler, Task> onDisconnected)
    {
        _tcpClient = tcpClient;
        _onMessage = onMessage;
        _onDisconnected = onDisconnected;

        NetworkStream stream = tcpClient.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task StartListeningAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                string? line = await _reader.ReadLineAsync(cancellationToken);
                if (line is null)
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                ProtocolMessage? message;
                try
                {
                    message = ProtocolSerializer.DeserializeProtocolMessage(line);
                }
                catch (JsonException)
                {
                    string errorJson = ProtocolSerializer.Serialize(
                        MessageType.Error,
                        new ErrorPayload { Message = "Некорректный формат JSON." });
                    await SendAsync(errorJson);
                    continue;
                }

                if (message is null || string.IsNullOrWhiteSpace(message.Type))
                {
                    string errorJson = ProtocolSerializer.Serialize(
                        MessageType.Error,
                        new ErrorPayload { Message = "Пустой тип сообщения." });
                    await SendAsync(errorJson);
                    continue;
                }

                await _onMessage(this, message);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            Dispose();
            await _onDisconnected(this);
        }
    }

    public async Task SendAsync(string json)
    {
        if (_disposed)
        {
            return;
        }

        await _sendLock.WaitAsync();
        try
        {
            if (!_disposed)
            {
                await _writer.WriteLineAsync(json);
            }
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _reader.Dispose();
        }
        catch
        {
        }

        try
        {
            _writer.Dispose();
        }
        catch
        {
        }

        try
        {
            _tcpClient.Close();
        }
        catch
        {
        }
    }
}
