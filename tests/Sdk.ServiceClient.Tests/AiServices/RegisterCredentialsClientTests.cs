using System.Net;
using System.Text;
using System.Text.Json;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.AiServices;

namespace Sdk.ServiceClient.Tests.AiServices;

/// <summary>
///     AB#10676 — the AI client registers a Claude subscription credential in full shape under the tenant route
///     <c>{tenantId}/v1/credentials/register</c>. A local HTTP listener plays the AI service.
/// </summary>
public sealed class RegisterCredentialsClientTests : IDisposable
{
    private const string FakeAccess = "fake-access-token-not-a-secret";
    private const string FakeRefresh = "fake-refresh-token-not-a-secret";
    private const string FakeDevice = "fake-device-token-not-a-secret";

    private readonly HttpListener _listener = new();
    private readonly string _baseUri;
    private string? _method;
    private string? _pathAndQuery;
    private string? _body;
    private int _statusCode = 200;
    private string _responseJson =
        "{\"status\":\"Active\",\"accessExpiresAt\":\"2026-12-08T10:00:00Z\",\"refreshExpiresAt\":\"2027-01-06T10:00:00Z\",\"generation\":3}";

    public RegisterCredentialsClientTests()
    {
        var started = false;
        var uri = "";
        for (var port = 47000 + Random.Shared.Next(0, 2000); !started; port++)
        {
            try
            {
                uri = $"http://127.0.0.1:{port}/";
                _listener.Prefixes.Clear();
                _listener.Prefixes.Add(uri);
                _listener.Start();
                started = true;
            }
            catch (HttpListenerException)
            {
                // port taken, try the next one
            }
        }

        _baseUri = uri;
        _ = Task.Run(Serve);
    }

    public void Dispose() => _listener.Close();

    private async Task Serve()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception)
            {
                return;
            }

            _method = context.Request.HttpMethod;
            _pathAndQuery = context.Request.Url?.PathAndQuery;
            using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
            {
                _body = await reader.ReadToEndAsync();
            }

            var bytes = Encoding.UTF8.GetBytes(_responseJson);
            context.Response.StatusCode = _statusCode;
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        }
    }

    private AiServicesClient CreateClient(string tenant = "customer") =>
        new(new AiServiceClientOptions { EndpointUri = _baseUri, TenantId = tenant },
            A.Fake<IAiServiceClientAccessToken>());

    private static RegisterCredentialsRequestDto FullRequest() => new()
    {
        AccessToken = FakeAccess,
        RefreshToken = FakeRefresh,
        AccessExpiresAt = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc),
        RefreshExpiresAt = new DateTime(2027, 1, 6, 10, 0, 0, DateTimeKind.Utc),
        Scopes = "user:inference,user:profile,user:sessions:claude_code",
        SubscriptionType = "max",
        RateLimitTier = "default_claude_max_20x",
        TrustedDeviceToken = FakeDevice,
    };

    [Fact]
    public async Task RegisterCredentials_PostsTheFullShapeToTheTenantRoute()
    {
        var status = await CreateClient().RegisterCredentialsAsync(FullRequest());

        Assert.Equal("POST", _method);
        Assert.Equal("/customer/v1/credentials/register", _pathAndQuery);
        using var doc = JsonDocument.Parse(_body!);
        var root = doc.RootElement;
        Assert.Equal(FakeAccess, root.GetProperty("accessToken").GetString());
        Assert.Equal(FakeRefresh, root.GetProperty("refreshToken").GetString());
        Assert.Equal(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc),
            root.GetProperty("accessExpiresAt").GetDateTime().ToUniversalTime());
        Assert.Equal(new DateTime(2027, 1, 6, 10, 0, 0, DateTimeKind.Utc),
            root.GetProperty("refreshExpiresAt").GetDateTime().ToUniversalTime());
        Assert.Equal("user:inference,user:profile,user:sessions:claude_code", root.GetProperty("scopes").GetString());
        Assert.Equal("max", root.GetProperty("subscriptionType").GetString());
        Assert.Equal("default_claude_max_20x", root.GetProperty("rateLimitTier").GetString());
        Assert.Equal(FakeDevice, root.GetProperty("trustedDeviceToken").GetString());

        Assert.Equal("Active", status.Status);
        Assert.Equal(3, status.Generation);
    }

    [Fact]
    public async Task RegisterCredentials_WithoutTokens_IsRefusedBeforeAnyRequest()
    {
        var request = FullRequest();
        request.RefreshToken = "";

        await Assert.ThrowsAnyAsync<ArgumentException>(() => CreateClient().RegisterCredentialsAsync(request));
        Assert.Null(_method);
    }

    [Fact]
    public async Task RegisterCredentials_Forbidden_ThrowsWithTheStatusCode()
    {
        _statusCode = 403;
        _responseJson = "{}";

        var ex = await Assert.ThrowsAsync<ServiceClientResultException>(
            () => CreateClient().RegisterCredentialsAsync(FullRequest()));
        Assert.Equal(HttpStatusCode.Forbidden, ex.HttpStatusCode);
    }

    [Fact]
    public void ToString_NamesNoSecret()
    {
        var text = FullRequest().ToString();

        Assert.DoesNotContain(FakeAccess, text);
        Assert.DoesNotContain(FakeRefresh, text);
        Assert.DoesNotContain(FakeDevice, text);
        Assert.Contains("max", text);
    }
}
