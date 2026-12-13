using System.Net;
using System.Net.Http.Headers;
using BirdMessenger;
using BirdMessenger.Collections;
using BirdMessenger.Infrastructure;
using Meshmakers.Common.Shared;
using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Microsoft.Extensions.Options;
using RestSharp;

namespace Meshmakers.Octo.Sdk.ServiceClient.BotServices;

/// <summary>
///     Implementation of the client proxy for bot services.
/// </summary>
/// <remarks>
///     <para>
///         🔴 <b>The base URI stays system-scoped; five job verbs leave it (AB#5060).</b> Dump,
///         restore-from-upload, archive export, archive import and the fixup run used to address their
///         tenant through a <c>?tenantId=</c> query parameter on <c>system/v1/jobs/…</c>. The service's
///         transport tenant gate reads the tenant from the <b>route value</b>, so that form was never
///         matched against the caller's <c>tenant_id</c> claim — a token issued for one tenant could dump
///         or restore another. Those five now build an absolute <c>{tenantId}/v1/jobs/…</c> URL from
///         their own <c>tenantId</c> argument (see <see cref="BuildTenantJobUri" />), the same way the
///         tus calls below build their absolute upload URL.
///     </para>
///     <para>
///         <b>The tenant is per call, not per client, on purpose.</b> It is the first argument of every
///         one of those methods and routinely differs from the caller's own tenant — backing up a child
///         tenant as its parent's administrator is exactly what the tenant routes were added for. An
///         ambient tenant on the options could not express it: <see cref="ServiceClient.ServiceUri" /> is
///         built once and cached, and <c>octo-cli</c> holds this client as a singleton. Keeping the
///         tenant in the argument also leaves every public signature untouched.
///     </para>
///     <para>
///         <b>What deliberately stays on <c>system/v1</c>:</b> the job status and the diagnostics log-level
///         verb — they act on a job instance or on the service process, not on a tenant, and have no tenant
///         route. The job status is deprecated (REST wave <c>BotJobs1</c>) and raises
///         <see cref="DeprecatedEndpointUsed" />. The job download (both the buffered and the streaming variant)
///         uses the tenant route <c>{tenantId}/v1/jobs/download</c> since AB#10948 and falls back to
///         <c>system/v1/jobs/download</c> only when a service older than AB#5070 answers 404 or 405 there. The tus upload sink does
///         <b>not</b> stay there: it is tenant-routed (<c>{tenantId}/v1/tus-upload</c>, see
///         <see cref="BuildTusUploadUri" />), and the service stores the upload under the tenant's own
///         directory. Every request of an upload — creation, offset read and parts — and the job call that
///         consumes it address the tenant route (AB#8736). <see cref="ServiceClient.ServiceUri" /> is the
///         system-scoped base of the operations above; a log line that prints it does not name the upload
///         target.
///     </para>
/// </remarks>
public class BotServicesClient : ServiceClient, IBotServicesClient
{
    /// <summary>
    ///     Constructor.
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="botAccessToken">The access token management object</param>
    public BotServicesClient(IOptions<BotServiceClientOptions> serviceClientOptions,
        IBotServiceClientAccessToken botAccessToken)
        : this(serviceClientOptions.Value, botAccessToken)
    {
    }

    /// <summary>
    ///     Constructor.
    /// </summary>
    /// <param name="serviceClientOptions">Options for configuration of the client proxy.</param>
    /// <param name="botAccessToken">The access token management object</param>
    public BotServicesClient(BotServiceClientOptions serviceClientOptions,
        IBotServiceClientAccessToken botAccessToken)
        : base(serviceClientOptions, botAccessToken)
    {
    }

    /// <summary>
    ///     Builds the absolute URL of a tenant-scoped job action, <c>{endpoint}/{tenantId}/v1/jobs/{action}</c>
    ///     (AB#5060). RestSharp uses an absolute resource URL as-is instead of combining it with the
    ///     client's base URI, which stays system-scoped for the operations that have no tenant route.
    /// </summary>
    /// <param name="tenantId">The tenant to address — the target of the call, not the caller's own.</param>
    /// <param name="action">The job action, e.g. <c>dump-repository</c>.</param>
    private Uri BuildTenantJobUri(string tenantId, string action)
    {
        if (string.IsNullOrWhiteSpace(Options.EndpointUri))
        {
            throw new ServiceConfigurationMissingException("Bot services URI is missing");
        }

        // Escaped: the segment comes from a caller-supplied argument, and Uri normalises dot segments,
        // so an unescaped value could walk out of the tenant scope the route is there to establish.
        return new Uri(Options.EndpointUri!).Append(Uri.EscapeDataString(tenantId), "v1", "jobs", action);
    }

    /// <summary>
    ///     Builds a tenant-addressed secrets admin URL (<c>{tenantId}/v1/secrets/{segments}</c>, AB#5544).
    /// </summary>
    /// <param name="tenantId">The tenant (caller-supplied, escaped).</param>
    /// <param name="segments">Path segments below <c>secrets</c>; caller-supplied ones must be escaped.</param>
    private Uri BuildTenantSecretsUri(string tenantId, params string[] segments)
    {
        if (string.IsNullOrWhiteSpace(Options.EndpointUri))
        {
            throw new ServiceConfigurationMissingException("Bot services URI is missing");
        }

        // Escaped for the same reason as BuildTenantJobUri.
        return new Uri(Options.EndpointUri!).Append([Uri.EscapeDataString(tenantId), "v1", "secrets", .. segments]);
    }

    /// <summary>
    ///     Builds the tus upload endpoint for <paramref name="tenantId" />.
    /// </summary>
    /// <remarks>
    ///     🔴 <b>The sink is tenant-routed (AB#5060).</b> It used to be <c>system/v1/tus-upload</c>
    ///     with the tenant sent as an upload-metadata field — which the service's transport gate
    ///     never saw, because the gate reads the route value, and which bound nothing, because the
    ///     file was stored flat under its tus file id and no consumer read the field back. The
    ///     service now stores uploads under the tenant's own directory, so the restore call can only
    ///     resolve a file staged for the tenant it restores.
    /// </remarks>
    /// <param name="tenantId">The tenant the upload is staged for.</param>
    private Uri BuildTusUploadUri(string tenantId)
    {
        if (string.IsNullOrWhiteSpace(Options.EndpointUri))
        {
            throw new ServiceConfigurationMissingException("Bot services URI is missing");
        }

        // Escaped for the same reason as BuildTenantJobUri: the segment is caller-supplied and Uri
        // normalises dot segments.
        return new Uri(Options.EndpointUri!).Append(Uri.EscapeDataString(tenantId), "v1", "tus-upload");
    }

    /// <summary>
    ///     Creates a tus upload and sends <paramref name="fileInfo" /> to it in parts of at most
    ///     <see cref="BotServiceClientOptions.TusPartSizeBytes" /> (AB#6786), returning the tus file id.
    /// </summary>
    /// <remarks>
    ///     One request carries the whole file only if the file is not larger than a part. Before AB#6786 the file went
    ///     out in a single PATCH, which the ingress of the managed environments refuses above 100m with a 413 that
    ///     the client did not report.
    /// </remarks>
    private async Task<string> UploadWithTusAsync(Uri tusEndpointUrl, MetadataCollection metadata,
        FileInfo fileInfo, Action<double>? progressCallback, CancellationToken cancellationToken)
    {
        var partSizeBytes = (Options as BotServiceClientOptions)?.TusPartSizeBytes ??
                            BotServiceClientOptions.DefaultTusPartSizeBytes;

        // Create HttpClient with auth header. The time limit is per part (TusUploader), not for the whole file.
        using var httpClient = ServerCertificateTrust.CreateHttpClient();
        httpClient.Timeout = Timeout.InfiniteTimeSpan;
        httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("bearer", AccessToken.AccessToken);

        // Create upload on server
        var createOption = new TusCreateRequestOption
        {
            Endpoint = tusEndpointUrl,
            Metadata = metadata,
            UploadLength = fileInfo.Length
        };

        TusCreateResponse createResponse;
        try
        {
            createResponse = await httpClient.TusCreateAsync(createOption, cancellationToken);
        }
        catch (TusException e) when (e.OriginHttpResponse != null)
        {
            // AB#10950: a refused creation keeps its status, so a caller tells "forbidden" (403), "too large" (413) and
            // "this service does not know the upload flow" (400 from a bot older than the model upload) apart.
            throw TusCreationRefused(e.OriginHttpResponse);
        }

        await TusUploader.UploadAsync(httpClient, createResponse.FileLocation, fileInfo.FullName, partSizeBytes,
            progressCallback, accessTokenProvider: () => AccessToken.AccessToken,
            cancellationToken: cancellationToken);

        // Extract tus file ID from the URL
        return createResponse.FileLocation.Segments.Last();
    }

    /// <summary>The exception of a refused tus creation: <see cref="ServiceClientResultException" /> with its status.</summary>
    internal static ServiceClientResultException TusCreationRefused(HttpResponseMessage response) =>
        new($"The upload was refused: {(int)response.StatusCode} {response.ReasonPhrase}".TrimEnd(),
            response.StatusCode);

    /// <inheritdoc />
    public event EventHandler<BotDeprecatedEndpointEventArgs>? DeprecatedEndpointUsed;

    /// <summary>The deprecated job status endpoint (route template, AB#10948).</summary>
    internal const string JobStatusEndpoint = "GET system/v1/jobs";

    /// <summary>The deprecated download endpoint the download falls back to (route template, AB#10948).</summary>
    internal const string SystemDownloadEndpoint = "GET system/v1/jobs/download";

    private void OnDeprecatedEndpointUsed(string endpoint, string reason) =>
        DeprecatedEndpointUsed?.Invoke(this, new BotDeprecatedEndpointEventArgs(endpoint, reason));

    /// <summary>
    ///     True when the answer of the tenant download route means the service does not offer the route (a service
    ///     older than AB#5070), so the download falls back to <c>system/v1/jobs/download</c>. A 403 (job of another
    ///     tenant, missing role) never falls back: the system route applies the same rule.
    /// </summary>
    internal static bool IsTenantDownloadRouteMissing(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed;

    /// <summary>The tenant download URL <c>{endpoint}/{tenantId}/v1/jobs/download?id={jobId}</c>.</summary>
    private Uri BuildTenantDownloadUri(string tenantId, string jobId) =>
        new UriBuilder(BuildTenantJobUri(tenantId, "download")) { Query = $"id={Uri.EscapeDataString(jobId)}" }.Uri;

    /// <summary>The deprecated system download URL <c>{serviceUri}/jobs/download?tenantId=&amp;id=</c>.</summary>
    private Uri BuildSystemDownloadUri(string tenantId, string jobId) =>
        new UriBuilder(ServiceUri.Append("jobs", "download"))
        {
            Query = $"tenantId={Uri.EscapeDataString(tenantId)}&id={Uri.EscapeDataString(jobId)}"
        }.Uri;

    private const string DownloadFallbackReason =
        "the service does not offer the tenant download route {tenantId}/v1/jobs/download (older than AB#5070), so the download used the system route";

    /// <inheritdoc />
    public async Task<JobDto> GetImportJobStatus(string id)
    {
        ArgumentValidation.ValidateString(nameof(id), id);

        // Stays on the system API (AB#5060): addresses a job instance, not a tenant. Deprecated (BotJobs1): the
        // asynchronous TenantRepository methods replace polling for dump, restore and archive data (AB#10948).
        OnDeprecatedEndpointUsed(JobStatusEndpoint,
            "the job status is read by polling; job types with an asynchronous CK method use its operation handle instead");
        var request = new RestRequest("jobs");
        request.AddQueryParameter("id", id);

        var response = await Client.ExecuteAsync<JobDto>(request);
        ValidateResponse(response);

        return response.Data!;
    }

    /// <inheritdoc />
    public async Task<byte[]> DownloadExportRtResultAsync(string tenantId, string id)
    {
        ArgumentValidation.ValidateString(nameof(id), id);

        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        // The tenant route (AB#5070) first; the deprecated system route only for a service without it (AB#10948).
        var response = await Client.ExecuteAsync(new RestRequest(BuildTenantDownloadUri(tenantId, id)));
        if (IsTenantDownloadRouteMissing(response.StatusCode))
        {
            OnDeprecatedEndpointUsed(SystemDownloadEndpoint, DownloadFallbackReason);
            response = await Client.ExecuteAsync(new RestRequest(BuildSystemDownloadUri(tenantId, id)));
        }

        ValidateResponse(response);

        return response.RawBytes!;
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> StartRunFixupScriptAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        var request = new RestRequest(BuildTenantJobUri(tenantId, "run-fixup-scripts"), Method.Post);

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data;
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> StartDumpRepositoryAsync(string tenantId, bool includeArchiveData = false)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        var request = new RestRequest(BuildTenantJobUri(tenantId, "dump-repository"), Method.Post);
        request.AddQueryParameter("includeArchiveData", includeArchiveData);

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data;
    }

    /// <inheritdoc />
    public async Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel)
    {
        // Stays on the system API (AB#5060): the DiagnosticsController acts on the service process,
        // not on a tenant.
        var request = new RestRequest("diagnostics/reconfigureLogLevel", Method.Post);
        request.AddQueryParameter("loggerName", loggerName);
        request.AddQueryParameter("minLogLevel", minLogLevel);
        request.AddQueryParameter("maxLogLevel", maxLogLevel);

        var response = await Client.ExecuteAsync(request);
        ValidateResponse(response);
    }

    /// <inheritdoc />
    public Task<JobResponseDto> RestoreRepositoryWithTusAsync(string tenantId, string databaseName, string filePath,
        string? oldDatabaseName = null,
        bool restoreArchiveData = false,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default) =>
        RestoreRepositoryWithTusAsync(tenantId, databaseName, filePath, oldDatabaseName, restoreArchiveData,
            progressCallback, cancellationToken, overrideForeignOwnership: false);

    /// <inheritdoc />
    public async Task<JobResponseDto> RestoreRepositoryWithTusAsync(string tenantId, string databaseName,
        string filePath,
        string? oldDatabaseName,
        bool restoreArchiveData,
        Action<double>? progressCallback,
        CancellationToken cancellationToken,
        bool overrideForeignOwnership)
    {
        var tusFileId = await UploadRestoreFileWithTusAsync(tenantId, databaseName, filePath, oldDatabaseName,
            progressCallback, cancellationToken);
        return await StartRestoreFromUploadAsync(tenantId, tusFileId, databaseName, oldDatabaseName,
            restoreArchiveData, overrideForeignOwnership);
    }

    /// <inheritdoc />
    public async Task<string> UploadRestoreFileWithTusAsync(string tenantId, string databaseName, string filePath,
        string? oldDatabaseName = null,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(databaseName), databaseName);
        ArgumentValidation.ValidateExistingFile(nameof(filePath), filePath);

        // Two artifact shapes exist since AB#4231: the plain mongodump '.tar.gz' and the '.octobak.zip'
        // container that also carries the CrateDB archive rows. The restore job auto-detects the shape
        // by content (manifest.json), so the client only rejects what can be neither (AB#5141).
        var extension = Path.GetExtension(filePath);
        var isZip = extension.Equals(".zip", StringComparison.OrdinalIgnoreCase);
        if (!isZip && !extension.Equals(".gz", StringComparison.OrdinalIgnoreCase))
        {
            throw new ServiceClientException(
                $"'{filePath}' is not a supported file. Only .tar.gz (MongoDB dump) or .octobak.zip (dump including " +
                "archive data) files are supported.");
        }

        var tusEndpointUrl = BuildTusUploadUri(tenantId);

        var fileInfo = new FileInfo(filePath);
        var metadata = new MetadataCollection
        {
            ["tenantId"] = tenantId,
            ["databaseName"] = databaseName,
            ["fileName"] = fileInfo.Name,
            ["contentType"] = isZip ? MimeTypes.MimeTypeZip : MimeTypes.MimeTypeGzip
        };

        if (!string.IsNullOrWhiteSpace(oldDatabaseName))
        {
            metadata["oldDatabaseName"] = oldDatabaseName!;
        }

        return await UploadWithTusAsync(tusEndpointUrl, metadata, fileInfo, progressCallback, cancellationToken);
    }

    /// <inheritdoc />
    public Task<JobResponseDto> StartRestoreFromUploadAsync(string tenantId, string tusFileId,
        string databaseName, string? oldDatabaseName = null, bool restoreArchiveData = false) =>
        StartRestoreFromUploadAsync(tenantId, tusFileId, databaseName, oldDatabaseName, restoreArchiveData,
            overrideForeignOwnership: false);

    /// <inheritdoc />
    public async Task<JobResponseDto> StartRestoreFromUploadAsync(string tenantId, string tusFileId,
        string databaseName, string? oldDatabaseName, bool restoreArchiveData, bool overrideForeignOwnership)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(tusFileId), tusFileId);
        ArgumentValidation.ValidateString(nameof(databaseName), databaseName);

        // Tenant-scoped route (AB#5060), like the upload.
        var request = new RestRequest(BuildTenantJobUri(tenantId, "restore-from-upload"), Method.Post);
        request.AddQueryParameter("tusFileId", tusFileId);
        request.AddQueryParameter("databaseName", databaseName);
        if (!string.IsNullOrWhiteSpace(oldDatabaseName))
        {
            request.AddQueryParameter("oldDatabaseName", oldDatabaseName);
        }

        request.AddQueryParameter("restoreArchiveData", restoreArchiveData);
        if (overrideForeignOwnership)
        {
            // Only sent when set, so the request of a plain restore stays unchanged for older bot services.
            request.AddQueryParameter("overrideForeignOwnership", true);
        }

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data;
    }

    /// <inheritdoc />
    public async Task DownloadDumpToFileAsync(string tenantId, string jobId, string outputFilePath,
        Action<long>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(jobId), jobId);
        ArgumentValidation.ValidateString(nameof(outputFilePath), outputFilePath);

        using var httpClient = ServerCertificateTrust.CreateHttpClient();
        httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("bearer", AccessToken.AccessToken);
        httpClient.Timeout = TimeSpan.FromHours(2);

        // The tenant route (AB#5070) first; the deprecated system route only for a service without it (AB#10948).
        var response = await SendDownloadAsync(httpClient, BuildTenantDownloadUri(tenantId, jobId), cancellationToken);
        if (IsTenantDownloadRouteMissing(response.StatusCode))
        {
            response.Dispose();
            OnDeprecatedEndpointUsed(SystemDownloadEndpoint, DownloadFallbackReason);
            response = await SendDownloadAsync(httpClient, BuildSystemDownloadUri(tenantId, jobId), cancellationToken);
        }

        using var downloadResponse = response;
        response.EnsureSuccessStatusCode();

        var expectedLength = response.Content.Headers.ContentLength;

        // The body goes to a temporary file next to the target and replaces the target only when it is complete,
        // so a broken connection never leaves a truncated file under the real name (AB#6969).
        var temporaryFilePath = outputFilePath + "." + Guid.NewGuid().ToString("N") + ".part";
        long totalBytesRead = 0;
        try
        {
            try
            {
                // HttpClient.Timeout ends with the headers; the idle timeout bounds every read of the body, so a
                // connection that dies silently fails instead of waiting forever (AB#8920).
                using (var contentStream = ReadIdleTimeoutStream.Wrap(
                           await response.Content.ReadAsStreamAsync(cancellationToken),
                           Options.StreamReadIdleTimeout, $"The download of job '{jobId}'"))
                using (var fileStream = new FileStream(temporaryFilePath, FileMode.CreateNew, FileAccess.Write,
                           FileShare.None, bufferSize: 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    int bytesRead;

                    while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
                    {
                        await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                        totalBytesRead += bytesRead;
                        progressCallback?.Invoke(totalBytesRead);
                    }

                    await fileStream.FlushAsync(cancellationToken);
                }
            }
            catch (IOException e)
            {
                throw new IOException(
                    $"The download of job '{jobId}' broke off after {totalBytesRead:N0} bytes: {e.Message}", e);
            }

            if (expectedLength.HasValue && totalBytesRead != expectedLength.Value)
            {
                throw new IOException(
                    $"The download of job '{jobId}' is incomplete: {totalBytesRead:N0} of {expectedLength.Value:N0} bytes were received.");
            }

            File.Move(temporaryFilePath, outputFilePath, overwrite: true);
        }
        catch
        {
            TryDeleteFile(temporaryFilePath);
            throw;
        }
    }

    private static Task<HttpResponseMessage> SendDownloadAsync(HttpClient httpClient, Uri uri,
        CancellationToken cancellationToken) =>
        httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nothing more to do; the original failure is the one the caller needs to see.
        }
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> StartExportArchiveDataAsync(string tenantId, string archiveRtId,
        DateTime? fromUtc, DateTime? toUtc)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(archiveRtId), archiveRtId);

        var request = new RestRequest(BuildTenantJobUri(tenantId, "export-archive-data"), Method.Post);
        request.AddQueryParameter("archiveRtId", archiveRtId);
        if (fromUtc.HasValue)
        {
            request.AddQueryParameter("fromUtc", fromUtc.Value.ToUniversalTime().ToString("O"));
        }

        if (toUtc.HasValue)
        {
            request.AddQueryParameter("toUtc", toUtc.Value.ToUniversalTime().ToString("O"));
        }

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data;
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> StartImportArchiveDataWithTusAsync(string tenantId, string archiveRtId,
        string filePath,
        ArchiveImportMode mode,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        var tusFileId = await UploadArchiveDataWithTusAsync(tenantId, archiveRtId, filePath, progressCallback,
            cancellationToken);
        return await StartImportArchiveDataFromUploadAsync(tenantId, tusFileId, archiveRtId, mode);
    }

    /// <inheritdoc />
    public async Task<string> UploadArchiveDataWithTusAsync(string tenantId, string archiveRtId, string filePath,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(archiveRtId), archiveRtId);
        ArgumentValidation.ValidateExistingFile(nameof(filePath), filePath);

        if (!Path.GetExtension(filePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new ServiceClientException($"'{filePath}' is not a supported file. Only .zip files are supported.");
        }

        // Same upload surface as repository restore.
        var tusEndpointUrl = BuildTusUploadUri(tenantId);

        var fileInfo = new FileInfo(filePath);
        var metadata = new MetadataCollection
        {
            ["tenantId"] = tenantId,
            ["archiveRtId"] = archiveRtId,
            ["fileName"] = fileInfo.Name,
            ["contentType"] = MimeTypes.MimeTypeZip
        };

        return await UploadWithTusAsync(tusEndpointUrl, metadata, fileInfo, progressCallback, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string> UploadModelFileWithTusAsync(string tenantId, string filePath,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateExistingFile(nameof(filePath), filePath);

        var contentType = ModelFileContentType(filePath) ??
                          throw new ServiceClientException($"'{filePath}' is not a supported file.");

        var fileInfo = new FileInfo(filePath);
        var metadata = new MetadataCollection
        {
            ["tenantId"] = tenantId,
            ["fileName"] = fileInfo.Name,
            ["contentType"] = contentType
        };

        return await UploadWithTusAsync(BuildTusUploadUri(tenantId), metadata, fileInfo, progressCallback,
            cancellationToken);
    }

    /// <summary>The content type of a CK or RT model file by extension, as the REST multipart import sends it.</summary>
    internal static string? ModelFileContentType(string filePath) =>
        Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".zip" => MimeTypes.MimeTypeZip,
            ".json" => MimeTypes.MimeTypeJson,
            ".yaml" => MimeTypes.MimeTypeYaml,
            _ => null
        };

    /// <inheritdoc />
    public async Task<JobResponseDto> StartImportArchiveDataFromUploadAsync(string tenantId, string tusFileId,
        string archiveRtId, ArchiveImportMode mode)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(tusFileId), tusFileId);
        ArgumentValidation.ValidateString(nameof(archiveRtId), archiveRtId);

        // Tenant-scoped route (AB#5060), like the upload.
        var request = new RestRequest(BuildTenantJobUri(tenantId, "import-archive-data-from-upload"),
            Method.Post);
        request.AddQueryParameter("archiveRtId", archiveRtId);
        request.AddQueryParameter("tusFileId", tusFileId);
        request.AddQueryParameter("mode", mode.ToString());

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        if (response.Data == null)
        {
            throw ServiceClientResultException.NoDataReturned();
        }

        return response.Data;
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> StartSecretSweepAsync(string tenantId,
        SecretSweepModeDto mode = SecretSweepModeDto.Verify, bool confirm = false)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        EnsureSweepModeOffered(mode);

        var request = new RestRequest(BuildTenantJobUri(tenantId, "secret-sweep"), Method.Post);
        request.AddQueryParameter("mode", mode.ToString());
        if (confirm)
        {
            request.AddQueryParameter("confirm", "true");
        }

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<SecretSweepReportDto?> GetSecretSweepReportAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        var request = new RestRequest(BuildTenantJobUri(tenantId, "secret-sweep/report"));

        var response = await Client.ExecuteAsync<SecretSweepReportDto>(request);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> StartSecretSweepAllTenantsAsync(
        SecretSweepModeDto mode = SecretSweepModeDto.Verify, bool confirm = false)
    {
        EnsureSweepModeOffered(mode);

        // System API: the sweep spans all tenants and is gated on the system tenant by the service.
        var request = new RestRequest("secrets/sweep", Method.Post);
        request.AddQueryParameter("mode", mode.ToString());
        if (confirm)
        {
            request.AddQueryParameter("confirm", "true");
        }

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SecretSweepReportDto>> GetSecretSweepReportsAsync()
    {
        var request = new RestRequest("secrets/reports");

        var response = await Client.ExecuteAsync<List<SecretSweepReportDto>>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<SecretEnvironmentStatusDto> GetSecretEnvironmentStatusAsync(string tenantId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);

        var request = new RestRequest(BuildTenantSecretsUri(tenantId, "status"));

        var response = await Client.ExecuteAsync<SecretEnvironmentStatusDto>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SecretSweepRunDto>> GetSecretSweepRunsAsync(string tenantId, int limit = 20)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);

        var request = new RestRequest(BuildTenantSecretsUri(tenantId, "sweep-runs"));
        request.AddQueryParameter("limit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var response = await Client.ExecuteAsync<List<SecretSweepRunDto>>(request);
        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <inheritdoc />
    public async Task<SecretSweepDumpDeleteResultDto> DeleteSecretSweepDumpAsync(string tenantId, string runId)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(runId), runId);

        var request = new RestRequest(
            BuildTenantSecretsUri(tenantId, "sweep-runs", Uri.EscapeDataString(runId), "dump"), Method.Delete);

        var response = await Client.ExecuteAsync(request);
        switch (response.StatusCode)
        {
            case HttpStatusCode.NotFound:
                return SecretSweepDumpDeleteResultDto.NotFound;
            case HttpStatusCode.Conflict:
                return SecretSweepDumpDeleteResultDto.AlreadyDeleted;
        }

        ValidateResponse(response);
        return SecretSweepDumpDeleteResultDto.Deleted;
    }

    /// <inheritdoc />
    public async Task<JobResponseDto> RestoreSecretSweepDumpAsync(string tenantId, string runId, bool confirm)
    {
        ArgumentValidation.ValidateString(nameof(tenantId), tenantId);
        ArgumentValidation.ValidateString(nameof(runId), runId);

        var request = new RestRequest(
            BuildTenantSecretsUri(tenantId, "sweep-runs", Uri.EscapeDataString(runId), "restore-dump"), Method.Post);
        if (confirm)
        {
            request.AddQueryParameter("confirm", "true");
        }

        var response = await Client.ExecuteAsync<JobResponseDto>(request);
        var failure = MapRestoreDumpFailure(response);
        if (failure.HasValue)
        {
            // Fixed message per reason: the body is used only to tell the two 409 codes apart.
            throw new SecretSweepDumpRestoreException(failure.Value, response.StatusCode);
        }

        ValidateResponse(response);

        return response.Data ?? throw ServiceClientResultException.NoDataReturned();
    }

    /// <summary>
    ///     Maps the refusals of the pre-sweep dump restore to <see cref="SecretSweepDumpRestoreFailure" />;
    ///     <c>null</c> for everything else (success, <c>401</c>, <c>403</c>, server errors, unknown <c>400</c>s).
    /// </summary>
    private static SecretSweepDumpRestoreFailure? MapRestoreDumpFailure(RestResponse response)
    {
        return response.StatusCode switch
        {
            HttpStatusCode.NotFound => SecretSweepDumpRestoreFailure.NotFound,
            HttpStatusCode.BadRequest when ReadErrorCode(response) == "ConfirmationRequired" =>
                SecretSweepDumpRestoreFailure.ConfirmationRequired,
            HttpStatusCode.Conflict when ReadErrorCode(response) == SecretEnvironmentWarningCodes.DumpKeyMissing =>
                SecretSweepDumpRestoreFailure.DumpKeyMissing,
            HttpStatusCode.Conflict => SecretSweepDumpRestoreFailure.DumpDeleted,
            _ => null
        };
    }

    /// <summary>
    ///     Reads the machine-readable error code bot services puts into <c>statusDescription</c> of a coded error
    ///     answer (<c>{"statusCode":400,"statusDescription":"ConfirmationRequired","message":"..."}</c>); <c>null</c>
    ///     when the body is empty or not such an object.
    /// </summary>
    private static string? ReadErrorCode(RestResponse response)
    {
        if (string.IsNullOrWhiteSpace(response.Content))
        {
            return null;
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(response.Content);
            if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
            {
                return null;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "statusDescription", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    return property.Value.GetString();
                }
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // Not JSON: no code.
        }

        return null;
    }

    /// <summary>
    ///     The service refuses <see cref="SecretSweepModeDto.Decrypt" /> with <c>400</c> (an emergency
    ///     operation that writes clear text back); refusing it here gives the caller a precise error
    ///     without a round trip.
    /// </summary>
    private static void EnsureSweepModeOffered(SecretSweepModeDto mode)
    {
        if (mode is not (SecretSweepModeDto.Verify or SecretSweepModeDto.Encrypt or SecretSweepModeDto.Reprotect
            or SecretSweepModeDto.CleanupUnreadable))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode,
                "Secret sweep mode is not available; use Verify, Encrypt, Reprotect or CleanupUnreadable.");
        }
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Stays system-scoped (AB#5060). It is the base URI of the operations that have no tenant route —
    ///     job status, job download and diagnostics. The tenant-addressed job verbs and the tus upload
    ///     (<see cref="BuildTusUploadUri" />, AB#8736) do not use it; they build their URL per call from their own <c>tenantId</c> argument, because
    ///     this value is computed once and cached for the lifetime of the client.
    /// </remarks>
    protected override Uri BuildServiceUri()
    {
        if (string.IsNullOrWhiteSpace(Options.EndpointUri))
        {
            throw new ServiceConfigurationMissingException("Bot services URI is missing");
        }

        return new Uri(Options.EndpointUri).Append("system").Append("v1");
    }
}