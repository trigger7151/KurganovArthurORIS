using DotAndGame.Models;
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace DotAndGame.Services
{
    class TcpGameClient
    {
        private TcpClient? _client;
        private StreamReader? _reader;
        private StreamWriter? _writer;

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

        private object ReceiveMessagesAsync()
        {
            throw new NotImplementedException();
        }
    }
}
