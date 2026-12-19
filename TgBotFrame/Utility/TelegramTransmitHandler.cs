using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using MessagePack;
using Microsoft.Extensions.Options;
using TgBotFrame.Options;
using TgBotFrame.Transmitter.Shared;

namespace TgBotFrame.Utility;

public class TelegramTransmitHandler(HttpClient client, IOptions<TransmitOptions> options) : DelegatingHandler
{
    private static readonly FixedWindowRateLimiter _limiter =
        new(new()
        {
            AutoReplenishment = true,
            QueueLimit = 1024,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            Window = TimeSpan.FromSeconds(1),
            PermitLimit = 30,
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using RateLimitLease lease =
            await _limiter.AcquireAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        if (lease.IsAcquired)
        {
            using HttpRequestMessage transmitRequest = new(HttpMethod.Post, options.Value.Url);
            transmitRequest.Headers.Authorization = new(@"Bearer", options.Value.Token);
            HttpPackedMessageRequest packedRequest =
                await HttpPackedMessageRequest.Pack(request, cancellationToken);
            transmitRequest.Content = new ByteArrayContent(
                MessagePackSerializer.Serialize(packedRequest, MessagePackSerializerOptions.Default));
            transmitRequest.RequestUri = new(options.Value.Url);

            using HttpResponseMessage result = await client.SendAsync(transmitRequest, cancellationToken);

            if (!result.IsSuccessStatusCode)
            {
                return new(result.StatusCode);
            }

            await using Stream resultStream = await result.Content.ReadAsStreamAsync(cancellationToken);
            HttpPackedMessageResponse packedResponse =
                MessagePackSerializer.Deserialize<HttpPackedMessageResponse>(resultStream,
                    MessagePackSerializerOptions.Default);
            return HttpPackedMessageResponse.Unpack(packedResponse, request);
        }

        HttpResponseMessage response = new(HttpStatusCode.TooManyRequests);
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            response.Headers.Add(
                @"Retry-After",
                ((int)Math.Floor(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture));
        }

        return response;
    }
}