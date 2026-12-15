using DotAndGame.Shared.Models;
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace DotAndGame.Services
{
    class TcpGameClient: IDisposable
    {
        private TcpClient? _client;
        private StreamReader? _reader;
        private StreamWriter? _writer;
        public event Action<GameMessage>? MessageReceived;

        public async Task ConnectAsync(
        string host,
        int port,
        string userName)
        {
            if (_client is not null)
            {
                throw new InvalidOperationException(
                    "Клиент уже подключён.");
            }

            var client = new TcpClient();

            try
            {
                await client.ConnectAsync(host, port);

                NetworkStream stream = client.GetStream();

                var reader = new StreamReader(stream);
                var writer = new StreamWriter(stream)
                {
                    AutoFlush = true
                };

                _client = client;
                _reader = reader;
                _writer = writer;

                var messageModel = new GameMessage() {Type = "Join", Name = userName};
                var messageJson = JsonSerializer.Serialize(messageModel);

                // Первое сообщение — имя пользователя.
                await writer.WriteLineAsync(messageJson);

                // Ожидаем сообщения независимо от UI.
                _ = ReceiveMessagesAsync();
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        private async Task ReceiveMessagesAsync()
        {
            try
            {
                while (_reader is not null)
                {
                    string? messageJson =
                        await _reader.ReadLineAsync();

                    if (messageJson is null)
                    {
                        break;
                    }

                    var messageModel = JsonSerializer.Deserialize<GameMessage>(messageJson);
                    if (messageModel is not null)
                        MessageReceived?.Invoke(messageModel);
                }
            }
            catch (IOException)
            {
                // MessageReceived?.Invoke(
                //     "Соединение с сервером прервано.");
            }
            catch (ObjectDisposedException)
            {
                // Соединение закрыто пользователем.
            }
            finally
            {
                Dispose();
                // MessageReceived?.Invoke("Соединение с сервером прервано.");
            }
        }

        public async Task SendPointAsync(float x, float y)
        {
            var message = new GameMessage
            {
                Type = "PlacePoint",
                X = x,
                Y = y
            };

            string json = JsonSerializer.Serialize(message);

            await _writer!.WriteLineAsync(json);
        }

        public void Dispose()
        {
            _reader?.Dispose();
            _writer?.Dispose();
            _client?.Dispose();

            _reader = null;
            _writer = null;
            _client = null;
        }
    }
}
