namespace Meshmakers.Octo.Sdk.ServiceClient.AiServices;

/// <summary>
///     Client proxy for the OctoMesh AI Adapter service. Phase 1 surface is just the
///     enable / disable lifecycle — session and quota operations live behind the SignalR hub
///     and the tenant-scoped REST API which are not yet covered by the SDK client.
/// </summary>
public interface IAiServicesClient : IServiceClient
{
    /// <summary>
    ///     Enables the AI Adapter for a tenant. The Communication Controller must already be
    ///     enabled on the same tenant — the AI service's CK model has a hard dependency on
    ///     System.Communication and the server returns HTTP 409 otherwise.
    /// </summary>
    /// <param name="tenantId">The id of the tenant.</param>
    Task EnableAsync(string tenantId);

    /// <summary>
    ///     Disables the AI Adapter for a tenant. The seeded AgentConfig / QuotaLimit and the
    ///     System.Ai CK model are not removed — re-enabling is idempotent.
    /// </summary>
    /// <param name="tenantId">The id of the tenant.</param>
    Task DisableAsync(string tenantId);

    /// <summary>
    ///     Registers the Claude subscription credential of the route tenant in its full shape
    ///     (<c>POST {tenantId}/v1/credentials/register</c>) and returns the new lease snapshot. Requires an
    ///     authenticated tenant-scoped client (<see cref="AiServiceClientOptions.TenantId" /> must be set);
    ///     the bearer token needs the <c>octo_api</c> scope. A second call replaces the lease and raises its
    ///     generation. The tokens travel only in the request body; the response carries no secret.
    /// </summary>
    /// <param name="request">The credential in full shape.</param>
    Task<CredentialsStatusDto> RegisterCredentialsAsync(RegisterCredentialsRequestDto request);

    /// <summary>
    ///     Returns the current lease snapshot for the route tenant. Returns a DTO with
    ///     <c>Status="NoLease"</c> when the tenant has never registered a subscription —
    ///     that's the initial state, not an error. Requires an authenticated tenant-scoped
    ///     client (<see cref="AiServiceClientOptions.TenantId" /> must be set).
    /// </summary>
    Task<CredentialsStatusDto> GetCredentialsStatusAsync();

    /// <summary>
    ///     Marks the route tenant's lease as <c>Revoked</c>. The ciphertext is kept for
    ///     audit so an operator can still inspect what was registered, but new sessions
    ///     refuse to start. Requires an authenticated tenant-scoped client.
    /// </summary>
    Task<CredentialsStatusDto> RevokeCredentialsAsync();

    /// <summary>
    ///     Reads key source, monthly LLM cap and spend (current and previous UTC month) of the client's own tenant
    ///     (<c>{tenant}/v1/aiSpend</c>). Read-only; a token of another tenant is refused.
    /// </summary>
    Task<AiSpendReportDto> GetAiSpendAsync();

    /// <summary>
    ///     Lists the caps of all tenants that have one (<c>system/v1/aiSpendCaps</c>). Needs a system-tenant token with the
    ///     role <c>AiBudgetAdmin</c> and full API access.
    /// </summary>
    Task<IReadOnlyList<AiSpendReportDto>> ListAiSpendCapsAsync();

    /// <summary>Reads cap and spend of a tenant as platform admin (role <c>AiBudgetAdmin</c>, system tenant).</summary>
    /// <param name="tenantId">Tenant whose cap is read.</param>
    Task<AiSpendReportDto> GetAiSpendCapAsync(string tenantId);

    /// <summary>
    ///     Sets key source and monthly cap of a tenant (role <c>AiBudgetAdmin</c>, system tenant). Every change writes an
    ///     audit record with old and new value, who and why; it takes effect in the gateway within at most 60 seconds.
    /// </summary>
    /// <param name="tenantId">Tenant whose cap is set; must exist.</param>
    /// <param name="request">New cap, key source and reason.</param>
    Task<AiSpendCapChangeDto> SetAiSpendCapAsync(string tenantId, SetAiSpendCapRequestDto request);

    /// <summary>Reads the newest audit records of a tenant's cap changes (role <c>AiBudgetAdmin</c>, system tenant).</summary>
    /// <param name="tenantId">Tenant.</param>
    /// <param name="limit">Most records (1..500).</param>
    Task<IReadOnlyList<AiSpendCapAuditDto>> GetAiSpendCapAuditAsync(string tenantId, int limit = 50);

    /// <summary>
    ///     Gives a tenant the cluster's default monthly LLM cap on the central key, once
    ///     (<c>POST system/v1/aiSpendCaps/{tenantId}/starterDefault</c>, AB#9572). Needs a system-tenant token with the role
    ///     <c>TenantManagement</c> and full access. The request carries no amount (the cluster configuration decides it);
    ///     the service only creates a missing entry and never changes an existing one, and writes nothing when no default
    ///     is configured. The answer's <see cref="StarterSpendCapResultDto.Outcome" /> says which case applied.
    /// </summary>
    /// <param name="tenantId">Tenant that gets the default cap; must exist.</param>
    Task<StarterSpendCapResultDto> ApplyStarterDefaultSpendCapAsync(string tenantId);

    /// <summary>
    ///     Sets the verification status of a knowledge page of the client's tenant as the signed-in curator (AB#10849):
    ///     <c>POST {tenantId}/v1/knowledgePages/{slug}/status</c>. The AI service admits only a person's own token of the
    ///     tenant with the role <c>KnowledgeCurator</c> (403 otherwise), appends a page version with the same content and
    ///     answers 404 for an unknown page and 409 when <see cref="SetKnowledgePageStatusRequestDto.ExpectedVersion" /> is
    ///     stale. A refusal throws <see cref="ServiceClientResultException" /> with the ProblemDetails body.
    /// </summary>
    /// <param name="slug">Slug of the page (its well-known name).</param>
    /// <param name="request">Status, note and the reviewed version.</param>
    Task<KnowledgePageStatusDto> SetKnowledgePageStatusAsync(string slug, SetKnowledgePageStatusRequestDto request);
}
