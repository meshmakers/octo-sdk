using System.Net;
using System.Text.Json;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.System;
using Sdk.ServiceClient.Tests.BotServices;

namespace Sdk.ServiceClient.Tests.AssetRepositoryServices.CkModelCatalog;

/// <summary><see cref="AssetServicesClient.GetIndexStatesAsync" /> on the wire.</summary>
public class CkIndexStatesTests : IClassFixture<LoopbackHttpService>
{
    private const string Route = "/acme/v1/models/IndexStates";

    private const string Body = """
        {"evaluatedTypeCount":3,"failedCount":1,"missingCount":0,"unknownCount":1,"items":[
          {"ckModelId":"Demo-1.0.0","ckTypeId":"Demo/A","name":"ix_a","indexType":"unique","fields":["serial"],"isUnique":true,
           "state":"failed","errorText":"E11000 duplicate key error","recordedAt":"2026-01-02T03:04:05Z","collectionCount":2,
           "affectedCollections":[
             {"collectionName":"RtEntity_A","indexName":"ix_a","state":"failed","errorText":"E11000 duplicate key error","recordedAt":"2026-01-02T03:04:05Z"},
             {"collectionName":"RtEntity_B","indexName":"ix_a","state":null}]},
          {"ckModelId":"Demo-1.0.0","ckTypeId":"Demo/B","name":"ix_b","indexType":"ascending","fields":["name"],"state":null,"collectionCount":1},
          {"ckModelId":"Demo-1.0.0","ckTypeId":"Demo/C","name":null,"indexType":"text","fields":["name"],"state":null,"collectionCount":0},
          {"ckModelId":"Demo-1.0.0","ckTypeId":"Demo/D","name":"ix_d","indexType":"ascending","fields":["name"],"state":"applied","collectionCount":1}]}
        """;

    private readonly LoopbackHttpService _service;
    private readonly AssetServicesClient _client;

    public CkIndexStatesTests(LoopbackHttpService service)
    {
        _service = service;
        _service.Reset();
        _client = new AssetServicesClient(new AssetServiceClientOptions { EndpointUri = _service.BaseUrl },
            A.Fake<IAssetServiceClientAccessToken>());
    }

    [Fact]
    public async Task WithoutFilter_ReadsEveryMember()
    {
        _service.RespondWith(Route, 200, Body);

        var result = await _client.GetIndexStatesAsync("acme", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal($"GET {Route}", _service.SingleRequest());
        Assert.Equal((3, 1, 0, 1),
            (result.EvaluatedTypeCount, result.FailedCount, result.MissingCount, result.UnknownCount));
        var failed = result.Items[0];
        Assert.Equal(("Demo-1.0.0", "Demo/A", "ix_a", "unique", true, CkIndexStateNames.Failed),
            (failed.CkModelId, failed.CkTypeId, failed.Name, failed.IndexType, failed.IsUnique, failed.State));
        Assert.Equal(["serial"], failed.Fields);
        Assert.Equal("E11000 duplicate key error", failed.ErrorText);
        Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), failed.RecordedAt!.Value.ToUniversalTime());
        Assert.Equal(["RtEntity_A", "RtEntity_B"], failed.AffectedCollections.Select(c => c.CollectionName));
    }

    /// <summary>A failed index with an unread collection is not in <c>unknownCount</c>; the item still tells it.</summary>
    [Fact]
    public async Task HasUnreadCollection_IsTrueForAFailedIndexToo_AndFalseWhenNoCollectionNeedsTheIndex()
    {
        _service.RespondWith(Route, 200, Body);

        var result = await _client.GetIndexStatesAsync("acme", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal([true, true, false, false], result.Items.Select(i => i.HasUnreadCollection));
        Assert.Equal(["failed", "unknown", "noCollection", "applied"], result.Items.Select(i => i.EffectiveState));
        var json = JsonSerializer.Serialize(result);
        Assert.DoesNotContain("HasUnreadCollection", json, StringComparison.Ordinal);
        Assert.DoesNotContain("EffectiveState", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Filters_TravelAsQueryParameters_TheStateRepeated()
    {
        _service.RespondWith(Route, 200, Body);

        await _client.GetIndexStatesAsync("acme", "Demo", "Demo/A", [CkIndexStateNames.Failed, CkIndexStateNames.Missing],
            TestContext.Current.CancellationToken);

        var parts = _service.SingleRequest().Split('?');
        Assert.Equal($"GET {Route}", parts[0]);
        Assert.Equal("modelName=Demo&ckTypeId=Demo/A&state=failed&state=missing", Uri.UnescapeDataString(parts[1]));
    }

    [Fact]
    public async Task AnOlderAssetRepository_IsNamed_InsteadOfAnEmptyAnswer()
    {
        _service.RespondWith(Route, 404, "");

        var e = await Assert.ThrowsAsync<CkIndexStatesUnsupportedException>(() =>
            _client.GetIndexStatesAsync("acme", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.NotFound, e.HttpStatusCode);
        Assert.Contains("Update the platform", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMissingTenant_KeepsTheMessageOfTheService()
    {
        _service.RespondWith(Route, 404, """{"message":"Tenant 'acme' does not exist."}""");

        var e = await Assert.ThrowsAsync<ServiceClientResultException>(() =>
            _client.GetIndexStatesAsync("acme", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Contains("Tenant 'acme' does not exist.", e.Message, StringComparison.Ordinal);
    }
}
