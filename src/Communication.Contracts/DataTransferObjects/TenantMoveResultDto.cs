namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
///     Answer of <c>POST {tenantId}/v1/tenants/move</c> (AB#9631): the plan of a dry run or the result of a move of a
///     tenant under another parent. The tenant's database is never dropped, renamed or written by a move.
/// </summary>
public class TenantMoveResultDto
{
    /// <summary>True when nothing was written (dry run).</summary>
    public bool DryRun { get; set; }

    /// <summary>True when the move is committed.</summary>
    public bool Moved { get; set; }

    /// <summary>The moved tenant.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>The parent before the move (the system tenant id for a top-level tenant).</summary>
    public string OldParentTenantId { get; set; } = string.Empty;

    /// <summary>The parent after the move.</summary>
    public string NewParentTenantId { get; set; } = string.Empty;

    /// <summary>The registry writes of the move, in the order they run.</summary>
    public List<TenantMoveRegistryChangeDto> RegistryChanges { get; set; } = [];

    /// <summary>
    ///     Tenants that are ancestors of the tenant before the move and are not after it, nearest first (the system tenant
    ///     stays an ancestor and is never listed).
    /// </summary>
    public List<string> FormerAncestors { get; set; } = [];

    /// <summary>The tenant and its registered descendants: they all move with it.</summary>
    public List<string> MovedTenantIds { get; set; } = [];

    /// <summary>
    ///     Identity providers and mirrored clients in the moved tenants that name a former ancestor. The move does not
    ///     change them; <see cref="TenantMoveAffectedLinkDto.Effect" /> says per item what happens to it.
    /// </summary>
    public List<TenantMoveAffectedLinkDto> AffectedLinks { get; set; } = [];

    /// <summary>
    ///     Moved tenants whose identity providers and clients could not be read, so the list above may be incomplete for
    ///     them (empty in the normal case).
    /// </summary>
    public List<string> UncheckedTenantIds { get; set; } = [];

    /// <summary>
    ///     Client mirrors that a former ancestor still tracks in the moved tenants (its <c>ClientMirror</c> rows). While
    ///     this list is not empty the move is refused with <see cref="TenantMoveProblemCodes.MirroredClientsTracked" />;
    ///     a dry run lists them. Unprovision each in a context of its tracking tenant first
    ///     (<c>UnprovisionClientFromTenant -id &lt;clientId&gt; -ctid &lt;tenantId&gt;</c>).
    /// </summary>
    public List<TenantMoveTrackedMirrorDto> TrackedMirrors { get; set; } = [];

    /// <summary>One-line summary.</summary>
    public string? Summary { get; set; }
}

/// <summary>A client mirror a former ancestor tracks in a moved tenant; it blocks the move.</summary>
public class TenantMoveTrackedMirrorDto
{
    /// <summary>The client id (the same in the tracking tenant and in the tenant it is mirrored into).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>The former ancestor that provisioned the mirror and tracks it.</summary>
    public string TrackingTenantId { get; set; } = string.Empty;

    /// <summary>The tenant in the moved subtree the client is mirrored into.</summary>
    public string TenantId { get; set; } = string.Empty;
}

/// <summary>One registry write of a tenant move.</summary>
public class TenantMoveRegistryChangeDto
{
    /// <summary>The tenant whose registry is written (the system tenant for the platform registry).</summary>
    public string RegistryTenantId { get; set; } = string.Empty;

    /// <summary><c>update</c>, <c>insert</c> or <c>delete</c>.</summary>
    public string Change { get; set; } = string.Empty;

    /// <summary>One line for humans.</summary>
    public string Description { get; set; } = string.Empty;
}

/// <summary>
///     An identity provider or mirrored client in a moved tenant that relies on a tenant which is no longer an ancestor
///     after the move.
/// </summary>
public class TenantMoveAffectedLinkDto
{
    /// <summary>Kind of the provider type: <c>OctoTenantIdentityProvider</c>.</summary>
    public const string OctoTenantIdentityProviderType = "OctoTenantIdentityProvider";

    /// <summary>Kind of a client mirrored from an ancestor: <c>MirroredClient</c>.</summary>
    public const string MirroredClientType = "MirroredClient";

    /// <summary>The tenant the item lives in (the moved tenant or one of its descendants).</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary><see cref="OctoTenantIdentityProviderType" /> or <see cref="MirroredClientType" />.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>The runtime id of the item.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Its name (identity provider name or client id).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The former ancestor it names.</summary>
    public string FormerAncestorTenantId { get; set; } = string.Empty;

    /// <summary>What happens to it after the move (the move does not change it).</summary>
    public string Effect { get; set; } = string.Empty;
}

/// <summary>
///     Values of the <c>code</c> member of a refused or failed tenant move (AB#9631; problem details,
///     <c>application/problem+json</c>, with <c>code</c>, <c>message</c> and <c>step</c>). The codes are language-neutral
///     and stable; clients branch on them, the English message is for humans.
/// </summary>
public static class TenantMoveProblemCodes
{
    /// <summary><c>400</c>: the tenant to move is the system tenant.</summary>
    public const string SystemTenant = "TenantMoveSystemTenant";

    /// <summary><c>400</c>: the new parent is the tenant itself.</summary>
    public const string TargetIsTenant = "TenantMoveTargetIsTenant";

    /// <summary><c>409</c>: the new parent is a descendant of the tenant.</summary>
    public const string Cycle = "TenantMoveCycle";

    /// <summary><c>409</c>: the new parent already is the tenant's parent.</summary>
    public const string AlreadyChild = "TenantMoveAlreadyChild";

    /// <summary><c>404</c> (system tenant only): the tenant to move is not registered.</summary>
    public const string TenantNotFound = "TenantMoveTenantNotFound";

    /// <summary><c>404</c> (system tenant only): the new parent is not registered.</summary>
    public const string NewParentNotFound = "TenantMoveNewParentNotFound";

    /// <summary>
    ///     <c>403</c>: the calling tenant does not administer the current or the new parent, or one of them does not exist
    ///     (one answer for both).
    /// </summary>
    public const string TenantManagementRequired = "TenantManagementRequired";

    /// <summary><c>409</c>: the tenant's database is owned by another OctoMesh instance.</summary>
    public const string OwnedByAnotherInstance = "TenantMoveOwnedByAnotherInstance";

    /// <summary><c>409</c>: the tenant is a scratch tenant whose record names its current parent.</summary>
    public const string ScratchTenant = "TenantMoveScratchTenant";

    /// <summary>
    ///     <c>409</c>: a former ancestor still tracks client mirrors in the moved tenants; nothing was written. The
    ///     problem details carry them in <c>mirrors</c> (<c>clientId</c>, <c>trackingTenantId</c>, <c>tenantId</c>) and the
    ///     message names each. Unprovision them in the former ancestor first.
    /// </summary>
    public const string MirroredClientsTracked = "TenantMoveMirroredClientsTracked";

    /// <summary><c>409</c>: a registry row the move read changed concurrently; nothing was written.</summary>
    public const string ConcurrentChange = "TenantMoveConcurrentChange";

    /// <summary><c>500</c>: a step failed; nothing was written. <c>step</c> names it.</summary>
    public const string Failed = "TenantMoveFailed";

    /// <summary><c>500</c>: the commit did not report its outcome and the registry could not be read back.</summary>
    public const string OutcomeUnknown = "TenantMoveOutcomeUnknown";
}
