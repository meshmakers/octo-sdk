using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Meshmakers.Octo.Sdk.ServiceClient;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Blueprints;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.System;
using Sdk.ServiceClient.Tests.BotServices;

namespace Sdk.ServiceClient.Tests.AssetRepositoryServices.Blueprints;

/// <summary>The verdict, the snapshot option and the snapshot endpoints of blueprint updates on the wire.</summary>
public class BlueprintSnapshotClientTests : IClassFixture<LoopbackHttpService>
{
    private const string ListRoute = "/acme/v1/blueprints/snapshots";
    private const string SnapshotId = "6a0e000000000000000a0001";
    private const string PreviewRoute = "/acme/v1/blueprints/updates/preview";
    private const string UpdateRoute = "/acme/v1/blueprints/updates/apply";
    private const string InstallRoute = "/acme/v1/blueprints/apply";

    private const string Head = """
        "snapshotId":"6a0e000000000000000a0001","blueprintName":"Shop","fromVersion":"1.0.0","toVersion":"2.0.0","mode":"Merge",
        "createdAt":"2026-01-02T03:04:05Z","state":"Completed","entityCount":3,
        "ckModelsBefore":{"Demo":"1.0.0"},"ckModelsAfter":{"Demo":"1.1.0"},
        "reversibility":{"isReversible":false,"reasons":[{"cause":"CkMigration","subject":"Demo-1.1.0","message":"m"}]}
        """;

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly LoopbackHttpService _service;
    private readonly AssetServicesClient _client;

    public BlueprintSnapshotClientTests(LoopbackHttpService service)
    {
        _service = service;
        _service.Reset();
        _client = new AssetServicesClient(new AssetServiceClientOptions { EndpointUri = _service.BaseUrl },
            A.Fake<IAssetServiceClientAccessToken>());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_ReadsTheVerdict_TheSnapshotErrorAndTheNotRestorableAttributes()
    {
        _service.RespondWith(PreviewRoute, 200, """
            {"targetVersion":"Shop-2.0.0","snapshotError":"too large",
             "reversibility":{"isReversible":false,"reasons":[
               {"cause":"MigrationMode","subject":"Shop-2.0.0","message":"m1"},{"cause":"SomethingNew","subject":"s","message":"m2"}]},
             "notRestorable":[{"entityId":"e1","ckTypeId":"Demo/A","entityWellKnownName":"one","attributeName":"password"}]}
            """);

        var preview = await _client.PreviewBlueprintUpdateAsync("acme",
            new BlueprintUpdateRequestDto { TargetVersion = "Shop-2.0.0" });

        Assert.False(preview.Reversibility!.IsReversible);
        Assert.Equal([("MigrationMode", "Shop-2.0.0", "m1"), ("SomethingNew", "s", "m2")],
            preview.Reversibility.Reasons.Select(r => (r.Cause, r.Subject, r.Message)));
        Assert.Equal("too large", preview.SnapshotError);
        var attribute = Assert.Single(preview.NotRestorable);
        Assert.Equal(("e1", "Demo/A", "one", "password"),
            (attribute.EntityId, attribute.CkTypeId, attribute.EntityWellKnownName, attribute.AttributeName));
    }

    [Fact]
    public async Task Update_ReadsTheSnapshotIdAndTheVerdict()
    {
        _service.RespondWith(UpdateRoute, 200,
            """{"success":true,"snapshotId":"6a0e000000000000000a0001","reversibility":{"isReversible":true,"reasons":[]},"notRestorable":[]}""");

        var result = await _client.ApplyBlueprintUpdateAsync("acme", new BlueprintUpdateRequestDto { TargetVersion = "Shop-2.0.0" });

        Assert.Equal(SnapshotId, result.SnapshotId);
        Assert.True(result.Reversibility!.IsReversible);
    }

    [Fact]
    public async Task Install_ReadsOneSnapshotPerChangedBlueprint()
    {
        _service.RespondWith(InstallRoute, 200, """
            {"success":true,"snapshots":[
              {"snapshotId":"6a0e000000000000000a0001","blueprintName":"Shop","reversibility":{"isReversible":true,"reasons":[]}},
              {"snapshotId":null,"blueprintName":"Base","reversibility":{"isReversible":false,"reasons":[{"cause":"NoSnapshot","subject":"Base","message":"m"}]}}]}
            """);

        var result = await _client.ApplyBlueprintAsync("acme", new BlueprintApplyRequestDto { BlueprintId = "Shop-2.0.0" });

        Assert.Equal([("Shop", SnapshotId, true), ("Base", null, false)],
            result.Snapshots!.Select(s => (s.BlueprintName, s.SnapshotId, s.Reversibility!.IsReversible)));
    }

    /// <summary>Not known must neither read as "yes" nor vanish from the answer of a consumer that leaves out nulls.</summary>
    [Fact]
    public void AnAnswerOfAnOlderService_IsNotKnown_AndStaysVisible()
    {
        var preview = JsonSerializer.Deserialize<BlueprintUpdatePreviewDto>("""{"targetVersion":"Shop-2.0.0"}""", Web)!;
        var update = JsonSerializer.Deserialize<BlueprintUpdateResultDto>("""{"success":true}""", Web)!;
        var install = JsonSerializer.Deserialize<BlueprintApplyResultDto>("""{"success":true}""", Web)!;

        Assert.Null(preview.Reversibility);
        Assert.Null(update.Reversibility);
        Assert.Null(install.Snapshots);
        Assert.Empty(preview.NotRestorable);
        Assert.Empty(update.NotRestorable);
        var withoutNulls = new JsonSerializerOptions(Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        Assert.Contains("\"reversibility\":null", JsonSerializer.Serialize(preview, withoutNulls), StringComparison.Ordinal);
        Assert.Contains("\"reversibility\":null", JsonSerializer.Serialize(update, withoutNulls), StringComparison.Ordinal);
        Assert.Contains("\"snapshots\":null", JsonSerializer.Serialize(install, withoutNulls), StringComparison.Ordinal);
        Assert.Contains("\"reversibility\":null", JsonSerializer.Serialize(new BlueprintSnapshotDetailsDto(), withoutNulls),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task SnapshotOption_TravelsInAllThreeRequests_AndIsUnsetByDefault()
    {
        _service.RespondWith(PreviewRoute, 200, "{}");
        _service.RespondWith(UpdateRoute, 200, """{"success":true}""");
        _service.RespondWith(InstallRoute, 200, """{"success":true}""");
        var update = new BlueprintUpdateRequestDto { TargetVersion = "Shop-2.0.0", Snapshot = BlueprintSnapshotOptions.AllowWithout };

        await _client.PreviewBlueprintUpdateAsync("acme", update);
        await _client.ApplyBlueprintUpdateAsync("acme", update);
        await _client.ApplyBlueprintAsync("acme",
            new BlueprintApplyRequestDto { BlueprintId = "Shop-2.0.0", Snapshot = BlueprintSnapshotOptions.AllowWithout });

        Assert.Equal(3, _service.Bodies.Count);
        Assert.All(_service.Bodies, body => Assert.Contains("\"snapshot\":\"AllowWithout\"", body, StringComparison.Ordinal));
        Assert.Null(new BlueprintUpdateRequestDto().Snapshot);
        Assert.Null(new BlueprintApplyRequestDto().Snapshot);
    }

    [Theory]
    [InlineData(BlueprintSnapshotException.UpdateRunning)]
    [InlineData(BlueprintSnapshotException.SnapshotTooLarge)]
    [InlineData(BlueprintSnapshotException.SnapshotFailed)]
    public async Task AnOperationStoppedByItsSnapshot_ThrowsTheCodedException(string code)
    {
        var body = $$"""{"status":409,"code":"{{code}}","blueprintId":"Shop-2.0.0","detail":"{{code}}: Nothing was changed."}""";
        _service.RespondWith(UpdateRoute, 409, body);
        _service.RespondWith(InstallRoute, 409, body);

        var update = await Assert.ThrowsAsync<BlueprintSnapshotException>(() =>
            _client.ApplyBlueprintUpdateAsync("acme", new BlueprintUpdateRequestDto { TargetVersion = "Shop-2.0.0" }));
        var install = await Assert.ThrowsAsync<BlueprintSnapshotException>(() => _client.ApplyBlueprintAsync("acme", "Shop-2.0.0"));

        Assert.All([update, install], e =>
        {
            Assert.Equal((code, "Shop-2.0.0", $"{code}: Nothing was changed.", HttpStatusCode.Conflict),
                (e.Code, e.BlueprintId, e.Detail, e.HttpStatusCode));
            Assert.Equal($"Conflict: {code}: Nothing was changed.", e.Message);
        });
    }

    [Fact]
    public async Task OtherConflicts_KeepTheirException()
    {
        _service.RespondWith(UpdateRoute, 409, """{"code":"CK_UPGRADE_BLOCKED","blockers":[]}""");
        await Assert.ThrowsAsync<CkUpgradeBlockedException>(() =>
            _client.ApplyBlueprintUpdateAsync("acme", new BlueprintUpdateRequestDto { TargetVersion = "Shop-2.0.0" }));

        _service.RespondWith(UpdateRoute, 409, "[]");
        var e = await Assert.ThrowsAsync<ServiceClientResultException>(() =>
            _client.ApplyBlueprintUpdateAsync("acme", new BlueprintUpdateRequestDto { TargetVersion = "Shop-2.0.0" }));
        Assert.Equal(typeof(ServiceClientResultException), e.GetType());
    }

    [Fact]
    public async Task List_ReadsEveryMember()
    {
        _service.RespondWith(ListRoute, 200, $$"""[{{{Head}}}]""");

        var snapshot = Assert.Single(await _client.ListBlueprintSnapshotsAsync("acme", cancellationToken: Ct));

        Assert.Equal($"GET {ListRoute}", _service.SingleRequest());
        Assert.Equal((SnapshotId, "Shop", "1.0.0", "2.0.0", "Merge", "Completed", 3),
            (snapshot.SnapshotId, snapshot.BlueprintName, snapshot.FromVersion, snapshot.ToVersion, snapshot.Mode, snapshot.State,
                snapshot.EntityCount));
        Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), snapshot.CreatedAt.ToUniversalTime());
        Assert.Equal(("1.0.0", "1.1.0"), (snapshot.CkModelsBefore["Demo"], snapshot.CkModelsAfter["Demo"]));
        Assert.Equal("CkMigration", Assert.Single(snapshot.Reversibility!.Reasons).Cause);
    }

    [Fact]
    public async Task List_FiltersByBlueprint()
    {
        _service.RespondWith(ListRoute, 200, "[]");

        Assert.Empty(await _client.ListBlueprintSnapshotsAsync("acme", "Shop", Ct));

        Assert.Equal($"GET {ListRoute}?blueprintName=Shop", _service.SingleRequest());
    }

    [Fact]
    public async Task Get_ReadsAPageWithItsAttributesAndAssociations()
    {
        _service.RespondWith($"{ListRoute}/{SnapshotId}", 200, "{" + Head + "," + """
            "isIncomplete":true,"hiddenEntityCount":1,"skip":5,"take":2,"entities":[
              {"ckTypeId":"Demo/A","rtId":"e1","action":"Deleted","wellKnownName":"one","stateBefore":"Archived",
               "createdAt":"2025-01-02T03:04:05Z","hiddenAssociationCount":2,
               "attributes":[{"name":"text","hadValue":true,"isWritten":true,"before":"old","written":"new"},
                             {"name":"password","hadValue":true,"isWithheld":true,"isOmitted":true}],
               "associations":[{"roleId":"System/ParentChild","originCkTypeId":"Demo/A","originRtId":"e1","targetCkTypeId":"Demo/B",
                                "targetRtId":"e2","existedBefore":true,"existsAfter":false}]},
              {"ckTypeId":"Demo/H","rtId":"e3","action":"Changed","isHidden":true}]}
            """);

        var snapshot = await _client.GetBlueprintSnapshotAsync("acme", SnapshotId, 5, 2, Ct);

        Assert.Equal($"GET {ListRoute}/{SnapshotId}?skip=5&take=2", _service.SingleRequest());
        Assert.Equal((SnapshotId, true, 1, 5, 2),
            (snapshot.SnapshotId, snapshot.IsIncomplete, snapshot.HiddenEntityCount, snapshot.Skip, snapshot.Take));
        var entity = snapshot.Entities[0];
        Assert.Equal(("Demo/A", "e1", "Deleted", false, "one", "Archived", 2),
            (entity.CkTypeId, entity.RtId, entity.Action, entity.IsHidden, entity.WellKnownName, entity.StateBefore,
                entity.HiddenAssociationCount));
        Assert.NotNull(entity.CreatedAt);
        Assert.Equal([("text", true, true, false, false, "old", "new"), ("password", true, false, true, true, null, null)],
            entity.Attributes.Select(a => (a.Name, a.HadValue, a.IsWritten, a.IsWithheld, a.IsOmitted, a.Before, a.Written)));
        var association = Assert.Single(entity.Associations);
        Assert.Equal(("System/ParentChild", "Demo/A", "e1", "Demo/B", "e2", true, false),
            (association.RoleId, association.OriginCkTypeId, association.OriginRtId, association.TargetCkTypeId,
                association.TargetRtId, association.ExistedBefore, association.ExistsAfter));
        Assert.True(snapshot.Entities[1].IsHidden);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(405)]
    public async Task AnOlderAssetRepository_IsNamed(int status)
    {
        _service.RespondWith(ListRoute, status, "");
        _service.RespondWith($"{ListRoute}/{SnapshotId}", status, "");

        var list = await Assert.ThrowsAsync<BlueprintSnapshotsUnsupportedException>(() =>
            _client.ListBlueprintSnapshotsAsync("acme", cancellationToken: Ct));
        await Assert.ThrowsAsync<BlueprintSnapshotsUnsupportedException>(() =>
            _client.GetBlueprintSnapshotAsync("acme", SnapshotId, cancellationToken: Ct));

        Assert.Equal((HttpStatusCode)status, list.HttpStatusCode);
        Assert.Contains("Update the platform", list.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnknownSnapshot_AndATokenOfAnotherTenant_KeepTheMessageOfTheService()
    {
        _service.RespondWith($"{ListRoute}/{SnapshotId}", 404, """{"message":"The tenant has no blueprint snapshot with this id."}""");
        _service.RespondWith(ListRoute, 403, """{"message":"Access is denied.","code":"TenantMismatch"}""");

        var unknown = await Assert.ThrowsAsync<ServiceClientResultException>(() =>
            _client.GetBlueprintSnapshotAsync("acme", SnapshotId, cancellationToken: Ct));
        var foreign = await Assert.ThrowsAsync<ServiceClientResultException>(() =>
            _client.ListBlueprintSnapshotsAsync("acme", cancellationToken: Ct));

        Assert.Contains("no blueprint snapshot with this id", unknown.Message, StringComparison.Ordinal);
        Assert.Contains("TenantMismatch", foreign.Message, StringComparison.Ordinal);
    }
}
