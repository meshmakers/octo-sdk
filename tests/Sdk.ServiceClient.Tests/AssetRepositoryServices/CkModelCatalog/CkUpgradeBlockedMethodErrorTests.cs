using System.Net;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants.Methods;
using Xunit;

namespace Sdk.ServiceClient.Tests.AssetRepositoryServices.CkModelCatalog;

/// <summary>
///     AB#10950: a CK_UPGRADE_BLOCKED refusal of the bot's import methods gives the same
///     <see cref="CkUpgradeBlockedException" /> (detail, update set, every blocker member) as the REST 409 refusal, so a
///     client prints the same blocker list either way.
/// </summary>
public class CkUpgradeBlockedMethodErrorTests
{
    private const string Detail = "Importing Basic-3.0.0 would break 2 installed model(s). Nothing was imported.";

    // The members of the asset repository's CkUpgradeBlockerDto (camelCase), as REST and the bot method send them.
    private const string BlockersJson =
        "[{\"dependent\":\"Energy-1.0.0\",\"update\":\"Basic-3.0.0\",\"kind\":\"DependencyPin\"," +
        "\"subject\":\"Basic-[2.0,3.0)\",\"code\":\"CK_PIN_UNSATISFIED\",\"message\":\"pins Basic 2\"," +
        "\"dependentIsInUpdateSet\":false,\"suggestedDependentUpdate\":\"Energy-2.0.0\"," +
        "\"resolveHint\":\"Import Energy-2.0.0 in the same set.\"}," +
        "{\"dependent\":\"Basic.Ext-1.0.0\",\"update\":\"Basic-3.0.0\",\"kind\":\"ElementReference\"," +
        "\"subject\":\"Basic/Asset-1\",\"code\":\"CK_ELEMENT_REMOVED\",\"message\":\"removed\"," +
        "\"dependentIsInUpdateSet\":true,\"suggestedDependentUpdate\":null,\"resolveHint\":null}]";

    private const string UpdateSetJson = "[\"Basic-3.0.0\"]";

    private static CkMethodError MethodError(Dictionary<string, string> parameters, string code = "CK_UPGRADE_BLOCKED") =>
        new(code, "refused", parameters, []);

    [Fact]
    public void FromMethodError_EqualsTheRestRefusal()
    {
        var rest = CkUpgradeBlockedException.TryParse(HttpStatusCode.Conflict,
            "{\"code\":\"CK_UPGRADE_BLOCKED\",\"detail\":\"" + Detail + "\",\"updateSet\":" + UpdateSetJson +
            ",\"blockers\":" + BlockersJson + "}");

        var method = CkUpgradeBlockedException.FromMethodError(MethodError(new Dictionary<string, string>
        {
            ["message"] = Detail, ["details"] = "short texts", ["updateSet"] = UpdateSetJson, ["blockers"] = BlockersJson
        }));

        Assert.NotNull(rest);
        Assert.NotNull(method);
        Assert.Equal(rest.Message, method.Message);
        Assert.Equal(rest.Detail, method.Detail);
        Assert.Equal(rest.UpdateSet, method.UpdateSet);
        Assert.Equal(rest.Blockers.Count, method.Blockers.Count);
        for (var i = 0; i < rest.Blockers.Count; i++)
        {
            Assert.Equivalent(rest.Blockers[i], method.Blockers[i], strict: true);
        }
    }

    [Fact]
    public void FromMethodError_OfAnOlderBotService_WithoutStructuredBlockers_IsNull()
    {
        Assert.Null(CkUpgradeBlockedException.FromMethodError(MethodError(new Dictionary<string, string>
        {
            ["message"] = Detail, ["details"] = "Energy-1.0.0 [DependencyPin Basic-[2.0,3.0)] by Basic-3.0.0"
        })));
    }

    [Fact]
    public void FromMethodError_OfAnotherCode_IsNull()
    {
        Assert.Null(CkUpgradeBlockedException.FromMethodError(MethodError(
            new Dictionary<string, string> { ["blockers"] = BlockersJson }, "CK_IMPORT_INVALID")));
    }

    [Fact]
    public void FromMethodError_WithUnreadableBlockers_IsNull()
    {
        Assert.Null(CkUpgradeBlockedException.FromMethodError(MethodError(
            new Dictionary<string, string> { ["blockers"] = "not json" })));
    }
}
