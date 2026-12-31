// ReSharper disable UnusedAutoPropertyAccessor.Global
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
using System.Text.Json.Serialization;
using Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Blueprints;

public class BlueprintCatalogItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CatalogName { get; set; } = string.Empty;
}

public class BlueprintCatalogListResponseDto
{
    public List<BlueprintCatalogItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; }
}

public class BlueprintApplyRequestDto
{
    public string BlueprintId { get; set; } = string.Empty;
    public bool Force { get; set; }

    /// <summary>
    ///     Applies the blueprint although the CK models it installs or raises would break an installed model
    ///     (tenant upgrade guard, CK v2 F2.5, AB#6871). Default <c>false</c>: the service refuses with HTTP 409
    ///     <c>CK_UPGRADE_BLOCKED</c> (<see cref="CkUpgradeBlockedException" />) before the first change. Requires the data
    ///     model management policy. This is not <see cref="Force" />, which only re-applies seed data.
    /// </summary>
    public bool ForceBreakingUpdate { get; set; }

    /// <summary>
    ///     Whether the values the install overwrites must be saved first (<see cref="BlueprintSnapshotOptions" />).
    ///     <c>null</c> (default): the service decides, see there. Services without snapshots ignore the member.
    /// </summary>
    public string? Snapshot { get; set; }
}

public class BlueprintApplyResultDto
{
    public bool Success { get; set; }
    public string TenantId { get; set; } = string.Empty;
    public string BlueprintId { get; set; } = string.Empty;
    public string ApplicationMode { get; set; } = string.Empty;
    public int SeedDataFilesApplied { get; set; }
    public List<string> LoadedCkModels { get; set; } = [];
    public List<string> Warnings { get; set; } = [];

    /// <summary>
    ///     The CK models (full ids) the tenant upgrade guard judged as one set (AB#6871). Absent on older services -
    ///     reads as an empty list.
    /// </summary>
    public List<string> CkUpdateSet { get; set; } = [];

    /// <summary>
    ///     The installed models the apply broke because <see cref="BlueprintApplyRequestDto.ForceBreakingUpdate" /> was
    ///     set (AB#6871). Empty when nothing broke. Absent on older services - reads as an empty list.
    /// </summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];

    /// <summary>
    ///     AB#7991: the archives of the seed and what the install did with each - new archives activated (or skipped with a
    ///     reason, or failed), pre-existing ones untouched - and for new rollups the backfill job. Empty when the seed
    ///     carries no archive. Absent on older services - reads as an empty list.
    /// </summary>
    public List<BlueprintArchiveActivationDto> ArchiveActivations { get; set; } = [];

    /// <summary>
    ///     One entry per installed blueprint the install changed, with its snapshot and its verdict. Empty: it changed none,
    ///     or the installation does not save overwritten values. <c>null</c> means <b>not known</b>: the service is older than
    ///     the snapshots. The null is always written, so a consumer that leaves out nulls still says "not known".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public List<BlueprintSnapshotReferenceDto>? Snapshots { get; set; }
}

public class BlueprintHistoryItemDto
{
    public string BlueprintId { get; set; } = string.Empty;
    public DateTime AppliedAt { get; set; }
    public string ApplicationMode { get; set; } = string.Empty;
    public string? PreviousVersion { get; set; }
    public int EntitiesCreated { get; set; }
    public int EntitiesUpdated { get; set; }
    public int EntitiesDeleted { get; set; }
    public string? SeedDataChecksum { get; set; }
}

public class BlueprintUpdateInfoDto
{
    public string? CurrentBlueprintId { get; set; }
    public string? CurrentVersion { get; set; }
    public string? RecommendedVersion { get; set; }
    public bool HasUpdate { get; set; }
    public List<string> AvailableVersions { get; set; } = [];
}

public class BlueprintUpdateRequestDto
{
    public string TargetVersion { get; set; } = string.Empty;
    public string UpdateMode { get; set; } = "Merge";
    public bool DryRun { get; set; }
    public Dictionary<string, string>? ConflictResolutions { get; set; }

    /// <summary>
    ///     Confirms that the update may blank EVERY attribute listed in the preview's
    ///     <see cref="BlueprintUpdatePreviewDto.BlankedAttributes" /> (AB#6316, server contract AB#6315).
    ///     Default <c>false</c>: tenant values are kept. Prefer <see cref="ConfirmedBlankings" />.
    /// </summary>
    public bool AllowBlanking { get; set; }

    /// <summary>
    ///     Confirms blanking for exactly these entity/attribute pairs; everything else stays kept.
    ///     Ignored by the server when <see cref="AllowBlanking" /> is true. <c>null</c> or empty means
    ///     no confirmation.
    /// </summary>
    public List<BlueprintBlankingConfirmationDto>? ConfirmedBlankings { get; set; }

    /// <summary>
    ///     Applies the update although the CK models it installs or raises would break an installed model (tenant
    ///     upgrade guard, CK v2 F2.5, AB#6871). Default <c>false</c>: the apply is refused with HTTP 409
    ///     <c>CK_UPGRADE_BLOCKED</c> (<see cref="CkUpgradeBlockedException" />) before the first change. Requires the data
    ///     model management policy. Ignored by the preview and by a dry run, which only report the blockers.
    /// </summary>
    public bool ForceBreakingUpdate { get; set; }

    /// <summary>
    ///     Whether the values the update overwrites must be saved first (<see cref="BlueprintSnapshotOptions" />).
    ///     <c>null</c> (default): the service decides, see there. Services without snapshots ignore the member.
    /// </summary>
    public string? Snapshot { get; set; }
}

/// <summary>
///     Explicit confirmation that one attribute of one entity may be blanked by a blueprint update
///     (AB#6316). Take the values from <see cref="BlueprintBlankedAttributeDto" />.
/// </summary>
public class BlueprintBlankingConfirmationDto
{
    public string RtId { get; set; } = string.Empty;
    public string AttributeName { get; set; } = string.Empty;
}

/// <summary>
///     One attribute whose non-empty tenant value a blueprint update would blank (AB#6316). The
///     server describes values by kind and size only (they may be credentials), so neither this
///     type nor anything printed from it contains a value.
/// </summary>
public class BlueprintBlankedAttributeDto
{
    public string RtId { get; set; } = string.Empty;
    public string CkTypeId { get; set; } = string.Empty;
    public string AttributeName { get; set; } = string.Empty;

    /// <summary>
    ///     <c>SeedEmpty</c>, <c>SeedOmitted</c> or <c>ResetToDefault</c> (current value differs from the
    ///     CK default; incoming = default, AB#6395). Kept as a string: new reasons must not break clients.
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>What the tenant holds, e.g. <c>string (223 chars)</c>.</summary>
    public string? CurrentSummary { get; set; }

    /// <summary>What the seed carries, e.g. <c>empty string</c> or <c>omitted</c>.</summary>
    public string? IncomingSummary { get; set; }

    /// <summary>
    ///     <c>false</c>: the tenant value is kept. <c>true</c>: blanked on confirmation (apply result
    ///     only; always <c>false</c> in a preview).
    /// </summary>
    public bool AppliedOnUpdate { get; set; }
}

/// <summary>A column a blueprint update added to an activated archive (AB#7997).</summary>
public class BlueprintArchiveColumnAdditionDto
{
    /// <summary>Runtime id of the archive.</summary>
    public string ArchiveRtId { get; set; } = string.Empty;

    /// <summary>Well-known name of the archive, if it has one.</summary>
    public string? ArchiveWellKnownName { get; set; }

    /// <summary>Attribute path of an ingested column, name of a computed column.</summary>
    public string Column { get; set; } = string.Empty;

    /// <summary>True for a computed column.</summary>
    public bool IsComputed { get; set; }

    /// <summary>The queued backfill job of a computed column.</summary>
    public string? BackfillJobRtId { get; set; }

    /// <summary>Why the column could not be added; <c>null</c> when it was added.</summary>
    public string? Error { get; set; }
}

/// <summary>
///     One archive of a blueprint seed and what an install or update did with it (AB#7991): archives the seed newly
///     created are activated (raw and time-range first, rollups in source order) and new rollups get a backfill job;
///     archives that already existed are listed but never touched; with stream data off they are not imported.
/// </summary>
public class BlueprintArchiveActivationDto
{
    /// <summary>Runtime id of the archive.</summary>
    public string ArchiveRtId { get; set; } = string.Empty;

    /// <summary>Well-known name of the archive, if it has one.</summary>
    public string? WellKnownName { get; set; }

    /// <summary>CK type of the archive entity.</summary>
    public string CkTypeId { get; set; } = string.Empty;

    /// <summary>The blueprint whose seed delivered the archive.</summary>
    public string BlueprintId { get; set; } = string.Empty;

    /// <summary>True when the archive is a rollup (known for archives the apply tried to activate).</summary>
    public bool IsRollup { get; set; }

    /// <summary>
    ///     <c>Activated</c>, <c>SkippedPreExisting</c>, <c>SkippedOptOut</c>, <c>SkippedStreamDataDisabled</c> or <c>Failed</c>.
    /// </summary>
    public string Outcome { get; set; } = string.Empty;

    /// <summary>Why the archive was skipped or failed; <c>null</c> when it was activated.</summary>
    public string? Reason { get; set; }

    /// <summary><c>NotApplicable</c>, <c>Queued</c>, <c>NothingToBackfill</c>, <c>NotQueued</c> or <c>Failed</c>.</summary>
    public string Backfill { get; set; } = string.Empty;

    /// <summary>The queued backfill job of a new rollup (follow it with the recompute jobs); <c>null</c> otherwise.</summary>
    public string? BackfillJobRtId { get; set; }

    /// <summary>Why no backfill was queued or why queueing failed (for example the AB#7984 guard).</summary>
    public string? BackfillReason { get; set; }
}

/// <summary>
///     Result of a blueprint update apply (REST 200 since AB#6315). Services older than that answer
///     204 without a body; the client then returns <see cref="Success" /> = true with empty lists.
/// </summary>
public class BlueprintUpdateResultDto
{
    public bool Success { get; set; }
    public int EntitiesAdded { get; set; }
    public int EntitiesUpdated { get; set; }
    public int EntitiesUnchanged { get; set; }
    public int EntitiesDeleted { get; set; }
    public int EntitiesSkipped { get; set; }
    public List<string> Warnings { get; set; } = [];

    /// <summary>Attributes the seed would have blanked, each with <c>AppliedOnUpdate</c>.</summary>
    public List<BlueprintBlankedAttributeDto> BlankedAttributes { get; set; } = [];

    /// <summary>
    ///     Columns the update added to activated archives (AB#7997): an ingested column through <c>ADD COLUMN</c>, a
    ///     computed column with a queued backfill job, each with its outcome. Absent on older services - reads as an empty
    ///     list.
    /// </summary>
    public List<BlueprintArchiveColumnAdditionDto> ArchiveColumnsAdded { get; set; } = [];

    /// <summary>
    ///     AB#7991: the archives of the seed and what the update did with each - new archives activated (or skipped with a
    ///     reason, or failed), pre-existing ones untouched - and for new rollups the backfill job. Absent on older services -
    ///     reads as an empty list.
    /// </summary>
    public List<BlueprintArchiveActivationDto> ArchiveActivations { get; set; } = [];

    /// <summary>
    ///     Tenant-owned seed entities (<c>rtBlueprintLocked: false</c>) the update leaves untouched because
    ///     the tenant still holds them (AB#6454). Identity only, never values. Absent on older services -
    ///     reads as an empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedSkipped { get; set; } = [];

    /// <summary>
    ///     Tenant-owned seed entities the tenant deleted and the update does not bring back (AB#6454);
    ///     <see cref="BlueprintTenantOwnedEntityDto.EntityId" /> is <c>null</c>. Absent on older
    ///     services - reads as an empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedStaysDeleted { get; set; } = [];

    /// <summary>
    ///     Unedited tenant-owned seed entities that receive the changed seed content (server AB#8778): their compared content
    ///     equals what the installed version's seed wrote. Not in <c>Safe</c> mode. Identity only, never values. Absent on older services - reads as an
    ///     empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedRefreshed { get; set; } = [];

    /// <summary>
    ///     Tenant-owned seed entities for which the target version brings new seed content but whose unedited state is not
    ///     proven (server AB#8778): their content differs from the installed seed, or the comparison was not possible
    ///     (installed seed not readable, entity of another blueprint). Kept and also listed in
    ///     <see cref="TenantOwnedSkipped" />. Identity only, never values. Absent on older services - reads as an empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedUpdateAvailable { get; set; } = [];

    /// <summary>
    ///     True when the CK models the update installs or raises would break at least one installed model (tenant
    ///     upgrade guard, AB#6871). On a dry run a real update would be refused with HTTP 409 unless it is forced. Absent
    ///     on older services - reads as <c>false</c>.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>
    ///     The CK models (full ids) judged as one set; empty when the update installs no CK model. Absent on older
    ///     services - reads as an empty list.
    /// </summary>
    public List<string> CkUpdateSet { get; set; } = [];

    /// <summary>
    ///     The installed models the CK update set would break (same entries as the library status, AB#6868): dependent,
    ///     update, kind, subject, code, resolve hint. Absent on older services - reads as an empty list.
    /// </summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];

    /// <summary>
    ///     Id of the snapshot with the overwritten values (<c>IAssetServicesClient.GetBlueprintSnapshotAsync</c>);
    ///     <c>null</c> when none was saved, for a dry run and on older services.
    /// </summary>
    public string? SnapshotId { get; set; }

    /// <summary>
    ///     Whether the update can be undone, with one reason per cause. <c>null</c> means <b>not known</b>, never "yes": the
    ///     service did not judge it, or it is older than the verdict. The null is always written, so a consumer that leaves
    ///     out nulls still says "not known".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public BlueprintReversibilityDto? Reversibility { get; set; }

    /// <summary>
    ///     Attributes whose old value is not saved and cannot be restored. Identity only, never values. Absent on older
    ///     services - reads as an empty list.
    /// </summary>
    public List<BlueprintNotRestorableAttributeDto> NotRestorable { get; set; } = [];
}

public class BlueprintUpdatePreviewDto
{
    public string TargetVersion { get; set; } = string.Empty;
    public int EntitiesToAdd { get; set; }
    public int EntitiesToUpdate { get; set; }
    /// <summary>
    ///     Blueprint-managed entities the update re-applies without changing an attribute (AB#5297).
    ///     Absent on services older than 3.4.126 - reads as 0.
    /// </summary>
    public int EntitiesUnchanged { get; set; }
    public int EntitiesToDelete { get; set; }
    public List<BlueprintConflictDto> Conflicts { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    /// <summary>
    ///     Attribute-level diff per entity counted in <see cref="EntitiesToUpdate" /> (AB#5297, AB#5308).
    ///     Values are text: scalars verbatim, records and lists as JSON. Absent on services older than
    ///     3.4.126 - reads as an empty list.
    /// </summary>
    public List<BlueprintEntityChangeDto> Changes { get; set; } = [];

    /// <summary>
    ///     Attributes whose non-empty tenant value the seed would blank (AB#6316, server AB#6315).
    ///     Summaries only, never values. Absent on older services - reads as an empty list.
    /// </summary>
    public List<BlueprintBlankedAttributeDto> BlankedAttributes { get; set; } = [];

    /// <summary>
    ///     Tenant-owned seed entities (<c>rtBlueprintLocked: false</c>) the update leaves untouched because
    ///     the tenant still holds them (AB#6454). Identity only, never values. Absent on older services -
    ///     reads as an empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedSkipped { get; set; } = [];

    /// <summary>
    ///     Tenant-owned seed entities the tenant deleted and the update does not bring back (AB#6454);
    ///     <see cref="BlueprintTenantOwnedEntityDto.EntityId" /> is <c>null</c>. Absent on older
    ///     services - reads as an empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedStaysDeleted { get; set; } = [];

    /// <summary>
    ///     Unedited tenant-owned seed entities that receive the changed seed content (server AB#8778): their compared content
    ///     equals what the installed version's seed wrote. Not in <c>Safe</c> mode. Identity only, never values. Absent on older services - reads as an
    ///     empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedRefreshed { get; set; } = [];

    /// <summary>
    ///     Tenant-owned seed entities for which the target version brings new seed content but whose unedited state is not
    ///     proven (server AB#8778): their content differs from the installed seed, or the comparison was not possible
    ///     (installed seed not readable, entity of another blueprint). Kept and also listed in
    ///     <see cref="TenantOwnedSkipped" />. Identity only, never values. Absent on older services - reads as an empty list.
    /// </summary>
    public List<BlueprintTenantOwnedEntityDto> TenantOwnedUpdateAvailable { get; set; } = [];

    /// <summary>
    ///     True when the CK models the update installs or raises would break at least one installed model (tenant
    ///     upgrade guard, AB#6871). On a dry run a real update would be refused with HTTP 409 unless it is forced. Absent
    ///     on older services - reads as <c>false</c>.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>
    ///     The CK models (full ids) judged as one set; empty when the update installs no CK model. Absent on older
    ///     services - reads as an empty list.
    /// </summary>
    public List<string> CkUpdateSet { get; set; } = [];

    /// <summary>
    ///     The installed models the CK update set would break (same entries as the library status, AB#6868): dependent,
    ///     update, kind, subject, code, resolve hint. Absent on older services - reads as an empty list.
    /// </summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];

    /// <summary>
    ///     Whether the update can be undone, with one reason per cause. <c>null</c> means <b>not known</b>, never "yes": the
    ///     service did not judge it, or it is older than the verdict. The null is always written, so a consumer that leaves
    ///     out nulls still says "not known".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public BlueprintReversibilityDto? Reversibility { get; set; }

    /// <summary>
    ///     Why the overwritten values cannot be saved. The update is then refused unless it runs with
    ///     <see cref="BlueprintSnapshotOptions.AllowWithout" />. <c>null</c>: no problem found, or an older service.
    /// </summary>
    public string? SnapshotError { get; set; }

    /// <summary>
    ///     Attributes whose old value is not saved and cannot be restored. Identity only, never values. Absent on older
    ///     services - reads as an empty list.
    /// </summary>
    public List<BlueprintNotRestorableAttributeDto> NotRestorable { get; set; } = [];
}

/// <summary>
///     A tenant-owned seed entity a blueprint update did not write (AB#6454): the tenant still holds it
///     (skipped) or deleted it (stays deleted). Identity only - tenant-owned entities may hold
///     credentials, so no attribute values travel.
/// </summary>
public class BlueprintTenantOwnedEntityDto
{
    /// <summary>Identity key of the seed entity: its well-known name, else its runtime id.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Construction-kit type of the entity.</summary>
    public string CkTypeId { get; set; } = string.Empty;

    /// <summary>Runtime id on the tenant; <c>null</c> for an entity the tenant deleted.</summary>
    public string? EntityId { get; set; }

    /// <summary>Well-known name of the entity, when the seed assigns one.</summary>
    public string? WellKnownName { get; set; }
}

public class BlueprintEntityChangeDto
{
    public string EntityId { get; set; } = string.Empty;
    public string? EntityWellKnownName { get; set; }
    public string? EntityDisplayName { get; set; }
    public string EntityCkTypeId { get; set; } = string.Empty;
    public List<BlueprintAttributeChangeDto> Attributes { get; set; } = [];
    public string? Note { get; set; }
}

public class BlueprintAttributeChangeDto
{
    public string AttributeName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

public class BlueprintConflictDto
{
    public string EntityId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? SuggestedResolution { get; set; }
}

public class BlueprintInstallationDto
{
    public string BlueprintId { get; set; } = string.Empty;
    public DateTime InstalledAt { get; set; }
    public DateTime LastUpdatedAt { get; set; }
    public bool IsDependency { get; set; }
    public List<string> ResolvedDependencies { get; set; } = [];
    public string? SeedDataChecksum { get; set; }
}

public class BlueprintUninstallResultDto
{
    public bool Success { get; set; }

    /// <summary>
    ///     AB#8966: true for a dry run (<c>IAssetServicesClient.PreviewUninstallBlueprintAsync</c>): nothing was
    ///     changed, the counts and lists say what the uninstall would do. False from services before AB#8966.
    /// </summary>
    public bool DryRun { get; set; }

    public string? UninstalledBlueprintId { get; set; }

    /// <summary>
    ///     Entities erased (in a dry run: that would be erased): locked entities of the blueprint and, since AB#8966, its
    ///     unedited, unreferenced tenant-owned seed entities.
    /// </summary>
    public int EntitiesDeleted { get; set; }

    /// <summary>AB#8966: the entities counted in <see cref="EntitiesDeleted" />. Empty from older services.</summary>
    public List<BlueprintUninstallDeletedEntityDto> DeletedEntities { get; set; } = [];

    /// <summary>
    ///     AB#8966: tenant-owned seed entities that stay in the tenant, with the reason. Empty from older services.
    /// </summary>
    public List<BlueprintTenantOwnedKeptEntityDto> TenantOwnedKept { get; set; } = [];

    public List<string> CascadedDependencies { get; set; } = [];
    public List<string> BlockingDependents { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
}

/// <summary>
///     AB#8966: an entity a blueprint uninstall erased (or, in a dry run, would erase). Identity only.
/// </summary>
public class BlueprintUninstallDeletedEntityDto : BlueprintTenantOwnedEntityDto
{
    /// <summary>True for a tenant-owned seed entity the tenant never edited; false for a locked entity.</summary>
    public bool TenantOwned { get; set; }
}

/// <summary>
///     AB#8966: a tenant-owned seed entity a blueprint uninstall keeps, with the reason. Identity only.
/// </summary>
public class BlueprintTenantOwnedKeptEntityDto : BlueprintTenantOwnedEntityDto
{
    /// <summary>
    ///     Why it is kept: <c>Edited</c>, <c>Referenced</c>, <c>NotComparable</c> or <c>EraseFailed</c>. A string, so a reason added later
    ///     reaches older clients unchanged.
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>For <c>Referenced</c>: the runtime ids of the entities that keep it.</summary>
    public List<string> ReferencedBy { get; set; } = [];
}

public class BlueprintCatalogRefreshResultDto
{
    public string CatalogName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
}

public class BlueprintCatalogRefreshResponseDto
{
    public List<BlueprintCatalogRefreshResultDto> Results { get; set; } = [];
}

/// <summary>
///     Result of <c>POST {tenantId}/v1/blueprints/validate</c> - a blueprint draft validated without installing it.
/// </summary>
public class BlueprintDraftValidationResponseDto
{
    /// <summary>True when no finding is an error.</summary>
    public bool IsValid { get; set; }

    /// <summary>Id of the blueprint (<c>Name-Version</c>) when the manifest could be read.</summary>
    public string? BlueprintId { get; set; }

    /// <summary>Number of all findings (the list is bounded).</summary>
    public int TotalFindings { get; set; }

    /// <summary>True when the list was cut.</summary>
    public bool Truncated { get; set; }

    /// <summary>The findings, errors first.</summary>
    public List<BlueprintDraftFindingDto> Findings { get; set; } = [];
}

/// <summary>One finding of the blueprint draft validation.</summary>
public class BlueprintDraftFindingDto
{
    /// <summary>Stable code of the construction kit message catalog (149-167).</summary>
    public int Code { get; set; }

    /// <summary><c>Error</c>, <c>FatalError</c>, <c>Warning</c> or <c>Info</c>.</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>File of the draft relative to the blueprint root, when known.</summary>
    public string? File { get; set; }

    /// <summary>CK model the finding is about, when known.</summary>
    public string? ModelId { get; set; }

    /// <summary>Human-readable text.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>The values of the message placeholders by name.</summary>
    public Dictionary<string, string> Parameters { get; set; } = [];
}
