using System.Reflection;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants.Methods;

namespace Sdk.SourceGeneration.Tests;

/// <summary>
///     AB#10950: the typed clients of the asynchronous import methods of <c>System.Bot/TenantRepository</c> (System.Bot
///     3.10.0) - <c>ImportCk-1</c>, <c>ImportFromCatalog-1</c>, <c>ImportRt-1</c>. A consumer (octo-cli, octo-mcp-service)
///     generates them from its <c>construction-kits.yaml</c>; each call returns a <see cref="CkOperationHandle{T}" /> that
///     <see cref="CkOperationsClient" /> waits for through <c>runtime.operations</c>, as Dump-1 does
///     (<see cref="AsyncMethodClientTests" /> covers the wait itself).
/// </summary>
public class ImportMethodClientTests : IClassFixture<MethodClientRuntimeTests.LoopbackGraphQlService>
{
    private const string Ns = "Consumer.DataTransferObjects.System.Bot.v3";
    private const string ClientType = $"{Ns}.RtTenantRepositoryMethodClient";

    private static readonly Lazy<SortedDictionary<string, string>> Sources =
        new(() => GeneratorFixtures.Emit(GeneratorFixtures.SystemBot310, "Consumer"));

    private static readonly Lazy<Assembly> Generated = new(() => GeneratorFixtures.CompileAndLoad(Sources.Value.Values));

    private readonly MethodClientRuntimeTests.LoopbackGraphQlService _service;

    public ImportMethodClientTests(MethodClientRuntimeTests.LoopbackGraphQlService service)
    {
        _service = service;
        _service.Reset();
    }

    public static TheoryData<string, string[], string> Methods => new()
    {
        { "ImportCkAsync", ["tusFileId", "fileName", "forceBreakingUpdate", "idempotencyKey"], "RtCkImportResultRecordDto" },
        {
            "ImportFromCatalogAsync", ["catalogName", "modelIds", "forceBreakingUpdate", "idempotencyKey"],
            "RtCkImportResultRecordDto"
        },
        { "ImportRtAsync", ["tusFileId", "importStrategy", "idempotencyKey"], "RtRtImportResultRecordDto" }
    };

    [Theory]
    [MemberData(nameof(Methods))]
    public void ImportClient_ReturnsAnOperationHandleWithTheTypedResult(string method, string[] parameters,
        string resultType)
    {
        var info = Client().GetMethod(method)!;

        Assert.Equal(parameters, info.GetParameters().Select(p => p.Name));
        var expected = typeof(Task<>).MakeGenericType(typeof(CkMethodResult<>).MakeGenericType(
            typeof(CkOperationHandle<>).MakeGenericType(Generated.Value.GetType($"{Ns}.{resultType}")!)));
        Assert.Equal(expected, info.ReturnType);
    }

    [Fact]
    public void ImportParameters_HaveTheTypesOfTheModel()
    {
        var ck = Client().GetMethod("ImportCkAsync")!.GetParameters();
        Assert.Equal(typeof(string), ck[0].ParameterType);
        Assert.False(ck[0].IsOptional);
        Assert.True(ck[1].IsOptional);
        Assert.Equal(typeof(bool?), ck[2].ParameterType);
        Assert.True(ck[2].IsOptional);

        var catalog = Client().GetMethod("ImportFromCatalogAsync")!.GetParameters();
        Assert.Equal(typeof(IReadOnlyList<string>), catalog[1].ParameterType);
        Assert.False(catalog[1].IsOptional);

        var rt = Client().GetMethod("ImportRtAsync")!.GetParameters();
        Assert.True(Nullable.GetUnderlyingType(rt[1].ParameterType)?.IsEnum);
        Assert.True(rt[1].IsOptional);
    }

    [Theory]
    [InlineData("ImportCkErrors", new[]
    {
        "UPLOAD_NOT_FOUND", "CK_MODEL_COMPILE_FAILED", "CK_SERVICE_MANAGED_MODEL", "CK_UPGRADE_BLOCKED",
        "CK_IMPORT_INVALID", "CK_IMPORT_FAILED", "CK_IMPORT_INTERRUPTED"
    })]
    [InlineData("ImportFromCatalogErrors", new[]
    {
        "CK_SERVICE_MANAGED_MODEL", "CK_SYSTEM_INCOMPATIBLE", "CK_UPGRADE_BLOCKED", "CK_CATALOG_MODEL_NOT_FOUND",
        "CK_IMPORT_INVALID", "CK_IMPORT_FAILED", "CK_IMPORT_INTERRUPTED"
    })]
    [InlineData("ImportRtErrors", new[]
        { "UPLOAD_NOT_FOUND", "CALLER_IDENTITY_REQUIRED", "RT_IMPORT_FAILED", "RT_IMPORT_INTERRUPTED" })]
    public void DeclaredErrors_AreTheErrorsOfTheModel(string errorsClass, string[] codes)
    {
        var fields = Generated.Value.GetType($"{ClientType}+{errorsClass}")!.GetFields()
            .Select(f => (string)f.GetValue(null)!);

        Assert.Equal(codes.Order(StringComparer.Ordinal), fields.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("ImportCkDocument", "importCk")]
    [InlineData("ImportFromCatalogDocument", "importFromCatalog")]
    [InlineData("ImportRtDocument", "importRt")]
    public void Document_SelectsTheOperationHandle_NotTheResult(string constant, string field)
    {
        var document = (string)Client().GetField(constant)!.GetValue(null)!;

        Assert.Contains($"{field}(input: $input, idempotencyKey: $idempotencyKey)", document, StringComparison.Ordinal);
        Assert.Contains("{ invocationId operation { operationId acceptedAtUtc retryAfterSeconds expiresAtUtc } }",
            document, StringComparison.Ordinal);
        Assert.DoesNotContain("jobId", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImportFromCatalog_SendsTheModelList_AndReturnsTheHandle()
    {
        _service.Respond(200, Accepted("importFromCatalog"));

        var handle = await StartAsync("ImportFromCatalogAsync",
            ["meshmakers", (IReadOnlyList<string>)["Basic-[2.0,3.0)", "Energy-[1.0,2.0)"], true, null]);

        Assert.Equal("op-1", handle.OperationId);
        Assert.Equal("System.Bot/TenantRepository.ImportFromCatalog-1", handle.MethodId);
        Assert.Contains("CK_CATALOG_MODEL_NOT_FOUND", handle.DeclaredErrorCodes);
        var body = Assert.Single(_service.Bodies);
        Assert.Contains(
            "\"input\":{\"catalogName\":\"meshmakers\",\"modelIds\":[\"Basic-[2.0,3.0)\",\"Energy-[1.0,2.0)\"],\"forceBreakingUpdate\":true}",
            body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImportCk_OmitsTheOptionalParameters_AndReturnsTheHandle()
    {
        _service.Respond(200, Accepted("importCk"));

        var handle = await StartAsync("ImportCkAsync", ["tus-1", null, null, null]);

        Assert.Equal("System.Bot/TenantRepository.ImportCk-1", handle.MethodId);
        var body = Assert.Single(_service.Bodies);
        Assert.Contains("\"input\":{\"tusFileId\":\"tus-1\"}", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImportRt_SendsTheStrategy_AndADeclaredErrorAtAcceptIsAResult()
    {
        _service.Respond(200, """
            {"errors":[{"message":"The CK method call failed: CALLER_IDENTITY_REQUIRED","extensions":{"code":"CALLER_IDENTITY_REQUIRED"}}],
             "data":{"runtime":{"systemBotTenantRepositorys":{"importRt":null}}}}
            """);
        var strategyType = Nullable.GetUnderlyingType(Client().GetMethod("ImportRtAsync")!.GetParameters()[1].ParameterType)!;
        var upsert = Enum.GetValues(strategyType).Cast<object>().Single(v => v.ToString()!.Contains("Upsert",
            StringComparison.OrdinalIgnoreCase));

        var result = await InvokeAsync("ImportRtAsync", ["tus-2", upsert, null]);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsError("CALLER_IDENTITY_REQUIRED"));
        var body = Assert.Single(_service.Bodies);
        Assert.Contains("\"tusFileId\":\"tus-2\"", body, StringComparison.Ordinal);
        Assert.Contains("\"importStrategy\":\"UPSERT\"", body, StringComparison.Ordinal);
    }

    private static Type Client() => Generated.Value.GetType(ClientType)!;

    private static string Accepted(string field) =>
        "{\"data\":{\"runtime\":{\"systemBotTenantRepositorys\":{\"" + field +
        "\":{\"invocationId\":\"i-1\",\"operation\":{\"operationId\":\"op-1\",\"acceptedAtUtc\":\"2026-12-13T10:00:00Z\",\"retryAfterSeconds\":5,\"expiresAtUtc\":null}}}}}}";

    private async Task<CkMethodResult> InvokeAsync(string method, object?[] arguments)
    {
        var client = Activator.CreateInstance(Client(), RealTenantClient())!;
        var task = (Task)Client().GetMethod(method)!.Invoke(client, arguments)!;
        await task;
        return (CkMethodResult)task.GetType().GetProperty("Result")!.GetValue(task)!;
    }

    private async Task<CkOperationHandle> StartAsync(string method, object?[] arguments)
    {
        var result = await InvokeAsync(method, arguments);
        Assert.True(result.IsSuccess);
        return (CkOperationHandle)result.GetType().GetProperty("Value")!.GetValue(result)!;
    }

    private ITenantClient RealTenantClient()
    {
        var token = FakeItEasy.A.Fake<ITenantClientAccessToken>();
        FakeItEasy.A.CallTo(() => token.AccessToken).Returns(null);
        return new TenantClient(new TenantClientOptions { EndpointUri = _service.BaseUrl, TenantId = "acme" }, token);
    }
}
