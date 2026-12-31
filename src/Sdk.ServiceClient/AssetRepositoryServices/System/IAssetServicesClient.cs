using Meshmakers.Octo.Communication.Contracts.DataTransferObjects;
using Meshmakers.Octo.ConstructionKit.Contracts;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Blueprints;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Files;
using Meshmakers.Octo.Sdk.ServiceClient.Authentication;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.System;

/// <summary>
///     Interface of the client proxy for asset services on system level.
/// </summary>
public interface IAssetServicesClient : IServiceClient
{
    /// <summary>
    ///     The platform file system of the client's tenant (System.Files, AB#6229): REST byte streaming plus
    ///     GraphQL metadata. Uses the same endpoint, tenant and access token as this client.
    /// </summary>
    IFilesClient Files { get; }

    /// <summary>
    ///     Gets the status of an import job.
    /// </summary>
    /// <param name="id">The identifier of the import job.</param>
    /// <returns></returns>
    Task<JobDto> GetImportJobStatusAsync(string id);

    /// <summary>
    ///     Imports a construction kit model.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="ckModelFilePath">File path to the construction kit model file
    /// that can be a JSON or a zipped JSON file.</param>
    /// <returns></returns>
    /// <exception cref="CkUpgradeBlockedException">
    ///     Against a service with the tenant upgrade guard of the file import (AB#6966): the file would break an
    ///     installed model (HTTP 409 <c>CK_UPGRADE_BLOCKED</c>); nothing was imported. Use the overload with
    ///     <c>forceBreakingUpdate</c> to override deliberately.
    /// </exception>
    Task<string> ImportCkModelAsync(string tenantId, string ckModelFilePath);

    /// <summary>
    ///     Imports a construction kit model and states what to do when the tenant upgrade guard (CK v2 F2.5, AB#6966)
    ///     finds that the file would break an installed model - also for service-managed models such as <c>System</c>.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="ckModelFilePath">File path to the construction kit model file (json, yaml or a zip of one).</param>
    /// <param name="forceBreakingUpdate">
    ///     True imports even if the file breaks an installed model; the service then logs the blockers and the caller
    ///     at WARN. Requires the data model management policy (otherwise HTTP 403). False (the default of the other
    ///     overload) refuses a breaking file.
    /// </param>
    /// <returns>The id of the import job.</returns>
    /// <exception cref="CkUpgradeBlockedException">
    ///     The guard refused the file (only with <paramref name="forceBreakingUpdate" /> false); nothing was imported.
    /// </exception>
    /// <exception cref="CkModelCompileFailedException">
    ///     The file is a source draft that does not compile (<c>400 CK_MODEL_COMPILE_FAILED</c>, every finding);
    ///     nothing was imported.
    /// </exception>
    Task<string> ImportCkModelAsync(string tenantId, string ckModelFilePath, bool forceBreakingUpdate);

    /// <summary>
    ///     Imports a runtime model
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="importStrategy">Import strategy for the runtime model.</param>
    /// <param name="rtModelFilePath">File path to the runtime file that can be a JSON or a zipped JSON file.</param>
    /// <returns></returns>
    Task<string> ImportRtModelAsync(string tenantId, ImportStrategyDto importStrategy, string rtModelFilePath);

    /// <summary>
    ///     Exports a runtime model by a query.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="queryId">The query object identifier whose result is exported.</param>
    /// <returns></returns>
    Task<string> ExportRtModelByQueryAsync(string tenantId, OctoObjectId queryId);

    /// <summary>
    ///     Exports a runtime model by deep graph.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="originRtIds">Origin runtime identifiers</param>
    /// <param name="originCkTypeId">Origin construction kit type identifier</param>
    /// <returns></returns>
    /// <param name="followSpecs">Optional directed follow rules the traversal applies (AB#5003); null or empty keeps the ParentChild traversal</param>
    Task<string> ExportRtModelByDeepGraphAsync(string tenantId, IEnumerable<OctoObjectId> originRtIds,
        RtCkId<CkTypeId> originCkTypeId,
        IEnumerable<DeepGraphFollowSpecDto>? followSpecs = null);

    /// <summary>
    ///     Resets a child tenant to its initial state.
    /// </summary>
    /// <remarks>
    ///     Resets a child tenant to its initial state. This means that all data of the tenant is deleted and the
    ///     construction kit is reset to the system-only models.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <returns></returns>
    Task CleanTenantAsync(string childTenantId);

    /// <summary>
    ///     Updates the system construction kit model of a child tenant.
    /// </summary>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <returns></returns>
    Task UpdateSystemCkModelOfTenant(string childTenantId);

    /// <summary>
    ///     Clears the cache of a child tenant.
    /// </summary>
    /// <remarks>
    ///     By executing this action, the cache of a child tenant is cleared.
    ///     This means that all cached data of the tenant is deleted.
    ///     That may result in a performance decrease of the tenant and unavailability of
    ///     services for a certain time.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <returns></returns>
    Task ClearTenantCacheAsync(string childTenantId);

    /// <summary>
    ///     Recomputes the engine-computed display fields (rtDisplayName / rtDisplayDescription) of a
    ///     child tenant's entities (AB#5945).
    /// </summary>
    /// <remarks>
    ///     Enqueues durable, idempotent display-rule sweep tasks; the asset repository's sweep
    ///     background service processes them asynchronously (default tick 60 s) and writes only entities
    ///     whose stored value differs from the rule's result.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <param name="ckTypeId">Optional CK type id to restrict the recompute to (subtree); all rule-bearing types when null</param>
    /// <returns>The enqueued sweep keys (fully versioned CK type ids)</returns>
    Task<IReadOnlyList<string>> RecomputeTenantDisplayNamesAsync(string childTenantId, string? ckTypeId = null);

    /// <summary>
    ///     Returns a list of all child tenants.
    /// </summary>
    /// <remarks>
    ///     Direct children of the current tenant only (AB#5025). Roll-out tooling that needs to reach
    ///     nested or re-parented tenants must use <see cref="GetAllTenantsAsync" /> instead — this
    ///     list silently omits every tenant that hangs below another tenant (AB#5151, AB#5129).
    /// </remarks>
    /// <returns></returns>
    Task<IEnumerable<TenantDto>> GetTenantsAsync();

    /// <summary>
    ///     Returns every tenant registered on the installation, regardless of its logical parent.
    /// </summary>
    /// <remarks>
    ///     Only answered on the system tenant, whose database doubles as the platform-wide routing
    ///     registry; any other tenant receives HTTP 403 (AB#5151). This is the enumeration for
    ///     installation-wide tooling such as workload roll-outs, which must reach sub-tenants and
    ///     re-parented tenants that <see cref="GetTenantsAsync" /> does not list.
    /// </remarks>
    /// <returns></returns>
    Task<IEnumerable<TenantDto>> GetAllTenantsAsync();

    /// <summary>
    ///     Returns EVERY descendant tenant of the current tenant — children,
    ///     grandchildren and so on — each entry carrying its
    ///     <see cref="TenantDto.ParentTenantId" /> so the caller sees the tree
    ///     (AB#5151). Calls <c>GET tenants/descendants</c> on the tenant this client is
    ///     configured for (the tenant id comes from the client's service URI, not from a
    ///     parameter); an older service without the route fails the call (404) rather
    ///     than silently returning only the direct children.
    /// </summary>
    Task<IEnumerable<TenantDto>> GetTenantDescendantsAsync();

    /// <summary>
    ///     Repairs the system tenant registry (<c>POST system/v1/tenants/reconcile-registry</c>, AB#6971, AB#6941):
    ///     tenants that a parent lists in its own registry (<see cref="GetTenantDescendantsAsync" />) but that lack
    ///     their system registry row (<see cref="GetAllTenantsAsync" />) get the row inserted. System tenant only.
    ///     <paramref name="apply" /> false (default) is a dry run that writes nothing; rows are only ever inserted,
    ///     conflicts are reported and left alone; a second apply inserts nothing. Needs an asset-repo service
    ///     that has the route (older services answer 404).
    /// </summary>
    /// <param name="apply">True to write the missing rows; false for a dry run.</param>
    Task<TenantRegistryReconcileReportDto> ReconcileTenantRegistryAsync(bool apply = false);

    /// <summary>
    ///     Reviews tenant-database ownership (<c>POST system/v1/tenants/review-ownership</c>, AB#8796): lists this
    ///     instance's tenant databases that have no ownership marker, the marker of another OctoMesh instance, or a
    ///     registration in another instance's system database on the same MongoDB server. System tenant only.
    ///     <paramref name="stamp" /> false (default) writes nothing; true writes this instance's marker only for
    ///     unambiguous databases (no marker, registered only here). Idempotent. Needs an asset-repo service that has
    ///     the route (older services answer 404).
    /// </summary>
    /// <param name="stamp">True to stamp the unambiguous unmarked databases; false to list only.</param>
    Task<TenantOwnershipReviewReportDto> ReviewTenantOwnershipAsync(bool stamp = false);

    /// <summary>
    ///     Creates a new child tenant.
    /// </summary>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <param name="databaseName">
    ///     Name of the database; <c>null</c> lets the service derive it (AB#8797): the tenant id, prefixed with the
    ///     instance's tenant-database prefix when one is configured. Services before AB#8797 require the name.
    /// </param>
    /// <returns></returns>
    Task CreateTenantAsync(string childTenantId, string? databaseName);

    /// <summary>
    ///     Creates a new child tenant, optionally as a scratch tenant (AB#7192).
    /// </summary>
    /// <remarks>
    ///     With <paramref name="scratch" /> the tenant records its creator and the creator's mirrored client becomes
    ///     administrator (<c>TenantOwners</c>) of the new tenant, so an agent can work in it and clean it up without a
    ///     human login. Only a client-credentials token of the direct parent with <c>TenantManagement</c> is accepted
    ///     (<c>403</c> otherwise); the client has to be flagged <c>AutoProvisionInChildTenants</c>, or it has no mirror
    ///     in the child (<c>400</c>). Without the flag this is the same call as the overload without it.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <param name="databaseName">Name of the database; <c>null</c> lets the service derive it (AB#8797).</param>
    /// <param name="scratch">True to create a scratch tenant.</param>
    Task CreateTenantAsync(string childTenantId, string? databaseName, bool scratch);

    /// <summary>
    ///     Creates a new child tenant with a blueprint applied, optionally as a scratch tenant (AB#9577).
    /// </summary>
    /// <remarks>
    ///     The service creates the tenant and applies the blueprint in one transaction: when the blueprint is unknown or
    ///     fails to apply, it aborts, leaves no tenant behind and answers <c>400</c> ("Blueprint application failed: …"),
    ///     which this call throws. <paramref name="blueprintId" /> is only sent when it is not empty, so with <c>null</c>
    ///     this is the same call as the overload without it.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <param name="databaseName">Name of the database; <c>null</c> lets the service derive it (AB#8797).</param>
    /// <param name="scratch">True to create a scratch tenant (AB#7192).</param>
    /// <param name="blueprintId">
    ///     Catalog blueprint id with version (<c>&lt;Name&gt;-&lt;version&gt;</c>, e.g. <c>MyBlueprint-1.0.0</c>), or
    ///     <c>null</c> for none.
    /// </param>
    Task CreateTenantAsync(string childTenantId, string? databaseName, bool scratch, string? blueprintId);

    /// <summary>
    ///     Attaches a child tenant.
    /// </summary>
    /// <remarks>
    ///     The Database must exist and the tenant will be added as a child tenant.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <param name="databaseName">Name of the database</param>
    /// <returns></returns>
    Task AttachTenantAsync(string childTenantId, string databaseName);

    /// <summary>
    ///     Detaches a child tenant.
    /// </summary>
    /// <remarks>
    ///     The Database won't be deleted, but the child tenant will be removed.
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <returns></returns>
    Task DetachTenantAsync(string childTenantId);

    /// <summary>
    ///     Moves a tenant under another parent tenant, keeping all its data.
    /// </summary>
    /// <remarks>
    ///     Runs in the tenant of the client, which must administer both the current and the new parent (each is that
    ///     tenant or one of its registered children; the system tenant administers every tenant) and needs the role
    ///     <c>TenantManagement</c> there. The tenant's database is not touched. A refusal by the move checks answers
    ///     problem details with one of the <see cref="TenantMoveProblemCodes" />; an invalid argument or a missing tenant
    ///     context answers 400 and an unexpected error 500 with the usual error answers, without such a code.
    /// </remarks>
    /// <param name="tenantId">The tenant to move</param>
    /// <param name="newParentTenantId">The new parent (the system tenant id makes it top-level)</param>
    /// <param name="dryRun">When true, returns the plan and the affected identity links without writing</param>
    /// <returns>The plan (dry run) or the result, with the identity providers and mirrored clients it affects</returns>
    Task<TenantMoveResultDto> MoveTenantAsync(string tenantId, string newParentTenantId, bool dryRun = false);

    /// <summary>
    ///     Deletes a child tenant.
    /// </summary>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <returns></returns>
    Task DeleteTenantAsync(string childTenantId);

    /// <summary>
    ///     Deletes a child tenant, optionally with the deliberate override of the cross-instance ownership guard
    ///     (AB#8807).
    /// </summary>
    /// <remarks>
    ///     Without the override the service refuses the delete with the uniform 409 "Database name '...' is not
    ///     available." when the tenant's database belongs to another OctoMesh instance on the same MongoDB server
    ///     (its ownership marker names another instance, or another instance's system database registers it).
    /// </remarks>
    /// <param name="childTenantId">Child tenant identifier</param>
    /// <param name="overrideForeignOwnership">
    ///     When <c>true</c>, the delete drops a database that only carries another instance's marker (an orphaned
    ///     marker: no other instance registers it); the service logs the override as a warning naming the owner.
    ///     Another instance's system database and a database another instance still registers are never dropped.
    /// </param>
    Task DeleteTenantAsync(string childTenantId, bool overrideForeignOwnership);

    /// <summary>
    ///     Returns the durable provisioning lifecycle state of a child tenant, or <c>null</c> when the
    ///     tenant has no lifecycle record (AB#4348).
    /// </summary>
    /// <param name="childTenantId">Child tenant identifier</param>
    Task<TenantLifecycleDto?> GetTenantLifecycleAsync(string childTenantId);

    /// <summary>
    ///     Re-opens a child tenant's provisioning so the background reconciler completes it. Returns the
    ///     updated lifecycle state, or <c>null</c> when the tenant has no lifecycle record (AB#4348).
    /// </summary>
    /// <param name="childTenantId">Child tenant identifier</param>
    Task<TenantLifecycleDto?> ReRunTenantSetupAsync(string childTenantId);

    /// <summary>
    ///     Returns the aggregate enabled-state of the current tenant's capabilities (Stream Data,
    ///     Communication, Reporting, AI Services) — the same flags the tenant delete/detach guard
    ///     evaluates (AB#4884). The tenant is the one configured on the client options. Never
    ///     returns null.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    ///     The service answered without a usable response body.
    /// </exception>
    Task<TenantFeaturesStatusDto> GetTenantFeaturesStatusAsync();

    /// <summary>
    ///     Reconfigure the log level of the service.
    /// </summary>
    /// <param name="loggerName">Logger pattern name, e. g. Microsoft.*</param>
    /// <param name="minLogLevel">Minimal log level to be logged.</param>
    /// <param name="maxLogLevel">Maximum log level to be logged.</param>
    /// <returns></returns>
    Task ReconfigureLogLevelAsync(string loggerName, LogLevelDto minLogLevel, LogLevelDto maxLogLevel);

    #region CK Model Catalog Management

    /// <summary>
    ///     Lists available CK model catalog sources.
    /// </summary>
    Task<List<CkModelCatalogDto>> GetCkModelCatalogsAsync();

    /// <summary>
    ///     Lists models from catalogs, optionally filtered by catalog name or search term.
    /// </summary>
    Task<CkModelCatalogListResponseDto> ListCkModelCatalogModelsAsync(
        string? catalogName = null, string? searchTerm = null, int skip = 0, int take = 100);

    /// <summary>
    ///     Refreshes CK model catalog caches.
    /// </summary>
    Task RefreshCkModelCatalogsAsync(string? catalogName = null);

    /// <summary>
    ///     Reads one page of the types (with attributes and associations), association roles and enums of a
    ///     catalog CK model version without importing it into a tenant (GET ckmodelcatalog/{catalog}/{modelId}/types).
    ///     Read-only; the server caps <paramref name="take" /> at 50. A refusal throws
    ///     <see cref="ServiceClientResultException" /> with an application/problem+json body whose <c>code</c> is
    ///     <c>CkCatalogNotFound</c>, <c>CkCatalogModelNotFound</c> or <c>InvalidCkModelId</c>
    ///     (read it with <see cref="ServiceProblem.TryParse" />); a server without the route answers 404 without code.
    /// </summary>
    /// <param name="catalogName">Catalog name (from <see cref="GetCkModelCatalogsAsync" />).</param>
    /// <param name="modelId">Model id with version, e.g. "Basic-2.7.0".</param>
    /// <param name="filter">Optional text a type's id, description or attribute names must contain.</param>
    /// <param name="skip">Types to skip.</param>
    /// <param name="take">Page size (server default 20, max 50).</param>
    Task<CkCatalogModelTypesResponseDto> GetCkCatalogModelTypesAsync(string catalogName, string modelId,
        string? filter = null, int skip = 0, int take = 20);

    /// <summary>
    ///     Gets the merged library status for a tenant (installed + catalog availability).
    /// </summary>
    Task<CkModelLibraryStatusResponseDto> GetLibraryStatusAsync(string tenantId);

    /// <summary>
    ///     Gets which indexes the CK types of a tenant declare and whether the database holds them: applied, failed or
    ///     missing. Check <see cref="CkIndexStatesResponseDto.EvaluatedTypeCount" /> first: 0 means that nothing was checked.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="modelName">Only types of this model (name without version, case-sensitive)</param>
    /// <param name="ckTypeId">Only this type (id without versions, e.g. <c>Energy/MeteringPoint</c>)</param>
    /// <param name="states">
    ///     Only indexes in these states (<see cref="CkIndexStateNames" />). Without it every declared index is returned, also
    ///     the ones whose state is not known, which no filter value selects. The counts always cover the whole selection.
    /// </param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <exception cref="CkIndexStatesUnsupportedException">The asset repository is older and has no such endpoint.</exception>
    Task<CkIndexStatesResponseDto> GetIndexStatesAsync(string tenantId, string? modelName = null, string? ckTypeId = null,
        IReadOnlyCollection<string>? states = null, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Resolves dependencies for multiple models in a single call.
    /// </summary>
    Task<BatchDependencyResolutionResponseDto> ResolveDependenciesBatchAsync(
        string tenantId, List<ImportFromCatalogRequestDto> requests);

    /// <summary>
    ///     Imports multiple CK models from a catalog in dependency order.
    ///     Tenant upgrade guard (AB#6870): the whole set is judged together; a set that would break an installed
    ///     model is refused as a whole unless <see cref="ImportFromCatalogBatchRequestDto.ForceBreakingUpdate" /> is set.
    /// </summary>
    /// <exception cref="CkUpgradeBlockedException">
    ///     HTTP 409 <c>CK_UPGRADE_BLOCKED</c>: the update set would break an installed model; nothing was imported.
    /// </exception>
    Task<BatchImportResponseDto> ImportFromCatalogBatchAsync(
        string tenantId, ImportFromCatalogBatchRequestDto request);

    /// <summary>
    ///     Imports one CK model from a catalog (without resolving dependencies) and returns the job id.
    ///     Tenant upgrade guard (AB#6870): refused unless <see cref="ImportFromCatalogRequestDto.ForceBreakingUpdate" />
    ///     is set when the model would break an installed model.
    /// </summary>
    /// <exception cref="CkUpgradeBlockedException">
    ///     HTTP 409 <c>CK_UPGRADE_BLOCKED</c>: the model would break an installed model; nothing was imported.
    /// </exception>
    Task<TransferModelResponseDto> ImportFromCatalogAsync(
        string tenantId, ImportFromCatalogRequestDto request);

    /// <summary>
    ///     Pre-flight check for CK model upgrade/migration.
    /// </summary>
    Task<UpgradeCheckResponseDto> CheckUpgradeAsync(
        string tenantId, ImportFromCatalogRequestDto request);

    /// <summary>
    ///     Validates a CK model draft against the models installed in the tenant <b>without importing it</b> (AB#8492).
    ///     Accepts a zip of the source <c>ConstructionKit/</c> folder (compiled on the server) or a compiled model
    ///     (json, yaml or a zip of one). Read-only: no job, no tenant write.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="ckModelFilePath">Path to the draft (.zip, .json or .yaml).</param>
    /// <returns>Valid, or the errors with file and element path; missing dependencies are errors.</returns>
    Task<CkModelValidationResponseDto> ValidateCkModelAsync(string tenantId, string ckModelFilePath);

    /// <summary>
    ///     Validates a blueprint draft <b>without installing it</b> (<c>POST {tenantId}/v1/blueprints/validate</c>):
    ///     manifest, seed data, Secret seed lint and the CK model dependency ranges against the CK model catalogs - the
    ///     same validator as <c>octo-bpm validate</c> and the install path. Read-only.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="blueprintFilePath">Path to a zip of the blueprint folder (.zip) or a single blueprint.yaml (.yaml/.yml).</param>
    /// <returns>Valid, or the findings with their stable codes (149-167).</returns>
    Task<BlueprintDraftValidationResponseDto> ValidateBlueprintAsync(string tenantId, string blueprintFilePath);

    #endregion

    #region Blueprints

    /// <summary>
    ///     Lists blueprints available across configured catalogs.
    /// </summary>
    Task<BlueprintCatalogListResponseDto> ListBlueprintsAsync(int skip = 0, int take = 100);

    /// <summary>
    ///     Refreshes blueprint catalog caches at the asset repository. The server always performs a
    ///     forced refresh. Returns one result per catalog (Refreshed / Skipped / Failed).
    /// </summary>
    /// <param name="catalogName">Optional catalog name (case-insensitive); null refreshes all catalogs.</param>
    Task<BlueprintCatalogRefreshResponseDto> RefreshBlueprintCatalogsAsync(string? catalogName = null);

    /// <summary>
    ///     Applies a blueprint to a tenant for the first time. With <paramref name="force"/>=true,
    ///     re-applies seed data via upsert.
    /// </summary>
    Task<BlueprintApplyResultDto> ApplyBlueprintAsync(string tenantId, string blueprintId, bool force = false);

    /// <summary>
    ///     Applies a blueprint with the full request (AB#6871). A blueprint whose CK models would break an installed
    ///     model is refused with HTTP 409 <c>CK_UPGRADE_BLOCKED</c>, surfaced as <see cref="CkUpgradeBlockedException" />,
    ///     unless <see cref="BlueprintApplyRequestDto.ForceBreakingUpdate" /> is set.
    /// </summary>
    /// <exception cref="CkUpgradeBlockedException">The tenant upgrade guard refused the apply; nothing was changed.</exception>
    /// <exception cref="BlueprintSnapshotException">
    ///     The overwritten values could not be saved, or another update of the blueprint runs.
    /// </exception>
    Task<BlueprintApplyResultDto> ApplyBlueprintAsync(string tenantId, BlueprintApplyRequestDto request);

    /// <summary>
    ///     Returns the blueprint application history for a tenant in chronological order.
    /// </summary>
    Task<List<BlueprintHistoryItemDto>> GetBlueprintHistoryAsync(string tenantId);

    /// <summary>
    ///     Returns update information for the tenant's current blueprint (available
    ///     versions, recommended target).
    /// </summary>
    Task<BlueprintUpdateInfoDto> GetBlueprintUpdateInfoAsync(string tenantId);

    /// <summary>
    ///     Previews the changes a blueprint update would make without applying them.
    /// </summary>
    Task<BlueprintUpdatePreviewDto> PreviewBlueprintUpdateAsync(
        string tenantId, BlueprintUpdateRequestDto request);

    /// <summary>
    ///     Applies a blueprint update to a tenant. Without <c>AllowBlanking</c> / <c>ConfirmedBlankings</c>
    ///     the tenant values the seed would blank are kept; the result lists them. Against services
    ///     older than AB#6315 (HTTP 204, no body) the result is a success with empty lists. A blueprint whose CK
    ///     models would break an installed model is refused with HTTP 409 <c>CK_UPGRADE_BLOCKED</c> unless
    ///     <see cref="BlueprintUpdateRequestDto.ForceBreakingUpdate" /> is set (AB#6871); a dry run reports the blockers.
    /// </summary>
    /// <exception cref="CkUpgradeBlockedException">The tenant upgrade guard refused the update; nothing was changed.</exception>
    /// <exception cref="BlueprintSnapshotException">
    ///     The overwritten values could not be saved, or another update of the blueprint runs.
    /// </exception>
    Task<BlueprintUpdateResultDto> ApplyBlueprintUpdateAsync(string tenantId, BlueprintUpdateRequestDto request);

    /// <summary>
    ///     Lists the saved previous values of blueprint updates and installs, newest first, without their entities. Needs the
    ///     tenant role <c>DataModelManagement</c>.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="blueprintName">Only snapshots of this blueprint (name without version)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <exception cref="BlueprintSnapshotsUnsupportedException">The asset repository is older and has no such endpoint.</exception>
    Task<List<BlueprintSnapshotDto>> ListBlueprintSnapshotsAsync(string tenantId, string? blueprintName = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Reads one snapshot: per entity and attribute the value before the update and the value it wrote. Check
    ///     <see cref="BlueprintSnapshotDetailsDto.IsIncomplete" />: the caller sees only what he may read. Needs the tenant role
    ///     <c>DataModelManagement</c>.
    /// </summary>
    /// <param name="tenantId">Tenant identifier</param>
    /// <param name="snapshotId">Id of the snapshot</param>
    /// <param name="skip">Entities to skip</param>
    /// <param name="take">Largest number of entities to return (1 to 1000)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <exception cref="BlueprintSnapshotsUnsupportedException">The asset repository is older and has no such endpoint.</exception>
    Task<BlueprintSnapshotDetailsDto> GetBlueprintSnapshotAsync(string tenantId, string snapshotId, int skip = 0,
        int take = 100, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists every blueprint currently installed on the tenant. Distinct
    ///     from <see cref="ListBlueprintsAsync"/> which enumerates the catalog.
    /// </summary>
    Task<List<BlueprintInstallationDto>> ListBlueprintInstallationsAsync(string tenantId);

    /// <summary>
    ///     Removes a blueprint from the tenant. With <paramref name="cascade"/>=true,
    ///     dependents are uninstalled first and orphaned dependencies are
    ///     auto-cleaned. When dependents block it (HTTP 409), the result is returned with <c>Success = false</c> and
    ///     <see cref="BlueprintUninstallResultDto.BlockingDependents" /> (AB#8966; it was thrown before).
    /// </summary>
    Task<BlueprintUninstallResultDto> UninstallBlueprintAsync(
        string tenantId,
        string blueprintName,
        bool cascade = false);

    /// <summary>
    ///     AB#8966: the dry run of <see cref="UninstallBlueprintAsync" />. Changes nothing; the result
    ///     (<see cref="BlueprintUninstallResultDto.DryRun" /> = true) lists the entities the uninstall would erase and the
    ///     tenant-owned seed entities it would keep, with the reason. Calls
    ///     <c>POST blueprints/{name}/uninstall/preview</c>, a route of its own: an asset repository without AB#8966 answers
    ///     it with 404 (an exception), never with an uninstall. A 409 (dependents block it) is returned like for the
    ///     uninstall.
    /// </summary>
    Task<BlueprintUninstallResultDto> PreviewUninstallBlueprintAsync(
        string tenantId,
        string blueprintName,
        bool cascade = false);

    #endregion

    #region GraphQL

    /// <summary>
    ///     Sends one GraphQL request to <c>tenants/{tenantId}/GraphQL</c> and returns the response body untouched
    ///     (AB#7027). The token is chosen like for every other call that addresses a tenant by name (AB#6836): a
    ///     token issued for another tenant is exchanged (cached per tenant) or, without an exchange, refused; it is
    ///     never sent as a fallback.
    /// </summary>
    /// <param name="tenantId">The tenant whose GraphQL route is addressed.</param>
    /// <param name="query">The GraphQL query or mutation text.</param>
    /// <param name="variablesJson">Optional variables as a JSON object.</param>
    /// <param name="operationName">Optional operation name when the document holds several operations.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>
    ///     The answer, also when it carries GraphQL errors (<see cref="GraphQlRawResponse.HasErrors" />).
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="variablesJson" /> is not a JSON object.</exception>
    /// <exception cref="TenantTokenMismatchException">The token is for another tenant and no exchange is available.</exception>
    /// <exception cref="TenantTokenExchangeDeniedException">The exchange was denied, or the service answered 403.</exception>
    /// <exception cref="UnauthorizedServiceAccessException">The service answered 401.</exception>
    Task<GraphQlRawResponse> SendGraphQlAsync(string tenantId, string query, string? variablesJson = null,
        string? operationName = null, CancellationToken cancellationToken = default);

    #endregion
}
