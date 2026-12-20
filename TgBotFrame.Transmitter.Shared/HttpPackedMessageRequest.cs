using System.Net.Http.Json;
using MessagePack;

namespace TgBotFrame.Transmitter.Shared;

[MessagePackObject]
public record HttpPackedMessageRequest : HttpPackedMessage
{
    [Key(3)]
    public required string Method { get; init; }

    [Key(4)]
    public required Uri? Url { get; init; }

    public static async Task<HttpPackedMessageRequest> Pack(HttpRequestMessage message,
        CancellationToken cancellationToken = default)
    {
        byte[]? array = null;
        int length = 0;
        if (message.Content is JsonContent jsonContent)
        {
            array = await jsonContent.ReadAsByteArrayAsync(cancellationToken);
            length = array.Length;
        }
        else if (message.Content is not null)
        {
            await using Stream stream = await message.Content.ReadAsStreamAsync(cancellationToken);
            length = (int)stream.Length;
            array = new byte[length];
            for (int i = 0; i < length; i++)
            {
                int value = stream.ReadByte();
                if (value < 0) break;
                array[i] = (byte)value;
            }
        }

        Dictionary<string, IReadOnlyCollection<string>> headers =
            message.Headers.ToDictionary(x => x.Key, x => (IReadOnlyCollection<string>)[.. x.Value]);

        return new()
        {
            Method = message.Method.Method,
            Url = message.RequestUri,
            Headers = headers,
            ContentLength = length,
            Content = array ?? [],
        };
    }

    public static HttpRequestMessage Unpack(HttpPackedMessageRequest message)
    {
        HttpRequestMessage result = new(new(message.Method), message.Url);
        foreach (KeyValuePair<string, IReadOnlyCollection<string>> header in message.Headers)
            result.Headers.Add(header.Key, header.Value);
        result.Content = new ByteArrayContent(message.Content, 0, message.ContentLength);
        return result;
    }
}