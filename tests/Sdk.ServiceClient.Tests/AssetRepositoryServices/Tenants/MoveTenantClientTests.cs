using System.Net;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.System;
using Sdk.ServiceClient.Tests.BotServices;

namespace Sdk.ServiceClient.Tests.AssetRepositoryServices.Tenants;

/// <summary>
///     AB#9631: <c>MoveTenantAsync</c> posts the move in the client's tenant with the tenant, the new parent and the dry
///     run flag, reads the plan or result with its affected identity links, and surfaces a refusal's problem details.
/// </summary>
public class MoveTenantClientTests : IClassFixture<LoopbackHttpService>
{
    private readonly LoopbackHttpService _service;
    private readonly AssetServicesClient _client;

    private const string Result = """
        {"dryRun":true,"moved":false,"tenantId":"t1","oldParentTenantId":"o1","newParentTenantId":"n1",
         "registryChanges":[{"registryTenantId":"octosystem","change":"update","description":"d"}],
         "formerAncestors":["o1"],"movedTenantIds":["t1","t2"],
         "affectedLinks":[{"tenantId":"t1","type":"OctoTenantIdentityProvider","id":"aa01","name":"ParentTenant_o1",
           "formerAncestorTenantId":"o1","effect":"e"}],
         "uncheckedTenantIds":[],
         "trackedMirrors":[{"clientId":"o1-app","trackingTenantId":"o1","tenantId":"t2"}],"summary":"s"}
        """;

    public MoveTenantClientTests(LoopbackHttpService service)
    {
        _service = service;
        _service.Reset();
        _client = new AssetServicesClient(
            new AssetServiceClientOptions { EndpointUri = _service.BaseUrl, TenantId = "admin1" },
            A.Fake<IAssetServiceClientAccessToken>());
    }

    [Fact]
    public async Task MoveTenantAsync_DryRun_PostsInTheClientsTenant_AndReadsThePlan()
    {
        _service.RespondWith("/admin1/v1/tenants/move", 200, Result);

        var plan = await _client.MoveTenantAsync("t1", "n1", dryRun: true);

        var request = _service.SingleRequest();
        Assert.StartsWith("POST /admin1/v1/tenants/move?", request);
        Assert.Contains("childTenantId=t1", request);
        Assert.Contains("newParentTenantId=n1", request);
        Assert.Contains("dryRun=true", request);
        Assert.True(plan.DryRun);
        Assert.Equal("o1", plan.OldParentTenantId);
        Assert.Equal(["o1"], plan.FormerAncestors);
        Assert.Equal(["t1", "t2"], plan.MovedTenantIds);
        var link = Assert.Single(plan.AffectedLinks);
        Assert.Equal(TenantMoveAffectedLinkDto.OctoTenantIdentityProviderType, link.Type);
        Assert.Equal("ParentTenant_o1", link.Name);
        var mirror = Assert.Single(plan.TrackedMirrors);
        Assert.Equal("o1-app", mirror.ClientId);
        Assert.Equal("o1", mirror.TrackingTenantId);
        Assert.Equal("t2", mirror.TenantId);
    }

    [Fact]
    public async Task MoveTenantAsync_WithoutDryRun_SendsDryRunFalse()
    {
        _service.RespondWith("/admin1/v1/tenants/move", 200, Result.Replace("\"dryRun\":true,\"moved\":false",
            "\"dryRun\":false,\"moved\":true"));

        var result = await _client.MoveTenantAsync("t1", "n1");

        Assert.Contains("dryRun=false", _service.SingleRequest());
        Assert.True(result.Moved);
    }

    [Fact]
    public async Task MoveTenantAsync_Refused_ThrowsWithTheProblemCode()
    {
        _service.RespondWith("/admin1/v1/tenants/move", 403,
            """{"status":403,"code":"TenantManagementRequired","message":"m","step":"check"}""");

        var error = await Assert.ThrowsAsync<ServiceClientResultException>(() => _client.MoveTenantAsync("t1", "n1"));

        Assert.Equal(HttpStatusCode.Forbidden, error.HttpStatusCode);
        Assert.Contains(TenantMoveProblemCodes.TenantManagementRequired, error.ResponseContent);
    }

    [Fact]
    public async Task MoveTenantAsync_RefusedForTrackedMirrors_ThrowsWithTheCodeAndTheMirrors()
    {
        _service.RespondWith("/admin1/v1/tenants/move", 409,
            """
            {"status":409,"code":"TenantMoveMirroredClientsTracked","message":"m","step":"check",
             "mirrors":[{"clientId":"o1-app","trackingTenantId":"o1","tenantId":"t1"}]}
            """);

        var error = await Assert.ThrowsAsync<ServiceClientResultException>(() => _client.MoveTenantAsync("t1", "n1"));

        Assert.Equal(HttpStatusCode.Conflict, error.HttpStatusCode);
        Assert.Contains(TenantMoveProblemCodes.MirroredClientsTracked, error.ResponseContent);
        Assert.Contains("o1-app", error.ResponseContent);
    }

    [Theory]
    [InlineData("", "n1")]
    [InlineData("t1", "")]
    public async Task MoveTenantAsync_WithoutIds_IsRejectedBeforeAnyCall(string tenantId, string newParentTenantId)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _client.MoveTenantAsync(tenantId, newParentTenantId));
    }
}
