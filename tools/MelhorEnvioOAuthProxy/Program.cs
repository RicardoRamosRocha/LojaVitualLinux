using System.Net;

const string callbackPath = "/api/integrations/melhorenvio/callback";
var backendUrl = Environment.GetEnvironmentVariable("OAUTH_BACKEND_URL")
    ?? "http://127.0.0.1:5268";

if (!Uri.TryCreate(backendUrl, UriKind.Absolute, out var backendUri)
    || backendUri.Scheme is not ("http" or "https")
    || !IPAddress.IsLoopback(backendUri.Host is { } host && IPAddress.TryParse(host, out var address) ? address : IPAddress.None))
{
    throw new InvalidOperationException("OAUTH_BACKEND_URL deve apontar para um backend HTTP local.");
}

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 8790));
builder.Services.AddHttpClient("backend", client =>
{
    client.BaseAddress = backendUri;
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();
app.Run(async context =>
{
    if (!string.Equals(context.Request.Path.Value, callbackPath, StringComparison.Ordinal))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    if (!HttpMethods.IsGet(context.Request.Method))
    {
        context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
        context.Response.Headers.Allow = HttpMethods.Get;
        return;
    }

    var client = context.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("backend");
    using var response = await client.GetAsync(
        $"{callbackPath}{context.Request.QueryString}",
        HttpCompletionOption.ResponseHeadersRead,
        context.RequestAborted);

    context.Response.StatusCode = (int)response.StatusCode;
    if (response.Content.Headers.ContentType is { } contentType)
    {
        context.Response.ContentType = contentType.ToString();
    }

    await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
});

await app.RunAsync();
