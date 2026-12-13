using System.Net;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants.Methods;
using Xunit;

namespace Sdk.ServiceClient.Tests.AssetRepositoryServices.CkModelCatalog;

/// <summary>
///     AB#10950: a CK_MODEL_COMPILE_FAILED refusal of the bot's ImportCk-1 method gives the same
///     <see cref="CkModelCompileFailedException" /> (detail, file name, every finding member) as the REST 400 refusal,
///     so a client prints the same findings either way.
/// </summary>
public class CkModelCompileFailedExceptionTests
{
    private const string Detail =
        "The CK model source in draft.zip does not compile: 2 error(s): [42] types/pump.yaml M/Pump-1.FlowRate: " +
        "undefined; [43] broken. Nothing was imported.";

    // The members of the asset repository's CkModelValidationMessageDto (camelCase), as REST and the bot method send them.
    private const string ErrorsJson =
        "[{\"messageNumber\":42,\"level\":\"Error\",\"file\":\"types/pump.yaml\",\"elementPath\":\"M/Pump-1.FlowRate\"," +
        "\"message\":\"undefined\",\"parameters\":{\"attribute\":\"FlowRate\"}}," +
        "{\"messageNumber\":43,\"level\":\"FatalError\",\"file\":null,\"elementPath\":null,\"message\":\"broken\"," +
        "\"parameters\":{}}]";

    private const string WarningsJson =
        "[{\"messageNumber\":7,\"level\":\"Warning\",\"file\":\"ckModel.yaml\",\"elementPath\":null," +
        "\"message\":\"unused\",\"parameters\":{}}]";

    private const string RestBody =
        "{\"type\":\"https://schemas.meshmakers.cloud/errors/ck-model-compile-failed\",\"status\":400," +
        "\"detail\":\"" + Detail + "\",\"code\":\"CK_MODEL_COMPILE_FAILED\",\"message\":\"" + Detail + "\"," +
        "\"fileName\":\"draft.zip\",\"errors\":" + ErrorsJson + ",\"warnings\":" + WarningsJson + "}";

    private static CkMethodError MethodError(Dictionary<string, string> parameters,
        string code = "CK_MODEL_COMPILE_FAILED") => new(code, "refused", parameters, []);

    [Fact]
    public void FromMethodError_EqualsTheRestRefusal()
    {
        var rest = CkModelCompileFailedException.TryParse(HttpStatusCode.BadRequest, RestBody);

        var method = CkModelCompileFailedException.FromMethodError(MethodError(new Dictionary<string, string>
        {
            ["message"] = Detail, ["details"] = "[42] undefined; [43] broken", ["errors"] = ErrorsJson,
            ["warnings"] = WarningsJson, ["fileName"] = "draft.zip"
        }));

        Assert.NotNull(rest);
        Assert.NotNull(method);
        Assert.Equal(rest.Message, method.Message);
        Assert.Equal(rest.Detail, method.Detail);
        Assert.Equal("draft.zip", rest.FileName);
        Assert.Equal(rest.FileName, method.FileName);
        Assert.Equal(2, rest.Errors.Count);
        Assert.Equivalent(rest.Errors, method.Errors, strict: true);
        Assert.Single(rest.Warnings);
        Assert.Equivalent(rest.Warnings, method.Warnings, strict: true);
        Assert.Equal("FlowRate", method.Errors[0].Parameters["attribute"]);
    }

    [Fact]
    public void TryParse_KeepsTheBodyForProblemReaders()
    {
        var rest = CkModelCompileFailedException.TryParse(HttpStatusCode.BadRequest, RestBody);

        Assert.NotNull(rest);
        Assert.Equal(RestBody, rest.ResponseContent);
        Assert.Equal(HttpStatusCode.BadRequest, rest.HttpStatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Conflict, RestBody)]
    [InlineData(HttpStatusCode.BadRequest, "{\"code\":\"CK_IMPORT_INVALID\"}")]
    [InlineData(HttpStatusCode.BadRequest, "not json")]
    [InlineData(HttpStatusCode.BadRequest, "")]
    public void TryParse_OfAnotherAnswer_IsNull(HttpStatusCode status, string body)
    {
        Assert.Null(CkModelCompileFailedException.TryParse(status, body));
    }

    [Fact]
    public void FromMethodError_OfAnOlderBotService_WithoutStructuredFindings_IsNull()
    {
        Assert.Null(CkModelCompileFailedException.FromMethodError(MethodError(new Dictionary<string, string>
        {
            ["message"] = Detail, ["details"] = "[42] undefined; [43] broken"
        })));
    }

    [Fact]
    public void FromMethodError_OfAnotherCode_IsNull()
    {
        Assert.Null(CkModelCompileFailedException.FromMethodError(MethodError(
            new Dictionary<string, string> { ["errors"] = ErrorsJson }, "CK_IMPORT_INVALID")));
    }
}
