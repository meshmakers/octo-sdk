using System.Text.Json;
using System.Text.Json.Serialization;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;

namespace Sdk.ServiceClient.Tests.AssetRepositoryServices.CkModelCatalog;

/// <summary>
/// AB#6674: the LibraryStatus item carries <c>resolveFailedReason</c> (camelCase on the wire); a response of an asset
/// repository that predates the field still deserializes, the reason is simply null.
/// </summary>
public class CkModelLibraryStatusItemDtoTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Deserialize_ReadsTheReason_AndAnOldResponseWithoutItIsNull()
    {
        var withReason = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>(
            """{"name":"Dep","modelState":"ResolveFailed","resolveFailedReason":"Unmet dependency: Base-[1.0,2.0) (floor 1.1.0): installed Base-1.0.0"}""",
            Web)!;
        var old = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>(
            """{"name":"Dep","modelState":"ResolveFailed"}""", Web)!;

        Assert.Equal("Unmet dependency: Base-[1.0,2.0) (floor 1.1.0): installed Base-1.0.0", withReason.ResolveFailedReason);
        Assert.Null(old.ResolveFailedReason);
    }

    /// <summary>
    /// AB#6868: blockers, <c>isBlocked</c> and <c>isRangeRetaining</c> are optional members - a response of an asset
    /// repository that predates them deserializes with the neutral defaults.
    /// </summary>
    [Fact]
    public void Deserialize_ReadsBlockers_AndAnOldResponseWithoutThemIsNotBlocked()
    {
        var blocked = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>(
            """{"name":"Basic","hasUpdate":true,"needsAction":false,"isBlocked":true,"isRangeRetaining":false,"blockers":[{"dependent":"EnergyCommunity.Registration-2.8.0","update":"Basic-2.5.0","kind":"ExactPin","subject":"Basic-2.4.0","code":"CK_UPGRADE_EXACT_PIN","message":"exact pin Basic-2.4.0","dependentIsInUpdateSet":false,"suggestedDependentUpdate":"EnergyCommunity.Registration-2.10.0","resolveHint":"update EnergyCommunity.Registration to 2.10.0 first"}]}""",
            Web)!;
        var old = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>(
            """{"name":"Basic","hasUpdate":true,"needsAction":true}""", Web)!;

        Assert.True(blocked.IsBlocked);
        var blocker = Assert.Single(blocked.Blockers);
        Assert.Equal("EnergyCommunity.Registration-2.8.0", blocker.Dependent);
        Assert.Equal("ExactPin", blocker.Kind);
        Assert.Equal("CK_UPGRADE_EXACT_PIN", blocker.Code);
        Assert.Equal("update EnergyCommunity.Registration to 2.10.0 first", blocker.ResolveHint);
        Assert.False(old.IsBlocked);
        Assert.Empty(old.Blockers);
        Assert.False(old.IsRangeRetaining);
        Assert.True(old.NeedsAction);
    }

    /// <summary>AB#5373: an MCP server leaves out nulls; a missing counter must not read as "none".</summary>
    [Fact]
    public void Serialize_WritesAnUnknownIndexCountAsNull_AlsoWhenNullsAreLeftOut()
    {
        var options = new JsonSerializerOptions(Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        var json = JsonSerializer.SerializeToElement(new CkModelLibraryStatusItemDto { Name = "Basic" }, options);

        Assert.Equal(JsonValueKind.Null, json.GetProperty("failedIndexCount").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("missingIndexCount").ValueKind);
        Assert.False(json.TryGetProperty("resolveFailedReason", out _));
    }

    [Fact]
    public void Deserialize_ReadsTheIndexCounts_AndAnOldResponseOrAnUnknownCountIsNull_NotZero()
    {
        var known = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>(
            """{"name":"Basic","failedIndexCount":2,"missingIndexCount":0}""", Web)!;
        var unknown = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>(
            """{"name":"Basic","failedIndexCount":null,"missingIndexCount":null}""", Web)!;
        var old = JsonSerializer.Deserialize<CkModelLibraryStatusItemDto>("""{"name":"Basic"}""", Web)!;

        Assert.Equal(2, known.FailedIndexCount);
        Assert.Equal(0, known.MissingIndexCount);
        Assert.All([unknown, old], item =>
        {
            Assert.Null(item.FailedIndexCount);
            Assert.Null(item.MissingIndexCount);
        });
    }

    [Fact]
    public void Deserialize_UpgradeCheckResponse_ReadsBlockers_AndAnOldResponseIsNotBlocked()
    {
        var blocked = JsonSerializer.Deserialize<UpgradeCheckResponseDto>(
            """{"modelName":"Basic","targetVersion":"2.5.0","hasBreakingChanges":false,"isBlocked":true,"blockers":[{"dependent":"A-1.0.0","update":"Basic-2.5.0","kind":"ExactPin","subject":"Basic-2.4.0","code":"CK_UPGRADE_EXACT_PIN","message":"m"}]}""",
            Web)!;
        var old = JsonSerializer.Deserialize<UpgradeCheckResponseDto>(
            """{"modelName":"Basic","targetVersion":"2.5.0","hasBreakingChanges":false}""", Web)!;

        Assert.True(blocked.IsBlocked);
        Assert.Single(blocked.Blockers);
        Assert.False(old.IsBlocked);
        Assert.Empty(old.Blockers);
    }
}
