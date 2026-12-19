using System.Net;
using MessagePack;
using TgBotFrame.Transmitter.Shared;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<HttpClient>();
string token = builder.Configuration["Token"] ?? throw new InvalidOperationException("Token not configured");
token = "Bearer " + token;
WebApplication app = builder.Build();

HttpClient client = new();
app.MapPost("/", async x =>
{
    if (!string.Equals(x.Request.Headers.Authorization.ToString(), token, StringComparison.Ordinal))
    {
        x.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        return;
    }

    HttpPackedMessageRequest request;
    try
    {
        request = await
            MessagePackSerializer.DeserializeAsync<HttpPackedMessageRequest>(x.Request.Body,
                MessagePackSerializerOptions.Default);
    }
    catch (Exception)
    {
        x.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        return;
    }

    HttpPackedMessageResponse packedResponse;
    try
    {
        HttpRequestMessage unpacked = HttpPackedMessageRequest.Unpack(request);
        unpacked.Content?.Headers.ContentType = new("application/json", "utf-8");
        unpacked.Content?.Headers.ContentLength = request.ContentLength;

        using HttpResponseMessage response = await client.SendAsync(unpacked).ConfigureAwait(false);
        packedResponse = await HttpPackedMessageResponse.Pack(response).ConfigureAwait(false);
    }
    catch (HttpRequestException e)
    {
        x.Response.StatusCode = e.StatusCode is null ? 470 + (int)e.HttpRequestError : (int)e.StatusCode.Value;
        return;
    }

    x.Response.StatusCode = (int)HttpStatusCode.OK;
    byte[] result = MessagePackSerializer.Serialize(packedResponse, MessagePackSerializerOptions.Default);
    x.Response.ContentType = "application/x-msgpack";
    x.Response.ContentLength = result.Length;
    await x.Response.Body.WriteAsync(result).ConfigureAwait(false);
    await x.Response.Body.FlushAsync();
});

await app.RunAsync().ConfigureAwait(false);