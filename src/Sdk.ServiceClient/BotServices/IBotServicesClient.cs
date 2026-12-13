using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

namespace Meshmakers.Octo.Sdk.ServiceClient.BotServices;

/// <summary>
///     Implementation of the client proxy for bot services.
/// </summary>
public interface IBotServicesClient : IServiceClient
{
    /// <summary>
    ///     Raised for every call that goes to the deprecated job API <c>system/v1/jobs</c> (AB#10948): each
    ///     <see cref="GetImportJobStatus" /> and a download that fell back from the tenant route
    ///     <c>{tenantId}/v1/jobs/download</c> because the service does not offer it. Subscribe to log a deprecation
    ///     warning; the event carries the endpoint and the reason, never a tenant or a job id.
    /// </summary>
    event EventHandler<BotDeprecatedEndpointEventArgs>? DeprecatedEndpointUsed;

    /// <summary>
    ///     Gets the status of a job (<c>GET system/v1/jobs?id=</c>).
    /// </summary>
    /// <remarks>
    ///     The endpoint is deprecated (bot REST wave <c>BotJobs1</c>) and raises <see cref="DeprecatedEndpointUsed" />.
    ///     Dump, restore and archive data export/import run as asynchronous CK methods of
    ///     <c>System.Bot/TenantRepository</c> whose operation handle replaces polling the job (octo-sdk
    ///     <c>docs/bot-and-stream-data-clients.md</c>, "Job API and its replacement"). The other job types have no
    ///     operation handle yet and still poll here.
    /// </remarks>
    /// <param name="id">ID of the job</param>
    /// <returns></returns>
    Task<JobDto> GetImportJobStatus(string id);

    /// <summary>
    ///     Downloads the job result as a binary file (<c>{tenantId}/v1/jobs/download</c>; falls back to the deprecated
    ///     <c>system/v1/jobs/download</c> when the service answers 404 or 405 there).
    /// </summary>
    /// <param name="tenantId">Tenant ID of the job</param>
    /// <param name="id">ID of the job</param>
    /// <returns></returns>
    [Obsolete("Use DownloadDumpToFileAsync for streaming downloads instead.")]
    Task<byte[]> DownloadExportRtResultAsync(string tenantId, string id);

    /// <summary>
    ///     Downloads the result of a job (dump, archive data export, runtime-model export) directly to a file using
    ///     streaming (no full byte[] in RAM).
    /// </summary>
    /// <remarks>
    ///     The download goes to the tenant route <c>{tenantId}/v1/jobs/download?id=</c> (AB#10948). Only when the service
    ///     answers 404 or 405 there (a service older than AB#5070) it falls back to the deprecated
    ///     <c>system/v1/jobs/download</c> and raises <see cref="DeprecatedEndpointUsed" />.
    /// </remarks>
    /// <param name="tenantId">Tenant ID of the job.</param>
    /// <param name="jobId">ID of the completed dump job.</param>
    /// <param name="outputFilePath">The local file path to write the dump to.</param>
    /// <param name="progressCallback">Optional callback for download progress (bytes downloaded).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task DownloadDumpToFileAsync(string tenantId, string jobId, string outputFilePath,
        Action<long>? progressCallback = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Start a job to run a fixup script for the given tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ID of the job</param>
    /// <returns>The job response containing the job ID.</returns>
    Task<JobResponseDto> StartRunFixupScriptAsync(string tenantId);

    /// <summary>
    /// Restores the repository using tus resumable upload protocol.
    /// The file is uploaded in chunks with resume support, then a restore job is started.
    /// </summary>
    /// <param name="tenantId">The tenant ID for which the repository should be restored.</param>
    /// <param name="databaseName">The name of the database to restore.</param>
    /// <param name="filePath">The backup artifact: a mongodump <c>.tar.gz</c>, or an <c>.octobak.zip</c> container produced by a dump with archive data (AB#4231).</param>
    /// <param name="oldDatabaseName">The (optional) name of the old db. This is required when restoring under a different name.</param>
    /// <param name="restoreArchiveData">When <c>true</c>, CrateDB archive data contained in the backup artifact is restored alongside the Mongo data (AB#4231). Default <c>false</c> restores Mongo only (today's behaviour).</param>
    /// <param name="progressCallback">Optional callback reporting upload progress (0.0 to 1.0).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <param name="overrideForeignOwnership">Deliberate administrator override (AB#8672): when <c>true</c>, the restore overwrites a tenant database that records another OctoMesh instance on the same MongoDB server as its owner while no instance registers it any more, instead of refusing it; the service logs the override as a warning naming the owner. A database another instance still registers, and another instance's system database, are refused even with the override.</param>
    /// <returns>The job response containing the job ID.</returns>
    /// <remarks>
    /// Every parameter is required on purpose: a call that leaves any of them out binds to the overload without the
    /// override (the signature from before AB#8672, with its defaults), so existing callers and their mock setups
    /// keep binding to the method they bound to before.
    /// </remarks>
    Task<JobResponseDto> RestoreRepositoryWithTusAsync(string tenantId, string databaseName, string filePath,
        string? oldDatabaseName,
        bool restoreArchiveData,
        Action<double>? progressCallback,
        CancellationToken cancellationToken,
        bool overrideForeignOwnership);

    /// <summary>
    /// Restores the repository using tus resumable upload protocol, without the ownership override. The signature
    /// of the SDK before AB#8672, unchanged with its defaults, so assemblies compiled against it still bind and
    /// source calls with fewer arguments still land here; only a call with every argument and
    /// <c>overrideForeignOwnership</c> binds to the overload with the override.
    /// </summary>
    /// <param name="tenantId">The tenant ID for which the repository should be restored.</param>
    /// <param name="databaseName">The name of the database to restore.</param>
    /// <param name="filePath">The backup artifact: a mongodump <c>.tar.gz</c>, or an <c>.octobak.zip</c> container produced by a dump with archive data (AB#4231).</param>
    /// <param name="oldDatabaseName">The (optional) name of the old db. This is required when restoring under a different name.</param>
    /// <param name="restoreArchiveData">When <c>true</c>, CrateDB archive data contained in the backup artifact is restored alongside the Mongo data (AB#4231).</param>
    /// <param name="progressCallback">Optional callback reporting upload progress (0.0 to 1.0).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The job response containing the job ID.</returns>
    Task<JobResponseDto> RestoreRepositoryWithTusAsync(string tenantId, string databaseName, string filePath,
        string? oldDatabaseName = null,
        bool restoreArchiveData = false,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Uploads a backup artifact for a later restore with the tus resumable upload protocol (in parts, with resume) and
    ///     returns the tus file id, without starting anything (AB#8447). Start the restore with
    ///     <see cref="StartRestoreFromUploadAsync(string, string, string, string?, bool)" /> or with the asynchronous CK method
    ///     <c>System.Bot/TenantRepository.Restore-1</c>.
    /// </summary>
    /// <param name="tenantId">The tenant the upload is staged for (and that will be restored).</param>
    /// <param name="databaseName">The name of the database to restore (upload metadata).</param>
    /// <param name="filePath">The backup artifact: a mongodump <c>.tar.gz</c> or an <c>.octobak.zip</c>.</param>
    /// <param name="oldDatabaseName">The (optional) name of the database in the backup (upload metadata).</param>
    /// <param name="progressCallback">Optional callback reporting upload progress (0.0 to 1.0).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The tus file id of the completed upload.</returns>
    Task<string> UploadRestoreFileWithTusAsync(string tenantId, string databaseName, string filePath,
        string? oldDatabaseName = null,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Starts the restore job (<c>{tenantId}/v1/jobs/restore-from-upload</c>) from an upload made with
    ///     <see cref="UploadRestoreFileWithTusAsync" /> (AB#8447).
    /// </summary>
    /// <param name="tenantId">The tenant to restore.</param>
    /// <param name="tusFileId">The tus file id of the completed upload.</param>
    /// <param name="databaseName">The name of the database to restore.</param>
    /// <param name="oldDatabaseName">The (optional) name of the database in the backup.</param>
    /// <param name="restoreArchiveData">Also restore the archive data of an <c>.octobak.zip</c>.</param>
    /// <returns>The job response containing the job ID.</returns>
    /// <remarks>
    ///     Restores without the ownership override (AB#8672). To restore with the override, call the overload that takes
    ///     every argument and <c>overrideForeignOwnership</c> (AB#8885).
    /// </remarks>
    Task<JobResponseDto> StartRestoreFromUploadAsync(string tenantId, string tusFileId, string databaseName,
        string? oldDatabaseName = null, bool restoreArchiveData = false);

    /// <summary>
    ///     Starts the restore job (<c>{tenantId}/v1/jobs/restore-from-upload</c>) from an upload made with
    ///     <see cref="UploadRestoreFileWithTusAsync" />, optionally with the ownership override (AB#8447, AB#8672, AB#8885).
    /// </summary>
    /// <param name="tenantId">The tenant to restore.</param>
    /// <param name="tusFileId">The tus file id of the completed upload.</param>
    /// <param name="databaseName">The name of the database to restore.</param>
    /// <param name="oldDatabaseName">The (optional) name of the database in the backup.</param>
    /// <param name="restoreArchiveData">Also restore the archive data of an <c>.octobak.zip</c>.</param>
    /// <param name="overrideForeignOwnership">Deliberate administrator override (AB#8672): when <c>true</c>, the restore overwrites a tenant database that records another OctoMesh instance on the same MongoDB server as its owner while no instance registers it any more, instead of refusing it; the service logs the override as a warning naming the owner. A database another instance still registers, and another instance's system database, are refused even with the override. Sent as the query parameter <c>overrideForeignOwnership=True</c> only when set.</param>
    /// <returns>The job response containing the job ID.</returns>
    /// <remarks>
    ///     Every parameter is required on purpose, as with <see cref="RestoreRepositoryWithTusAsync(string, string, string, string?, bool, Action{double}?, CancellationToken, bool)" />:
    ///     a call that leaves any of them out binds to the overload without the override.
    /// </remarks>
    Task<JobResponseDto> StartRestoreFromUploadAsync(string tenantId, string tusFileId, string databaseName,
        string? oldDatabaseName, bool restoreArchiveData, bool overrideForeignOwnership);

    /// <summary>
    /// Dumps the repository for the given tenant.
    /// </summary>
    /// <param name="tenantId">The tenant ID for which the repository should be restored.</param>
    /// <param name="includeArchiveData">When <c>true</c>, CrateDB archive data is included in the dump artifact (AB#4231). Default <c>false</c> dumps Mongo only (today's behaviour).</param>
    /// <returns>The job response containing the job ID.</returns>
    Task<JobResponseDto> StartDumpRepositoryAsync(string tenantId, bool includeArchiveData = false);

    /// <summary>
    ///     Reconfigure the log level of the service.
    /// </summary>
    /// <param name="loggerName">Logger pattern name, e. g. Microsoft.*</param>
    /// <param name="minLogLevel">Minimal log level to be logged.</param>
    /// <param name="maxLogLevel">Maximum log level to be logged.</param>
    /// <returns></returns>
    Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel);

    // ---- Archive data export/import (AB#4230) ----

    /// <summary>
    ///     Starts an async Hangfire job in bot-services that exports the row data of an archive to a
    ///     downloadable ZIP (delegating the CrateDB read to asset-repo over the SDK). When both
    ///     <paramref name="fromUtc"/> and <paramref name="toUtc"/> are <c>null</c> the whole archive is
    ///     exported; when supplied, the slice <c>[fromUtc, toUtc)</c> is exported. Poll the job and
    ///     download the result via the existing job plumbing. Archive data export/import concept §5.
    /// </summary>
    /// <param name="tenantId">The tenant that owns the archive.</param>
    /// <param name="archiveRtId">Runtime id of the <c>CkArchive</c> entity.</param>
    /// <param name="fromUtc">Inclusive lower bound of the exported window (UTC); null for whole archive.</param>
    /// <param name="toUtc">Exclusive upper bound of the exported window (UTC); null for whole archive.</param>
    /// <returns>The job response containing the job id.</returns>
    Task<JobResponseDto> StartExportArchiveDataAsync(string tenantId, string archiveRtId, DateTime? fromUtc,
        DateTime? toUtc);

    /// <summary>
    ///     Uploads an export ZIP via the tus resumable-upload protocol (same as repository restore)
    ///     and then starts an async import job in bot-services that validates the schema match and
    ///     streams the rows into the target archive. Archive data export/import concept §5.
    /// </summary>
    /// <param name="tenantId">The tenant that owns the archive.</param>
    /// <param name="archiveRtId">Runtime id of the target <c>CkArchive</c> entity.</param>
    /// <param name="filePath">Local path to the export ZIP to import.</param>
    /// <param name="mode">Insert-only or upsert; serialized as a string query parameter.</param>
    /// <param name="progressCallback">Optional callback reporting upload progress (0.0 to 1.0).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The job response containing the job id.</returns>
    Task<JobResponseDto> StartImportArchiveDataWithTusAsync(string tenantId, string archiveRtId, string filePath,
        ArchiveImportMode mode,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Uploads an archive data export ZIP with the tus resumable upload protocol and returns the tus file id, without
    ///     starting the import (AB#8447). Start it with <see cref="StartImportArchiveDataFromUploadAsync" /> or with the
    ///     asynchronous CK method <c>System.Bot/TenantRepository.ImportArchiveData-1</c>.
    /// </summary>
    /// <param name="tenantId">The tenant that owns the archive.</param>
    /// <param name="archiveRtId">Runtime id of the target <c>CkArchive</c> entity (upload metadata).</param>
    /// <param name="filePath">Local path to the export ZIP.</param>
    /// <param name="progressCallback">Optional callback reporting upload progress (0.0 to 1.0).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The tus file id of the completed upload.</returns>
    Task<string> UploadArchiveDataWithTusAsync(string tenantId, string archiveRtId, string filePath,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     AB#10950: uploads a CK or RT model file (<c>.zip</c>, <c>.json</c> or <c>.yaml</c>) to the tenant's tus endpoint
    ///     <c>{tenantId}/v1/tus-upload</c> of the bot service and returns the tus file id, the <c>tusFileId</c> of the
    ///     asynchronous methods <c>System.Bot/TenantRepository.ImportCk-1</c> and <c>ImportRt-1</c>. The upload metadata
    ///     carries the tenant, the file name and the content type by extension (as the REST multipart import).
    /// </summary>
    /// <param name="tenantId">The tenant the model is imported into.</param>
    /// <param name="filePath">Local path to the model file.</param>
    /// <param name="progressCallback">Optional callback reporting upload progress (0.0 to 1.0).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The tus file id of the completed upload.</returns>
    /// <exception cref="ServiceClientException">The file is not a <c>.zip</c>, <c>.json</c> or <c>.yaml</c> file.</exception>
    Task<string> UploadModelFileWithTusAsync(string tenantId, string filePath,
        Action<double>? progressCallback = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Starts the archive data import job (<c>{tenantId}/v1/jobs/import-archive-data-from-upload</c>) from an upload
    ///     made with <see cref="UploadArchiveDataWithTusAsync" /> (AB#8447).
    /// </summary>
    /// <param name="tenantId">The tenant that owns the archive.</param>
    /// <param name="tusFileId">The tus file id of the completed upload.</param>
    /// <param name="archiveRtId">Runtime id of the target <c>CkArchive</c> entity.</param>
    /// <param name="mode">Insert-only or upsert.</param>
    /// <returns>The job response containing the job id.</returns>
    Task<JobResponseDto> StartImportArchiveDataFromUploadAsync(string tenantId, string tusFileId, string archiveRtId,
        ArchiveImportMode mode);

    // ---- Secret sweeps (AB#5543, bot-services AB#5539, concept AB#5528 §5.2/§5.3) ----

    /// <summary>
    ///     Starts a secret sweep job for <paramref name="tenantId" />
    ///     (<c>POST {tenantId}/v1/jobs/secret-sweep?mode=[&amp;confirm=true]</c>, role <c>SecretManagement</c>).
    ///     Writing modes take a pre-sweep dump first and are followed by a verify step. Poll the job via the
    ///     existing job plumbing and read the result with <see cref="GetSecretSweepReportAsync" />.
    /// </summary>
    /// <param name="tenantId">The tenant to sweep.</param>
    /// <param name="mode">
    ///     <see cref="SecretSweepModeDto.Verify" /> (default), <see cref="SecretSweepModeDto.Encrypt" />,
    ///     <see cref="SecretSweepModeDto.Reprotect" /> or <see cref="SecretSweepModeDto.CleanupUnreadable" />.
    ///     <see cref="SecretSweepModeDto.Decrypt" /> is not offered and throws <see cref="ArgumentOutOfRangeException" />.
    /// </param>
    /// <param name="confirm">
    ///     Sends <c>confirm=true</c>. The service answers <c>400 ConfirmationRequired</c> for
    ///     <see cref="SecretSweepModeDto.Encrypt" /> and <see cref="SecretSweepModeDto.CleanupUnreadable" />
    ///     without it.
    /// </param>
    /// <returns>The job response containing the job id.</returns>
    Task<JobResponseDto> StartSecretSweepAsync(string tenantId, SecretSweepModeDto mode = SecretSweepModeDto.Verify,
        bool confirm = false);

    /// <summary>
    ///     Returns the encryption status of the environment as seen from <paramref name="tenantId" />
    ///     (<c>GET {tenantId}/v1/secrets/status</c>; any user with tenant access).
    /// </summary>
    /// <param name="tenantId">The tenant.</param>
    Task<SecretEnvironmentStatusDto> GetSecretEnvironmentStatusAsync(string tenantId);

    /// <summary>
    ///     Returns the secret sweep runs of <paramref name="tenantId" />, newest first
    ///     (<c>GET {tenantId}/v1/secrets/sweep-runs?limit=</c>, role <c>AdminPanelManagement</c>).
    /// </summary>
    /// <param name="tenantId">The tenant.</param>
    /// <param name="limit">Maximum number of runs (at least 1; the service keeps the last 50).</param>
    Task<IReadOnlyList<SecretSweepRunDto>> GetSecretSweepRunsAsync(string tenantId, int limit = 20);

    /// <summary>
    ///     Deletes the pre-sweep dump of a run early
    ///     (<c>DELETE {tenantId}/v1/secrets/sweep-runs/{runId}/dump</c>, role <c>SecretManagement</c>).
    /// </summary>
    /// <param name="tenantId">The tenant.</param>
    /// <param name="runId">The run id (<see cref="SecretSweepRunDto.RunId" />).</param>
    /// <returns>
    ///     <see cref="SecretSweepDumpDeleteResultDto.Deleted" /> (<c>204</c>),
    ///     <see cref="SecretSweepDumpDeleteResultDto.NotFound" /> (<c>404</c>: unknown run or no dump) or
    ///     <see cref="SecretSweepDumpDeleteResultDto.AlreadyDeleted" /> (<c>409</c>). Other errors (e.g.
    ///     <c>403</c>) throw <see cref="ServiceClientResultException" />.
    /// </returns>
    Task<SecretSweepDumpDeleteResultDto> DeleteSecretSweepDumpAsync(string tenantId, string runId);

    /// <summary>
    ///     Restores the pre-sweep dump of a run into the same tenant and runs a Verify afterwards
    ///     (<c>POST {tenantId}/v1/secrets/sweep-runs/{runId}/restore-dump?confirm=true</c>, role
    ///     <c>SecretManagement</c>, AB#5559). The tenant's database is dropped and replaced by the dump. 🔴 A dump
    ///     taken before the first <c>Encrypt</c> holds plaintext secrets: restoring it brings the plaintext back -
    ///     run an <c>Encrypt</c> sweep afterwards.
    /// </summary>
    /// <param name="tenantId">The tenant the dump was taken from (a dump can only be restored into it).</param>
    /// <param name="runId">The run id (<see cref="SecretSweepRunDto.RunId" />).</param>
    /// <param name="confirm">Sends <c>confirm=true</c>; without it the service answers <c>400 ConfirmationRequired</c>.</param>
    /// <returns>The job response containing the id of the restore job; follow it with <see cref="GetImportJobStatus" />.</returns>
    /// <exception cref="SecretSweepDumpRestoreException">
    ///     <c>400 ConfirmationRequired</c>, <c>404</c> (unknown run / no dump / dump no longer stored),
    ///     <c>409 DumpDeleted</c> or <c>409 DumpKeyMissing</c>; see <see cref="SecretSweepDumpRestoreException.Reason" />.
    ///     Other errors (e.g. <c>403</c>) throw <see cref="ServiceClientResultException" />.
    /// </exception>
    Task<JobResponseDto> RestoreSecretSweepDumpAsync(string tenantId, string runId, bool confirm);

    /// <summary>
    ///     Returns the last secret sweep report of <paramref name="tenantId" />
    ///     (<c>GET {tenantId}/v1/jobs/secret-sweep/report</c>), or <c>null</c> when the service answers
    ///     <c>404</c> (no sweep has run for the tenant yet). Never contains a value.
    /// </summary>
    /// <param name="tenantId">The tenant.</param>
    Task<SecretSweepReportDto?> GetSecretSweepReportAsync(string tenantId);

    /// <summary>
    ///     Starts a secret sweep over all tenants of the instance (<c>POST system/v1/secrets/sweep?mode=</c>).
    ///     Requires access to the system tenant. Per-tenant results: <see cref="GetSecretSweepReportsAsync" />.
    /// </summary>
    /// <param name="mode">Same modes as <see cref="StartSecretSweepAsync" />; <c>Decrypt</c> throws.</param>
    /// <param name="confirm">
    ///     Sends <c>confirm=true</c>. The service answers <c>400 ConfirmationRequired</c> for
    ///     <see cref="SecretSweepModeDto.CleanupUnreadable" /> without it.
    /// </param>
    /// <returns>The job response containing the job id.</returns>
    Task<JobResponseDto> StartSecretSweepAllTenantsAsync(SecretSweepModeDto mode = SecretSweepModeDto.Verify,
        bool confirm = false);

    /// <summary>
    ///     Returns the last secret sweep report of every tenant that has one, ordered by tenant id
    ///     (<c>GET system/v1/secrets/reports</c>). Requires access to the system tenant.
    /// </summary>
    Task<IReadOnlyList<SecretSweepReportDto>> GetSecretSweepReportsAsync();
}
