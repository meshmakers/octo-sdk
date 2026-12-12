using System.Net;
using System.Text;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.AiServices;

namespace Sdk.ServiceClient.Tests.AiServices;

/// <summary>
///     AB#10849 — the AI client sets a knowledge page's status with a POST to
///     <c>{tenantId}/v1/knowledgePages/{slug}/status</c> (the client's tenant) and reads the new version; a refusal
///     surfaces the ProblemDetails body. A local HTTP listener plays the AI service.
/// </summary>
public sealed class KnowledgePageStatusClientTests : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly string _baseUri;
    private string? _method;
    private string? _pathAndQuery;
    private string? _body;
    private string _responseJson = "{}";
    private int _statusCode = 200;

    public KnowledgePageStatusClientTests()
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

    private AiServicesClient CreateClient() =>
        new(new AiServiceClientOptions { EndpointUri = _baseUri, TenantId = "aidev" },
            A.Fake<IAiServiceClientAccessToken>());

    [Fact]
    public async Task SetStatus_PostsToTheTenantRoute_WithStatusNoteAndExpectedVersion()
    {
        _responseJson = "{\"slug\":\"rollout-seed-change\",\"status\":\"Verified\",\"version\":4," +
                        "\"versionName\":\"rollout-seed-change@t4\"}";

        var result = await CreateClient().SetKnowledgePageStatusAsync("rollout-seed-change",
            new SetKnowledgePageStatusRequestDto { Status = "Verified", Note = "checked", ExpectedVersion = 3 });

        Assert.Equal("POST", _method);
        Assert.Equal("/aidev/v1/knowledgePages/rollout-seed-change/status", _pathAndQuery);
        Assert.Contains("\"status\":\"Verified\"", _body);
        Assert.Contains("\"note\":\"checked\"", _body);
        Assert.Contains("\"expectedVersion\":3", _body);
        Assert.Equal(4, result.Version);
        Assert.Equal("rollout-seed-change@t4", result.VersionName);
    }

    [Fact]
    public async Task SetStatus_Refused_ThrowsWithTheProblemDetails()
    {
        _statusCode = 403;
        _responseJson = "{\"title\":\"Knowledge curation\",\"status\":403," +
                        "\"detail\":\"curating knowledge pages needs the role KnowledgeCurator\"}";

        var error = await Assert.ThrowsAsync<ServiceClientResultException>(() =>
            CreateClient().SetKnowledgePageStatusAsync("page-a", new SetKnowledgePageStatusRequestDto { Status = "Verified" }));

        Assert.Equal(HttpStatusCode.Forbidden, error.HttpStatusCode);
        Assert.Contains("KnowledgeCurator", error.ResponseContent);
    }
}
