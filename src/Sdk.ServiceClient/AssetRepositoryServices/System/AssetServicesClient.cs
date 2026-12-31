using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Meshmakers.Common.Shared;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.ConstructionKit.Contracts;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Blueprints;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Files;
using Meshmakers.Octo.Sdk.ServiceClient.Authentication;
using Microsoft.Extensions.Options;
using RestSharp;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.System;

/// <summary>
///     Implementation of the client proxy for asset services on system level.
/// </summary>
public class AssetServicesClient : ServiceClient, IAssetServicesClient
{
    private readonly Lazy<FilesClient> _files;
    private readonly ITenantTokenProvider? _tenantTokenProvider;

    /// <summary>
    ///     Constructor.
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="assetAccessToken">The access token management object</param>
    public AssetServicesClient(IOptions<AssetServiceClientOptions> serviceClientOptions,
        IAssetServiceClientAccessToken assetAccessToken)
        : this(serviceClientOptions.Value, assetAccessToken)
    {
    }

    /// <summary>
    ///     Constructor.
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="assetAccessToken">The access token management object</param>
    public AssetServicesClient(AssetServiceClientOptions serviceClientOptions,
        IAssetServiceClientAccessToken assetAccessToken)
        : this(serviceClientOptions, assetAccessToken, null)
    {
    }

    /// <summary>
    ///     Constructor with a provider that exchanges the token for a tenant other than the one it was issued for.
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="assetAccessToken">The access token management object</param>
    /// <param name="tenantTokenProvider">
    ///     Exchanges the access token for a token of the addressed tenant (AB#6836). Without it, a call that
    ///     addresses another tenant than the token was issued for fails instead of sending the token.
    /// </param>
    public AssetServicesClient(IOptions<AssetServiceClientOptions> serviceClientOptions,
        IAssetServiceClientAccessToken assetAccessToken, ITenantTokenProvider? tenantTokenProvider)
        : this(serviceClientOptions.Value, assetAccessToken, tenantTokenProvider)
    {
    }

    /// <summary>
    ///     Constructor with a provider that exchanges the token for a tenant other than the one it was issued for.
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="assetAccessToken">The access token management object</param>
    /// <param name="tenantTokenProvider">See the constructor with <see cref="IOptions{TOptions}" />.</param>
    public AssetServicesClient(AssetServiceClientOptions serviceClientOptions,
        IAssetServiceClientAccessToken assetAccessToken, ITenantTokenProvider? tenantTokenProvider)
        : base(serviceClientOptions, assetAccessToken)
    {
        _tenantTokenProvider = tenantTokenProvider;
        _files = new Lazy<FilesClient>(() => new FilesClient(serviceClientOptions, assetAccessToken),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <inheritdoc />
    public IFilesClient Files => _files.Value;

    /// <inheritdoc />
    public async Task<JobDto> GetImportJobStatusAsync(string id)
    {
        ArgumentValidation.ValidateString(nameof(id), id);

        var request = new RestRequest("jobs");
        request.AddQueryParameter("id", id);

        var response = await Client.ExecuteAsync<JobDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    public Task<string> ImportCkModelAsync(string tenantId, string ckModelFilePath) =>
        ImportCkModelAsync(tenantId, ckModelFilePath, false);

    /// <inheritdoc />
    public async Task<string> ImportCkModelAsync(string tenantId, string ckModelFilePath, bool forceBreakingUpdate)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateExistingFile(nameof(ckModelFilePath), ckModelFilePath);

        var request = new RestRequest("models/ImportCk", Method.Post);
        AddCkModelFile(request, ckModelFilePath);

        if (forceBreakingUpdate)
        {
            // AB#6966: a form member next to the file; a service that predates the guard ignores it.
            request.AddParameter("forceBreakingUpdate", "true");
        }

        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var response = await tenantClient.ExecuteAsync<TransferModelResponseDto>(request);
        ThrowIfUpgradeBlocked(response);
        // AB#10950: 400 CK_MODEL_COMPILE_FAILED of a source draft carries every finding.
        var compileFailed = CkModelCompileFailedException.TryParse(response.StatusCode, response.Content);
        if (compileFailed != null)
        {
            throw compileFailed;
        }

        ValidateTenantResponse(response, tenantId);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data.JobId;
    }

    /// <inheritdoc />
    public async Task<string> ImportRtModelAsync(string tenantId, ImportStrategyDto importStrategy, string rtModelFilePath)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateExistingFile(nameof(rtModelFilePath), rtModelFilePath);

        var request = new RestRequest("models/ImportRt", Method.Post);
        request.AddQueryParameter("importStrategy", importStrategy);

        if (Path.GetExtension(rtModelFilePath).ToLower() == ".zip")
        {
            request.AddFile("file", rtModelFilePath, MimeTypes.MimeTypeZip);
        }
        else if (Path.GetExtension(rtModelFilePath).ToLower() == ".yaml")
        {
            request.AddFile("file", rtModelFilePath, MimeTypes.MimeTypeYaml);
        }
        else if (Path.GetExtension(rtModelFilePath).ToLower() == ".json")
        {
            request.AddFile("file", rtModelFilePath, MimeTypes.MimeTypeJson);
        }
        else
        {
            throw new ServiceClientException($"'{rtModelFilePath}' is not a supported file.");
        }

        var response = await Client.ExecuteAsync<TransferModelResponseDto>(request);
        ValidateResponse(response);
        
        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data.JobId;
    }

    /// <inheritdoc />
    public async Task<string> ExportRtModelByQueryAsync(string tenantId, OctoObjectId queryId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        var request = new RestRequest("models/ExportRtByQuery", Method.Post);
        request.AddJsonBody(new ExportModelRequestByQueryDto { QueryId = queryId });

        var response = await Client.ExecuteAsync<TransferModelResponseDto>(request);
        ValidateResponse(response);
        
        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data.JobId;
    }
    
    /// <inheritdoc />
    public async Task<string> ExportRtModelByDeepGraphAsync(string tenantId, IEnumerable<OctoObjectId> originRtIds,
        RtCkId<CkTypeId> originCkTypeId, IEnumerable<DeepGraphFollowSpecDto>? followSpecs = null)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        var request = new RestRequest("models/ExportRtByDeepGraph", Method.Post);
        request.AddJsonBody(new ExportModelRequestByDeepGraphDto(originCkTypeId, originRtIds)
        {
            FollowSpecs = followSpecs
        });

        var response = await Client.ExecuteAsync<TransferModelResponseDto>(request);
        ValidateResponse(response);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data.JobId;
    }

    /// <inheritdoc />
    public async Task CleanTenantAsync(string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants/clear", Method.Put);
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task UpdateSystemCkModelOfTenant(string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants/update", Method.Put);
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task ClearTenantCacheAsync(string childTenantId)
    {
        var request = new RestRequest("tenants/clearCache", Method.Put);
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> RecomputeTenantDisplayNamesAsync(string childTenantId,
        string? ckTypeId = null)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants/recomputeDisplayNames", Method.Put);
        request.AddQueryParameter("childTenantId", childTenantId);
        if (!string.IsNullOrWhiteSpace(ckTypeId))
        {
            request.AddQueryParameter("ckTypeId", ckTypeId);
        }

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrEmpty(response.Content))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(response.Content) ?? [];
    }

    /// <inheritdoc />
    public async Task<IEnumerable<TenantDto>> GetTenantDescendantsAsync()
    {
        var request = new RestRequest("tenants/descendants");

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrEmpty(response.Content))
        {
            return [];
        }

        // Mirror GetTenantsAsync: tolerate both the plain array the endpoint returns
        // today and a paged wrapper ({list:[...]}) — a wrapper deserialized as an
        // array would silently read as empty, which is exactly the "skipped
        // sub-tenants" failure mode this API exists to close.
        var content = response.Content!;
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        var json = root.ValueKind == JsonValueKind.Array
            ? content
            : root.GetProperty("list").GetRawText();

        return JsonSerializer.Deserialize<List<TenantDto>>(json, options) ?? [];
    }

    /// <inheritdoc />
    public async Task<IEnumerable<TenantDto>> GetTenantsAsync()
    {
        return await GetTenantListAsync("tenants");
    }

    /// <inheritdoc />
    public async Task<IEnumerable<TenantDto>> GetAllTenantsAsync()
    {
        // System-tenant-only registry enumeration (AB#5151): "tenants" returns direct children
        // only since AB#5025, so installation-wide tooling reads the full registry here.
        return await GetTenantListAsync("tenants/all");
    }

    private async Task<IEnumerable<TenantDto>> GetTenantListAsync(string resource)
    {
        var request = new RestRequest(resource);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrEmpty(response.Content))
        {
            return [];
        }

        var content = response.Content!;
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        // Handle both paged result format ({list:[...]}) and plain array format ([...])
        var json = root.ValueKind == JsonValueKind.Array
            ? content
            : root.GetProperty("list").GetRawText();

        return JsonSerializer.Deserialize<List<TenantDto>>(json, options) ?? [];
    }

    /// <inheritdoc />
    public Task CreateTenantAsync(string childTenantId, string? databaseName)
    {
        return CreateTenantAsync(childTenantId, databaseName, false);
    }

    /// <inheritdoc />
    public Task CreateTenantAsync(string childTenantId, string? databaseName, bool scratch)
    {
        return CreateTenantAsync(childTenantId, databaseName, scratch, null);
    }

    /// <inheritdoc />
    public async Task CreateTenantAsync(string childTenantId, string? databaseName, bool scratch, string? blueprintId)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants", Method.Post);
        request.AddQueryParameter("childTenantId", childTenantId);
        if (!string.IsNullOrWhiteSpace(databaseName))
        {
            // AB#8797: without a name the service derives it (tenant id, with the instance's tenant-database prefix).
            request.AddQueryParameter("databaseName", databaseName);
        }
        if (scratch)
        {
            // Only sent when set: a service that predates the flag must not see an unknown parameter for the
            // unchanged call.
            request.AddQueryParameter("scratch", "true");
        }
        if (!string.IsNullOrWhiteSpace(blueprintId))
        {
            // AB#9577: the service applies the blueprint in the create transaction. Only sent when set, so the call
            // without a blueprint stays byte-identical.
            request.AddQueryParameter("blueprintId", blueprintId.Trim());
        }

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task AttachTenantAsync(string childTenantId, string databaseName)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);
        ArgumentValidation.ValidateString(nameof(databaseName), databaseName);

        var request = new RestRequest("tenants/attach", Method.Post);
        request.AddQueryParameter("childTenantId", childTenantId);
        request.AddQueryParameter("databaseName", databaseName);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task DetachTenantAsync(string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants/detach", Method.Post);
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<TenantMoveResultDto> MoveTenantAsync(string tenantId, string newParentTenantId,
        bool dryRun = false)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(newParentTenantId), newParentTenantId);

        var request = new RestRequest("tenants/move", Method.Post);
        request.AddQueryParameter("childTenantId", tenantId);
        request.AddQueryParameter("newParentTenantId", newParentTenantId);
        request.AddQueryParameter("dryRun", dryRun ? "true" : "false");

        var response = await Client.ExecutePostAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrEmpty(response.Content))
        {
            throw new InvalidOperationException("The tenant move response carried no body.");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<TenantMoveResultDto>(response.Content, options)
               ?? throw new InvalidOperationException("The tenant move response carried no body.");
    }

    /// <inheritdoc />
    public Task DeleteTenantAsync(string childTenantId) => DeleteTenantAsync(childTenantId, false);

    /// <inheritdoc />
    public async Task DeleteTenantAsync(string childTenantId, bool overrideForeignOwnership)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants", Method.Delete);
        request.AddQueryParameter("childTenantId", childTenantId);
        if (overrideForeignOwnership)
        {
            // Only the deliberate override is sent; a plain delete sends the request unchanged.
            request.AddQueryParameter("overrideForeignOwnership", "true");
        }

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<TenantLifecycleDto?> GetTenantLifecycleAsync(string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants/lifecycle");
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        ValidateResponse(response);
        return DeserializeTenantLifecycle(response.Content);
    }

    /// <inheritdoc />
    public async Task<TenantLifecycleDto?> ReRunTenantSetupAsync(string childTenantId)
    {
        ArgumentValidation.ValidateString(nameof(childTenantId), childTenantId);

        var request = new RestRequest("tenants/rerunSetup", Method.Post);
        request.AddQueryParameter("childTenantId", childTenantId);

        var response = await Client.ExecuteAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        ValidateResponse(response);
        return DeserializeTenantLifecycle(response.Content);
    }

    private static TenantLifecycleDto? DeserializeTenantLifecycle(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return null;
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<TenantLifecycleDto>(content!, options);
    }

    /// <inheritdoc />
    public async Task<TenantFeaturesStatusDto> GetTenantFeaturesStatusAsync()
    {
        var request = new RestRequest("features/status");

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrWhiteSpace(response.Content))
        {
            throw new InvalidOperationException("The features status response carried no body.");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<TenantFeaturesStatusDto>(response.Content!, options)
               ?? throw new InvalidOperationException("The features status response carried no body.");
    }

    /// <inheritdoc />
    public async Task<TenantRegistryReconcileReportDto> ReconcileTenantRegistryAsync(bool apply = false)
    {
        using var systemClient = CreateSystemScopeClient();
        var request = new RestRequest("tenants/reconcile-registry", Method.Post);
        request.AddQueryParameter("apply", apply ? "true" : "false");

        var response = await systemClient.ExecuteAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrEmpty(response.Content))
        {
            throw new InvalidOperationException("The registry reconcile response carried no body.");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<TenantRegistryReconcileReportDto>(response.Content, options)
               ?? throw new InvalidOperationException("The registry reconcile response carried no body.");
    }

    /// <inheritdoc />
    public async Task<TenantOwnershipReviewReportDto> ReviewTenantOwnershipAsync(bool stamp = false)
    {
        using var systemClient = CreateSystemScopeClient();
        var request = new RestRequest("tenants/review-ownership", Method.Post);
        request.AddQueryParameter("stamp", stamp ? "true" : "false");

        var response = await systemClient.ExecuteAsync(request);
        ValidateResponse(response);

        if (string.IsNullOrEmpty(response.Content))
        {
            throw new InvalidOperationException("The ownership review response carried no body.");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<TenantOwnershipReviewReportDto>(response.Content, options)
               ?? throw new InvalidOperationException("The ownership review response carried no body.");
    }

    /// <inheritdoc />
    public async Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel)
    {
        using var systemClient = CreateSystemScopeClient();
        var request = new RestRequest("diagnostics/reconfigureLogLevel", Method.Post);
        request.AddQueryParameter("loggerName", loggerName);
        request.AddQueryParameter("minLogLevel", minLogLevel);
        request.AddQueryParameter("maxLogLevel", maxLogLevel);

        var response = await systemClient.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    protected override Uri BuildServiceUri()
    {
        if (string.IsNullOrWhiteSpace(Options.EndpointUri))
        {
            throw new ServiceConfigurationMissingException("Asset Repo Services URI is missing.");
        }

        var assetOptions = (AssetServiceClientOptions)Options;
        if (string.IsNullOrWhiteSpace(assetOptions.TenantId))
        {
            throw new ServiceConfigurationMissingException("Asset Repo Services tenant ID is missing.");
        }

        return new Uri(Options.EndpointUri).Append(assetOptions.TenantId!).Append("v1");
    }

    private RestClient CreateSystemScopeClient()
    {
        var systemUri = new Uri(Options.EndpointUri!).Append("system").Append("v1");
        var systemOptions = new RestClientOptions(systemUri);
        var systemClient = new RestClient(systemOptions);
        if (!string.IsNullOrWhiteSpace(AccessToken.AccessToken))
        {
            systemClient.AddDefaultHeader("Authorization", $"Bearer {AccessToken.AccessToken}");
        }

        return systemClient;
    }

    /// <summary>
    ///     The single place that builds a client for the routes of a tenant that is addressed by name
    ///     (AB#6836). A token is only attached when it was issued for that tenant: a token of another
    ///     tenant is exchanged (cached per tenant) or, without an exchange, refused. It is never sent
    ///     as a fallback.
    /// </summary>
    private async Task<RestClient> CreateTenantScopeClientAsync(string tenantId)
    {
        var accessToken = await ResolveTenantAccessTokenAsync(tenantId);

        var tenantUri = new Uri(Options.EndpointUri!).Append(tenantId).Append("v1");
        var tenantOptions = new RestClientOptions(tenantUri);
        var tenantClient = new RestClient(tenantOptions);
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            tenantClient.AddDefaultHeader("Authorization", $"Bearer {accessToken}");
        }

        return tenantClient;
    }

    /// <summary>
    ///     The token that may be sent to the routes of <paramref name="tenantId" /> (AB#6836): the client's token when
    ///     it was issued for that tenant, otherwise the exchanged one. The single decision shared by the REST routes
    ///     (<see cref="CreateTenantScopeClientAsync" />) and the GraphQL route (<see cref="SendGraphQlAsync" />).
    /// </summary>
    private async Task<string?> ResolveTenantAccessTokenAsync(string tenantId)
    {
        var accessToken = AccessToken.AccessToken;
        if (!string.IsNullOrWhiteSpace(accessToken) && AccessTokenInspector.IsIssuedForOtherTenant(accessToken, tenantId))
        {
            if (_tenantTokenProvider == null)
            {
                throw new TenantTokenMismatchException(tenantId);
            }

            accessToken = await _tenantTokenProvider.GetAccessTokenAsync(tenantId, accessToken);
        }

        return accessToken;
    }

    /// <inheritdoc />
    public async Task<GraphQlRawResponse> SendGraphQlAsync(string tenantId, string query, string? variablesJson = null,
        string? operationName = null, CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(query), query);

        var body = new JsonObject { ["query"] = query };
        if (!string.IsNullOrWhiteSpace(variablesJson))
        {
            JsonNode? variables;
            try
            {
                variables = JsonNode.Parse(variablesJson);
            }
            catch (JsonException e)
            {
                // The message of the parser names a position, never the text.
                throw new ArgumentException($"The variables are not valid JSON: {e.Message}", nameof(variablesJson));
            }

            if (variables is not JsonObject)
            {
                throw new ArgumentException("The variables must be a JSON object.", nameof(variablesJson));
            }

            body["variables"] = variables;
        }

        if (!string.IsNullOrWhiteSpace(operationName))
        {
            body["operationName"] = operationName;
        }

        var accessToken = await ResolveTenantAccessTokenAsync(tenantId);

        var graphQlUri = new Uri(Options.EndpointUri!).Append("tenants", Uri.EscapeDataString(tenantId), "GraphQL");
        using var graphQlClient = new RestClient(new RestClientOptions(graphQlUri));
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            graphQlClient.AddDefaultHeader("Authorization", $"Bearer {accessToken}");
        }

        var request = new RestRequest(string.Empty, Method.Post);
        request.AddStringBody(body.ToJsonString(), ContentType.Json);

        var response = await graphQlClient.ExecuteAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedServiceAccessException(response.ErrorException);
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new TenantTokenExchangeDeniedException(tenantId, TenantTokenDenialCause.Forbidden);
        }

        // GraphQL servers answer a rejected document with 400 and a body that carries the errors: that is an
        // answer, not a failure of the call, and the caller gets it untouched.
        if (!response.IsSuccessful && !GraphQlRawResponse.ContainsErrors(response.Content))
        {
            ValidateResponse(response);
        }

        return new GraphQlRawResponse(response.Content ?? string.Empty, response.StatusCode);
    }

    /// <summary>
    ///     Validates the answer of a tenant scope call. A 403 here means the service accepted the token of the
    ///     addressed tenant but the user holds no role for the call: the message names the tenant and the
    ///     provisioning step (AB#6836).
    /// </summary>
    private static void ValidateTenantResponse(RestResponse response, string tenantId)
    {
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            // AB#8529: a 403 that names its reason with a stable code (e.g. DataModelManagementRequired) is a refusal of
            // the operation, not of the tenant: the service's message and code reach the caller (ServiceProblem.TryParse).
            if (TryReadCodedRefusal(response.Content, out var message))
            {
                throw new ServiceClientResultException(message, HttpStatusCode.Forbidden, response.ErrorException)
                {
                    ResponseContent = response.Content
                };
            }

            throw new TenantTokenExchangeDeniedException(tenantId, TenantTokenDenialCause.Forbidden);
        }

        ValidateResponse(response);
    }

    /// <summary>
    ///     AB#8529: reads a refusal body <c>{"message": "...", "code": "..."}</c>; the message becomes
    ///     the service message followed by the code in parentheses. <c>false</c> for an empty body, no JSON object or no <c>code</c>.
    /// </summary>
    private static bool TryReadCodedRefusal(string? content, out string message)
    {
        message = string.Empty;
        if (string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("code", out var code) || code.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(code.GetString()))
            {
                return false;
            }

            var text = root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String
                ? m.GetString()
                : null;
            message = string.IsNullOrWhiteSpace(text) ? $"code {code.GetString()}" : $"{text} (code {code.GetString()})";
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    #region CK Model Catalog Management

    /// <inheritdoc />
    public async Task<List<CkModelCatalogDto>> GetCkModelCatalogsAsync()
    {
        using var systemClient = CreateSystemScopeClient();
        var request = new RestRequest("ckmodelcatalog/catalogs");
        var response = await systemClient.ExecuteAsync<List<CkModelCatalogDto>>(request);
        ValidateResponse(response);
        return response.Data ?? [];
    }

    /// <inheritdoc />
    public async Task<CkModelCatalogListResponseDto> ListCkModelCatalogModelsAsync(
        string? catalogName = null, string? searchTerm = null, int skip = 0, int take = 100)
    {
        using var systemClient = CreateSystemScopeClient();
        RestRequest request;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            request = new RestRequest("ckmodelcatalog/search");
            request.AddQueryParameter("q", searchTerm);
        }
        else if (!string.IsNullOrWhiteSpace(catalogName))
        {
            request = new RestRequest($"ckmodelcatalog/{catalogName}");
        }
        else
        {
            request = new RestRequest("ckmodelcatalog");
        }

        request.AddQueryParameter("skip", skip.ToString());
        request.AddQueryParameter("take", take.ToString());

        var response = await systemClient.ExecuteAsync<CkModelCatalogListResponseDto>(request);
        ValidateResponse(response);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<CkCatalogModelTypesResponseDto> GetCkCatalogModelTypesAsync(string catalogName, string modelId,
        string? filter = null, int skip = 0, int take = 20)
    {
        ArgumentValidation.ValidateString(nameof(catalogName), catalogName);
        ArgumentValidation.ValidateString(nameof(modelId), modelId);
        using var systemClient = CreateSystemScopeClient();
        var request = new RestRequest("ckmodelcatalog/{catalogName}/{modelId}/types");
        request.AddUrlSegment("catalogName", catalogName);
        request.AddUrlSegment("modelId", modelId);
        if (!string.IsNullOrWhiteSpace(filter))
        {
            request.AddQueryParameter("filter", filter);
        }

        request.AddQueryParameter("skip", skip.ToString());
        request.AddQueryParameter("take", take.ToString());
        var response = await systemClient.ExecuteAsync<CkCatalogModelTypesResponseDto>(request);
        ValidateResponse(response);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task RefreshCkModelCatalogsAsync(string? catalogName = null)
    {
        using var systemClient = CreateSystemScopeClient();
        var path = string.IsNullOrWhiteSpace(catalogName)
            ? "ckmodelcatalog/refresh"
            : $"ckmodelcatalog/{catalogName}/refresh";
        var request = new RestRequest(path, Method.Post);
        var response = await systemClient.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public async Task<CkModelLibraryStatusResponseDto> GetLibraryStatusAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("models/LibraryStatus");
        var response = await tenantClient.ExecuteAsync<CkModelLibraryStatusResponseDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<CkIndexStatesResponseDto> GetIndexStatesAsync(string tenantId, string? modelName = null,
        string? ckTypeId = null, IReadOnlyCollection<string>? states = null, CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("models/IndexStates");
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            request.AddQueryParameter("modelName", modelName);
        }

        if (!string.IsNullOrWhiteSpace(ckTypeId))
        {
            request.AddQueryParameter("ckTypeId", ckTypeId);
        }

        foreach (var state in states ?? [])
        {
            request.AddQueryParameter("state", state);
        }

        var response = await tenantClient.ExecuteAsync<CkIndexStatesResponseDto>(request, cancellationToken);
        // Routing answers an unknown path without a body; a missing tenant is a 404 with a message.
        if (response.StatusCode == HttpStatusCode.NotFound && string.IsNullOrWhiteSpace(response.Content))
        {
            throw new CkIndexStatesUnsupportedException(response.ErrorException);
        }

        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BatchDependencyResolutionResponseDto> ResolveDependenciesBatchAsync(
        string tenantId, List<ImportFromCatalogRequestDto> requests)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("models/ResolveDependenciesBatch", Method.Post);
        request.AddJsonBody(requests);
        var response = await tenantClient.ExecuteAsync<BatchDependencyResolutionResponseDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BatchImportResponseDto> ImportFromCatalogBatchAsync(
        string tenantId, ImportFromCatalogBatchRequestDto batchRequest)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("models/ImportFromCatalogBatch", Method.Post);
        request.AddJsonBody(batchRequest);
        var response = await tenantClient.ExecuteAsync<BatchImportResponseDto>(request);
        ThrowIfUpgradeBlocked(response);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<TransferModelResponseDto> ImportFromCatalogAsync(
        string tenantId, ImportFromCatalogRequestDto importRequest)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("models/ImportFromCatalog", Method.Post);
        request.AddJsonBody(importRequest);
        var response = await tenantClient.ExecuteAsync<TransferModelResponseDto>(request);
        ThrowIfUpgradeBlocked(response);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <summary>
    ///     AB#6870 / AB#6871 / AB#6966: HTTP 409 <c>CK_UPGRADE_BLOCKED</c> of the import (catalog and file) and blueprint apply endpoints becomes a
    ///     <see cref="CkUpgradeBlockedException" /> with the structured blockers; any other answer is left to the
    ///     generic validation.
    /// </summary>
    private static void ThrowIfUpgradeBlocked(RestResponse response)
    {
        var blocked = CkUpgradeBlockedException.TryParse(response.StatusCode, response.Content);
        if (blocked != null)
        {
            throw blocked;
        }
    }

    /// <inheritdoc />
    public async Task<CkModelValidationResponseDto> ValidateCkModelAsync(string tenantId, string ckModelFilePath)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateExistingFile(nameof(ckModelFilePath), ckModelFilePath);

        var request = new RestRequest("models/ValidateCk", Method.Post);
        AddCkModelFile(request, ckModelFilePath);

        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var response = await tenantClient.ExecuteAsync<CkModelValidationResponseDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BlueprintDraftValidationResponseDto> ValidateBlueprintAsync(string tenantId,
        string blueprintFilePath)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateExistingFile(nameof(blueprintFilePath), blueprintFilePath);

        var request = new RestRequest("blueprints/validate", Method.Post);
        switch (Path.GetExtension(blueprintFilePath).ToLowerInvariant())
        {
            case ".zip":
                request.AddFile("file", blueprintFilePath, MimeTypes.MimeTypeZip);
                break;
            case ".yaml":
            case ".yml":
                request.AddFile("file", blueprintFilePath, MimeTypes.MimeTypeYaml);
                break;
            default:
                throw new ServiceClientException($"'{blueprintFilePath}' is not a supported file (zip or blueprint.yaml).");
        }

        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var response = await tenantClient.ExecuteAsync<BlueprintDraftValidationResponseDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <summary>The CK model file of an import or validation request, by extension (zip, json, yaml).</summary>
    private static void AddCkModelFile(RestRequest request, string ckModelFilePath)
    {
        switch (Path.GetExtension(ckModelFilePath).ToLowerInvariant())
        {
            case ".zip":
                request.AddFile("file", ckModelFilePath, MimeTypes.MimeTypeZip);
                break;
            case ".json":
                request.AddFile("file", ckModelFilePath, MimeTypes.MimeTypeJson);
                break;
            case ".yaml":
                request.AddFile("file", ckModelFilePath, MimeTypes.MimeTypeYaml);
                break;
            default:
                throw new ServiceClientException($"'{ckModelFilePath}' is not a supported file.");
        }
    }

    /// <inheritdoc />
    public async Task<UpgradeCheckResponseDto> CheckUpgradeAsync(
        string tenantId, ImportFromCatalogRequestDto upgradeRequest)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("models/CheckUpgrade", Method.Post);
        request.AddJsonBody(upgradeRequest);
        var response = await tenantClient.ExecuteAsync<UpgradeCheckResponseDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    #endregion

    #region Blueprints

    /// <inheritdoc />
    public async Task<BlueprintCatalogListResponseDto> ListBlueprintsAsync(int skip = 0, int take = 100)
    {
        using var systemClient = CreateSystemScopeClient();
        var request = new RestRequest("blueprints");
        request.AddQueryParameter("Skip", skip.ToString());
        request.AddQueryParameter("Take", take.ToString());
        var response = await systemClient.ExecuteAsync<BlueprintCatalogListResponseDto>(request);
        ValidateResponse(response);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BlueprintCatalogRefreshResponseDto> RefreshBlueprintCatalogsAsync(string? catalogName = null)
    {
        using var systemClient = CreateSystemScopeClient();
        var path = string.IsNullOrWhiteSpace(catalogName)
            ? "blueprints/catalogs/refresh"
            : $"blueprints/catalogs/{catalogName}/refresh";
        var request = new RestRequest(path, Method.Post);
        var response = await systemClient.ExecuteAsync<BlueprintCatalogRefreshResponseDto>(request);
        ValidateResponse(response);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public Task<BlueprintApplyResultDto> ApplyBlueprintAsync(string tenantId, string blueprintId, bool force = false)
    {
        return ApplyBlueprintAsync(tenantId, new BlueprintApplyRequestDto
        {
            BlueprintId = blueprintId,
            Force = force
        });
    }

    /// <inheritdoc />
    public async Task<BlueprintApplyResultDto> ApplyBlueprintAsync(string tenantId, BlueprintApplyRequestDto applyRequest)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentNullException.ThrowIfNull(applyRequest);
        ArgumentValidation.ValidateString(nameof(applyRequest.BlueprintId), applyRequest.BlueprintId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/apply", Method.Post);
        request.AddJsonBody(applyRequest);
        var response = await tenantClient.ExecuteAsync<BlueprintApplyResultDto>(request);
        ThrowIfUpgradeBlocked(response);
        ThrowIfStoppedBySnapshot(response);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<List<BlueprintHistoryItemDto>> GetBlueprintHistoryAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/history");
        var response = await tenantClient.ExecuteAsync<List<BlueprintHistoryItemDto>>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? [];
    }

    /// <inheritdoc />
    public async Task<BlueprintUpdateInfoDto> GetBlueprintUpdateInfoAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/updates");
        var response = await tenantClient.ExecuteAsync<BlueprintUpdateInfoDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BlueprintUpdatePreviewDto> PreviewBlueprintUpdateAsync(
        string tenantId, BlueprintUpdateRequestDto previewRequest)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/updates/preview", Method.Post);
        request.AddJsonBody(previewRequest);
        var response = await tenantClient.ExecuteAsync<BlueprintUpdatePreviewDto>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BlueprintUpdateResultDto> ApplyBlueprintUpdateAsync(
        string tenantId, BlueprintUpdateRequestDto applyRequest)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/updates/apply", Method.Post);
        request.AddJsonBody(applyRequest);
        var response = await tenantClient.ExecuteAsync<BlueprintUpdateResultDto>(request);
        ThrowIfUpgradeBlocked(response);
        ThrowIfStoppedBySnapshot(response);
        ValidateTenantResponse(response, tenantId);
        // Services older than AB#6315 answer 204 without a body: the update succeeded (any 2xx),
        // there is just nothing to report.
        return response.Data ?? new BlueprintUpdateResultDto { Success = true };
    }

    /// <inheritdoc />
    public async Task<List<BlueprintSnapshotDto>> ListBlueprintSnapshotsAsync(string tenantId,
        string? blueprintName = null, CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/snapshots");
        if (!string.IsNullOrWhiteSpace(blueprintName))
        {
            request.AddQueryParameter("blueprintName", blueprintName);
        }

        var response = await tenantClient.ExecuteAsync<List<BlueprintSnapshotDto>>(request, cancellationToken);
        ThrowIfSnapshotsUnsupported(response);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BlueprintSnapshotDetailsDto> GetBlueprintSnapshotAsync(string tenantId, string snapshotId,
        int skip = 0, int take = 100, CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(snapshotId), snapshotId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/snapshots/{snapshotId}");
        request.AddUrlSegment("snapshotId", snapshotId);
        request.AddQueryParameter("skip", skip.ToString());
        request.AddQueryParameter("take", take.ToString());
        var response = await tenantClient.ExecuteAsync<BlueprintSnapshotDetailsDto>(request, cancellationToken);
        ThrowIfSnapshotsUnsupported(response);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    private static void ThrowIfStoppedBySnapshot(RestResponse response)
    {
        if (BlueprintSnapshotException.TryParse(response.StatusCode, response.Content) is { } stopped)
        {
            throw stopped;
        }
    }

    /// <summary>
    ///     An older service answers without a body: 404 for one snapshot, 405 for the list, because its route
    ///     <c>DELETE blueprints/{blueprintName}</c> matches the path. A missing tenant or snapshot is a 404 with a message.
    /// </summary>
    private static void ThrowIfSnapshotsUnsupported(RestResponse response)
    {
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed &&
            string.IsNullOrWhiteSpace(response.Content))
        {
            throw new BlueprintSnapshotsUnsupportedException(response.StatusCode, response.ErrorException);
        }
    }

    /// <inheritdoc />
    public async Task<List<BlueprintInstallationDto>> ListBlueprintInstallationsAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest("blueprints/installations");
        var response = await tenantClient.ExecuteAsync<List<BlueprintInstallationDto>>(request);
        ValidateTenantResponse(response, tenantId);
        return response.Data ?? [];
    }

    /// <summary>
    ///     AB#8966: a 409 (dependents block the uninstall or its dry run) carries the result with
    ///     <see cref="BlueprintUninstallResultDto.BlockingDependents" />; it is returned with <c>Success = false</c> instead of
    ///     thrown, so the caller can name the dependents. Every other failure throws as before.
    /// </summary>
    private static BlueprintUninstallResultDto ReadUninstallResult(RestResponse<BlueprintUninstallResultDto> response,
        string tenantId)
    {
        if (response.StatusCode == HttpStatusCode.Conflict && response.Data is { BlockingDependents.Count: > 0 } blocked)
        {
            return blocked;
        }

        ValidateTenantResponse(response, tenantId);
        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<BlueprintUninstallResultDto> UninstallBlueprintAsync(
        string tenantId,
        string blueprintName,
        bool cascade = false)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(blueprintName), blueprintName);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest($"blueprints/{blueprintName}", Method.Delete);
        if (cascade)
        {
            request.AddQueryParameter("cascade", "true");
        }
        var response = await tenantClient.ExecuteAsync<BlueprintUninstallResultDto>(request);
        return ReadUninstallResult(response, tenantId);
    }

    /// <inheritdoc />
    public async Task<BlueprintUninstallResultDto> PreviewUninstallBlueprintAsync(
        string tenantId,
        string blueprintName,
        bool cascade = false)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(blueprintName), blueprintName);
        using var tenantClient = await CreateTenantScopeClientAsync(tenantId);
        var request = new RestRequest($"blueprints/{blueprintName}/uninstall/preview", Method.Post);
        if (cascade)
        {
            request.AddQueryParameter("cascade", "true");
        }
        var response = await tenantClient.ExecuteAsync<BlueprintUninstallResultDto>(request);
        return ReadUninstallResult(response, tenantId);
    }

    #endregion
}