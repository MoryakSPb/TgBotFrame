using System.Net;
using MessagePack;

namespace TgBotFrame.Transmitter.Shared;

[MessagePackObject]
public record HttpPackedMessageResponse : HttpPackedMessage
{
    [Key(3)]
    public required HttpStatusCode StatusCode { get; init; }

    [Key(4)]
    public string Reason { get; init; } = string.Empty;

    public static async Task<HttpPackedMessageResponse> Pack(HttpResponseMessage message,
        CancellationToken cancellationToken = default)
    {
        await using Stream stream = await message.Content.ReadAsStreamAsync(cancellationToken);
        int length = (int)stream.Length;
        byte[] array = new byte[length];
        await stream.ReadExactlyAsync(array.AsMemory(0, length), cancellationToken);

        return new()
        {
            StatusCode = message.StatusCode,
            Reason = message.ReasonPhrase ?? string.Empty,
            Headers = message.Headers.ToDictionary(x => x.Key, x => (IReadOnlyCollection<string>)[.. x.Value]),
            ContentLength = length,
            Content = array ?? [],
        };
    }

    public static HttpResponseMessage Unpack(HttpPackedMessageResponse message, HttpRequestMessage? request = null)
    {
        HttpResponseMessage result = new(message.StatusCode);
        foreach (KeyValuePair<string, IReadOnlyCollection<string>> header in message.Headers)
            result.Headers.Add(header.Key, header.Value);
        result.Content = new ByteArrayContent(message.Content, 0, message.ContentLength);
        result.ReasonPhrase = message.Reason;
        result.RequestMessage = request;
        return result;
    }
}