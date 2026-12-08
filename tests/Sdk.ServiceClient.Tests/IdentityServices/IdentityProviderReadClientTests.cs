using System.Net;
using System.Text;
using System.Text.Json;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.ConstructionKit.Contracts;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.IdentityServices;

namespace Sdk.ServiceClient.Tests.IdentityServices;

/// <summary>
///     The identity service answers <c>GET identityProviders/{rtId}</c> with the same <see cref="IdentityProvidersResult" />
///     as the list, holding the one provider with its type discriminator. The client returns that provider with its
///     concrete type. A local HTTP listener serves the response serialized as ASP.NET Core does.
/// </summary>
public sealed class IdentityProviderReadClientTests : IDisposable
{
    private const string ProviderRtId = "6b16d3c76c31f6f10b9b1e91";

    private static readonly JsonSerializerOptions ServerJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, Func<IdentityProviderDto>> ProvidersByType = new()
    {
        ["OctoTenant"] = () => new OctoTenantIdentityProviderDto { ParentTenantId = "parent-tenant" },
        ["Google"] = () => new GoogleIdentityProviderDto { ClientId = "google-client" },
        ["Microsoft"] = () => new MicrosoftIdentityProviderDto { ClientId = "microsoft-client" },
        ["Facebook"] = () => new FacebookIdentityProviderDto { ClientId = "facebook-client" },
        ["AzureEntraId"] = () => new AzureEntraIdProviderDto { ClientId = "entra-client", TenantId = "entra-tenant" },
        ["MicrosoftAd"] = () => new MicrosoftAdProviderDto { Host = "ad.example.io" },
        ["OpenLdap"] = () => new OpenLdapProviderDto { Host = "ldap.example.io" }
    };

    private readonly HttpListener _listener;
    private readonly string _baseUri;
    private string? _pathAndQuery;
    private string _responseJson = "{}";
    private int _statusCode = 200;

    public IdentityProviderReadClientTests()
    {
        const int maxAttempts = 50;
        var firstPort = 47000 + Random.Shared.Next(0, 2000);
        for (var attempt = 0;; attempt++)
        {
            var uri = $"http://127.0.0.1:{firstPort + attempt}/";
            var listener = new HttpListener();
            try
            {
                listener.Prefixes.Add(uri);
                listener.Start();
                _listener = listener;
                _baseUri = uri;
                break;
            }
            catch (HttpListenerException) when (attempt < maxAttempts - 1)
            {
                listener.Close();
            }
        }

        _ = Task.Run(Serve);
    }

    public void Dispose() => _listener.Close();

    public static TheoryData<string> ProviderTypeNames => new(ProvidersByType.Keys);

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

            _pathAndQuery = context.Request.Url?.PathAndQuery;
            var bytes = Encoding.UTF8.GetBytes(_responseJson);
            context.Response.StatusCode = _statusCode;
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        }
    }

    private IdentityServicesClient CreateClient() =>
        new(new IdentityServiceClientOptions { EndpointUri = _baseUri, TenantId = "child-tenant" },
            A.Fake<IIdentityServiceClientAccessToken>());

    private void ServeAsTheIdentityService(params IdentityProviderDto[] providers) =>
        _responseJson = JsonSerializer.Serialize(new IdentityProvidersResult { IdentityProviders = providers },
            ServerJsonOptions);

    [Fact]
    public async Task GetIdentityProvider_OctoTenantProvider_ComesBackAsOctoTenantWithItsParent()
    {
        ServeAsTheIdentityService(new OctoTenantIdentityProviderDto
        {
            RtId = OctoObjectId.Parse(ProviderRtId), Name = "parent-login", IsEnabled = true, ParentTenantId = "parent-tenant"
        });

        var provider = await CreateClient().GetIdentityProvider(OctoObjectId.Parse(ProviderRtId));

        Assert.EndsWith($"/child-tenant/v1/identityProviders/{ProviderRtId}", _pathAndQuery);
        var octoTenantProvider = Assert.IsType<OctoTenantIdentityProviderDto>(provider);
        Assert.Equal("parent-tenant", octoTenantProvider.ParentTenantId);
        Assert.Equal("parent-login", octoTenantProvider.Name);
        Assert.Equal(ProviderRtId, octoTenantProvider.RtId.ToString());
        Assert.True(octoTenantProvider.IsEnabled);
    }

    [Theory]
    [MemberData(nameof(ProviderTypeNames))]
    public async Task GetIdentityProvider_EveryProviderType_ComesBackWithItsConcreteType(string typeName)
    {
        var served = ProvidersByType[typeName]();
        served.RtId = OctoObjectId.Parse(ProviderRtId);
        served.Name = $"{typeName}-login";
        ServeAsTheIdentityService(served);

        var provider = await CreateClient().GetIdentityProvider(OctoObjectId.Parse(ProviderRtId));

        Assert.IsType(served.GetType(), provider);
        Assert.Equal($"{typeName}-login", provider.Name);
    }

    [Fact]
    public async Task GetIdentityProvider_ResultWithoutProvider_ThrowsNotFound_LikeAnUnknownRtId()
    {
        ServeAsTheIdentityService();

        var exception = await Assert.ThrowsAsync<ServiceClientResultException>(
            () => CreateClient().GetIdentityProvider(OctoObjectId.Parse(ProviderRtId)));

        Assert.Equal(HttpStatusCode.NotFound, exception.HttpStatusCode);
        Assert.Contains(ProviderRtId, exception.Message);
    }

    [Fact]
    public async Task GetIdentityProvider_UnknownRtId_ThrowsNotFound()
    {
        _statusCode = 404;
        _responseJson = "{\"status\":404,\"title\":\"Not Found\"}";

        var exception = await Assert.ThrowsAsync<ServiceClientResultException>(
            () => CreateClient().GetIdentityProvider(OctoObjectId.Parse(ProviderRtId)));

        Assert.Equal(HttpStatusCode.NotFound, exception.HttpStatusCode);
    }
}
