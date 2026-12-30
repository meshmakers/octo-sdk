// ReSharper disable UnusedAutoPropertyAccessor.Global
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
using System.Text.Json.Serialization;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;

public class CkModelCatalogDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class CkModelCatalogItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CatalogName { get; set; } = string.Empty;
}

public class CkModelCatalogListResponseDto
{
    public List<CkModelCatalogItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; }
}

public class ImportFromCatalogRequestDto
{
    public string CatalogName { get; set; } = string.Empty;
    public string ModelId { get; set; } = string.Empty;

    /// <summary>
    ///     AB#6870: override of the tenant upgrade guard. <c>false</c> (default): an import that would break an
    ///     installed model is refused with HTTP 409 <c>CK_UPGRADE_BLOCKED</c> (<see cref="CkUpgradeBlockedException" />)
    ///     and nothing is imported. <c>true</c>: import anyway (the service logs the blockers and the caller at WARN).
    ///     Requires the data model management policy, like the import itself. Ignored by the read-only calls.
    /// </summary>
    public bool ForceBreakingUpdate { get; set; }
}

public class ImportFromCatalogBatchRequestDto
{
    public string CatalogName { get; set; } = string.Empty;
    public List<string> ModelIds { get; set; } = [];

    /// <summary>
    ///     AB#6870: override of the tenant upgrade guard. <c>false</c> (default): an import that would break an
    ///     installed model is refused with HTTP 409 <c>CK_UPGRADE_BLOCKED</c> (<see cref="CkUpgradeBlockedException" />)
    ///     and nothing is imported. <c>true</c>: import anyway (the service logs the blockers and the caller at WARN).
    ///     Requires the data model management policy, like the import itself. The whole set is judged together and refused as a whole.
    /// </summary>
    public bool ForceBreakingUpdate { get; set; }
}

public class BatchImportResponseDto
{
    public string JobId { get; set; } = string.Empty;
}

public class CkModelLibraryStatusItemDto
{
    public string Name { get; set; } = string.Empty;
    public string? InstalledVersion { get; set; }
    public string? ModelState { get; set; }

    /// <summary>
    ///     AB#6674: why the installed model is <c>ResolveFailed</c> - plain English text naming models, versions, ranges
    ///     and pins; <c>null</c> otherwise (also against an asset repository that predates the field). Display only,
    ///     never parse it.
    /// </summary>
    public string? ResolveFailedReason { get; set; }

    public List<string> Dependencies { get; set; } = [];
    public string? CatalogVersion { get; set; }
    public bool HasUpdate { get; set; }
    public bool NeedsAction { get; set; }
    public string? CatalogName { get; set; }
    public string? FullModelId { get; set; }
    public bool IsServiceManaged { get; set; }
    public bool IsCompatible { get; set; } = true;
    public string? IncompatibilityReason { get; set; }

    /// <summary>
    ///     AB#6868 (tenant upgrade guard, read-only): true when importing the offered catalog version
    ///     (<see cref="CatalogVersion" />) would break an installed model. A blocked row keeps <see cref="HasUpdate" />
    ///     <c>true</c> and has <see cref="NeedsAction" /> <c>false</c>. <c>false</c> against an asset repository that
    ///     predates the member.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>
    ///     AB#6868: why the row is blocked (empty when <see cref="IsBlocked" /> is <c>false</c>), one entry per
    ///     installed model and pin the update would break.
    /// </summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];

    /// <summary>
    ///     AB#6868: true when the installed model declares dependency ranges (range-retaining, CK language 2); false for
    ///     an exact-pinned classic model, a catalog-only row, or an asset repository that predates the member.
    /// </summary>
    public bool IsRangeRetaining { get; set; }

    /// <summary>
    ///     Number of indexes the types of the installed model declare whose last build failed. Information only: it changes
    ///     neither <see cref="ModelState" /> nor <see cref="NeedsAction" />. <c>null</c> means not known, never "none": the
    ///     model is not installed or not <c>Available</c>, the indexes could not be read, or the asset repository predates
    ///     the member. The null is always written, so a consumer that leaves out nulls still says "not known".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? FailedIndexCount { get; set; }

    /// <summary>
    ///     Number of indexes the types of the installed model declare and the database does not hold, without a recorded
    ///     failure. <c>null</c> as for <see cref="FailedIndexCount" />.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? MissingIndexCount { get; set; }
}

/// <summary>
///     AB#6868: one reason why an installed model would break if an offered update were imported (tenant upgrade
///     guard, AB#6867). Language-neutral data (<see cref="Code" />, <see cref="Dependent" />, <see cref="Update" />,
///     <see cref="Subject" />) plus an English <see cref="Message" /> for clients that do not localize.
/// </summary>
public class CkUpgradeBlockerDto
{
    /// <summary>The model that would break, full id (for example <c>EnergyCommunity.Registration-2.8.0</c>).</summary>
    public string Dependent { get; set; } = string.Empty;

    /// <summary>The model of the update that causes it, full id (for example <c>Basic-2.5.0</c>).</summary>
    public string Update { get; set; } = string.Empty;

    /// <summary>
    ///     Blocker kind: <c>ExactPin</c>, <c>FloorNotMet</c>, <c>RangeNotSatisfied</c>, <c>ElementRemoved</c>,
    ///     <c>ElementChanged</c>, <c>ElementBecameInternal</c> or <c>NameCollision</c>. New kinds may appear.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>The pin (<c>Basic-2.4.0</c>), range or element / member the blocker is about.</summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>Stable code per kind, for example <c>CK_UPGRADE_EXACT_PIN</c>.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>English explanation, for example <c>exact pin Basic-2.4.0: Basic-2.5.0 replaces it</c>.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>True when <see cref="Dependent" /> is itself a model of the evaluated update set.</summary>
    public bool DependentIsInUpdateSet { get; set; }

    /// <summary>
    ///     A newer catalog version of the dependent (for example <c>EnergyCommunity.Registration-2.10.0</c>) that was
    ///     proven to resolve this blocker together with the update; <c>null</c> when none is offered or none was proven.
    /// </summary>
    public string? SuggestedDependentUpdate { get; set; }

    /// <summary>
    ///     Human-readable next step when <see cref="SuggestedDependentUpdate" /> is set, for example
    ///     <c>update EnergyCommunity.Registration to 2.10.0 first</c>; <c>null</c> otherwise.
    /// </summary>
    public string? ResolveHint { get; set; }
}

public class CkModelLibraryStatusResponseDto
{
    public List<CkModelLibraryStatusItemDto> Items { get; set; } = [];
    public int ModelsNeedingActionCount { get; set; }
}

public class DependencyResolutionItemDto
{
    public string ModelId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string RequiredVersion { get; set; } = string.Empty;
    public string? InstalledVersion { get; set; }
    public string Action { get; set; } = string.Empty;
    public List<DependencyResolutionItemDto> Dependencies { get; set; } = [];
}

public class DependencyResolutionResponseDto
{
    public DependencyResolutionItemDto RootModel { get; set; } = null!;

    /// <summary>
    ///     AB#6870: true when importing the models of this tree that need an install or update would break an installed model (tenant upgrade guard, the same judgement that
    ///     refuses the import with 409). <c>false</c> against an asset repository that predates the member.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>AB#6870: why the import is blocked (empty when <see cref="IsBlocked" /> is <c>false</c>).</summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];
}

public class BatchDependencyResolutionResponseDto
{
    public List<string> ModelsToImport { get; set; } = [];
    public List<DependencyResolutionResponseDto> DependencyTrees { get; set; } = [];

    /// <summary>
    ///     AB#6870: true when importing <see cref="ModelsToImport" /> as one update set would break an installed model (tenant upgrade guard, the same judgement that
    ///     refuses the import with 409). <c>false</c> against an asset repository that predates the member.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>AB#6870: why the import is blocked (empty when <see cref="IsBlocked" /> is <c>false</c>).</summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];
}

public class UpgradeCheckResponseDto
{
    public string ModelName { get; set; } = string.Empty;
    public string? InstalledVersion { get; set; }
    public string TargetVersion { get; set; } = string.Empty;
    public bool UpgradeNeeded { get; set; }
    public bool MigrationPathAvailable { get; set; }
    public bool HasBreakingChanges { get; set; }
    public string? ErrorMessage { get; set; }

    /// <summary>
    ///     AB#6868: true when importing the target version would break an installed model (tenant upgrade guard,
    ///     read-only). Independent of <see cref="HasBreakingChanges" />, which judges the model's own migration.
    ///     <c>false</c> against an asset repository that predates the member.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>AB#6868: the installed models the target version would break (empty when not blocked).</summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];
}

/// <summary>
///     AB#8492: result of <c>POST {tenantId}/v1/Models/ValidateCk</c> - a CK model draft validated against the models
///     installed in the tenant without importing it.
/// </summary>
public class CkModelValidationResponseDto
{
    /// <summary>True when the draft has no error. Blockers do not make it invalid (see <see cref="IsBlocked" />).</summary>
    public bool IsValid { get; set; }

    /// <summary>Id of the model (<c>Name-Version</c>) when the draft could be read that far.</summary>
    public string? ModelId { get; set; }

    /// <summary><c>Source</c> (zipped <c>ConstructionKit/</c> folder, compiled on the server) or <c>Compiled</c>.</summary>
    public string? SourceKind { get; set; }

    /// <summary>The errors; empty when valid.</summary>
    public List<CkModelValidationMessageDto> Errors { get; set; } = [];

    /// <summary>Warnings and infos of the compiler; they do not make the draft invalid.</summary>
    public List<CkModelValidationMessageDto> Warnings { get; set; } = [];

    /// <summary>
    ///     True when importing the draft would break an installed model (tenant upgrade guard); the import then refuses
    ///     with 409 <c>CK_UPGRADE_BLOCKED</c> unless forced.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>The installed models the import would break (empty when not blocked).</summary>
    public List<CkUpgradeBlockerDto> Blockers { get; set; } = [];
}

/// <summary>AB#8492: one finding of the CK model validation.</summary>
public class CkModelValidationMessageDto
{
    /// <summary>Stable message number of the construction kit message catalog (tools branch on it, not on the text).</summary>
    public int MessageNumber { get; set; }

    /// <summary><c>Error</c>, <c>FatalError</c>, <c>Warning</c> or <c>Info</c>.</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>File of the draft the finding belongs to, relative to the <c>ConstructionKit/</c> folder (e.g. <c>types/pump.yaml</c>), when known.</summary>
    public string? File { get; set; }

    /// <summary>CK element path the finding belongs to (e.g. <c>MyModel/Pump-1.FlowRate</c>), when known.</summary>
    public string? ElementPath { get; set; }

    /// <summary>Human-readable text; may be reworded.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>The values of the message placeholders by name (machine-readable contract of the message).</summary>
    public Dictionary<string, string> Parameters { get; set; } = [];
}
