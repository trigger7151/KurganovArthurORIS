using System.Net.Sockets;
using System.Text.Json;
using BunkerGame.Shared.Models;
using BunkerGame.Shared.Protocol;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Client.Services;

public class TcpGameClient : IDisposable
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;
    private bool _isConnected;
    private bool _manualDisconnect;

    public bool IsConnected => _isConnected;

    public event Action<ProtocolMessage>? MessageReceived;
    public event Action<string>? Disconnected;

    public async Task ConnectAsync(string host, int port, string name, string email)
    {
        Disconnect();

        _manualDisconnect = false;
        _tcpClient = new TcpClient();

        using var connectCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await _tcpClient.ConnectAsync(host, port, connectCts.Token);

        NetworkStream stream = _tcpClient.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
        _cts = new CancellationTokenSource();
        _isConnected = true;

        _ = Task.Run(() => ListenLoopAsync(_cts.Token));

        await SendJoinAsync(name, email);
    }

    public Task SendJoinAsync(string name, string email)
    {
        return SendAsync(MessageType.Join, new JoinPayload { Name = name, Email = email });
    }

    public Task SendSetReadyAsync(bool isReady)
    {
        return SendAsync(MessageType.SetReady, new SetReadyPayload { IsReady = isReady });
    }

    public Task SendRevealCardAsync(CardCategory category)
    {
        return SendAsync(MessageType.RevealCard, new RevealCardPayload { Category = category });
    }

    public Task SendChatMessageAsync(string text)
    {
        return SendAsync(MessageType.ChatMessage, new ChatMessagePayload { Text = text });
    }

    public Task SendCastVoteAsync(string targetPlayerId)
    {
        return SendAsync(MessageType.CastVote, new CastVotePayload { TargetPlayerId = targetPlayerId });
    }

    public Task SendRestartGameAsync()
    {
        return SendRawAsync(ProtocolSerializer.Serialize(MessageType.RestartGame));
    }

    public void Disconnect()
    {
        _manualDisconnect = true;
        CloseResources();
    }

    public void Dispose()
    {
        Disconnect();
    }

    private Task SendAsync<T>(string type, T payload)
    {
        string json = ProtocolSerializer.Serialize(type, payload);
        return SendRawAsync(json);
    }

    private async Task SendRawAsync(string json)
    {
        if (!_isConnected || _writer is null)
        {
            return;
        }

        await _sendLock.WaitAsync();
        try
        {
            if (_isConnected && _writer is not null)
            {
                await _writer.WriteLineAsync(json);
            }
        }
        catch (IOException)
        {
            HandleUnexpectedDisconnect("Соединение с сервером потеряно.");
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ListenLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested && _reader is not null)
            {
                string? line = await _reader.ReadLineAsync(token);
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
                    continue;
                }

                if (message is not null && !string.IsNullOrWhiteSpace(message.Type))
                {
                    MessageReceived?.Invoke(message);
                }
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
            if (!_manualDisconnect)
            {
                HandleUnexpectedDisconnect("Сервер разорвал соединение.");
            }
        }
    }

    private void HandleUnexpectedDisconnect(string reason)
    {
        bool wasConnected = _isConnected;
        CloseResources();
        if (wasConnected)
        {
            Disconnected?.Invoke(reason);
        }
    }

    private void CloseResources()
    {
        _isConnected = false;

        try
        {
            _cts?.Cancel();
        }
        catch
        {
        }

        try
        {
            _cts?.Dispose();
        }
        catch
        {
        }
        _cts = null;

        try
        {
            _reader?.Dispose();
        }
        catch
        {
        }
        _reader = null;

        try
        {
            _writer?.Dispose();
        }
        catch
        {
        }
        _writer = null;

        try
        {
            _tcpClient?.Close();
        }
        catch
        {
        }
        _tcpClient = null;
    }
}
