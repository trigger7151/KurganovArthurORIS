using System.Text.Json;
using System.Text.Json.Serialization;

namespace BunkerGame.Shared.Protocol;

public static class ProtocolSerializer
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize<T>(string type, T payload)
    {
        var message = new ProtocolMessage
        {
            Type = type,
            Payload = JsonSerializer.Serialize(payload, Options)
        };
        return JsonSerializer.Serialize(message, Options);
    }

    public static string Serialize(string type)
    {
        var message = new ProtocolMessage
        {
            Type = type,
            Payload = null
        };
        return JsonSerializer.Serialize(message, Options);
    }

    public static ProtocolMessage? DeserializeProtocolMessage(string json)
    {
        return JsonSerializer.Deserialize<ProtocolMessage>(json, Options);
    }

    public static T? DeserializePayload<T>(ProtocolMessage message)
    {
        if (string.IsNullOrEmpty(message.Payload))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(message.Payload, Options);
    }
}
