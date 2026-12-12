namespace Meshmakers.Octo.Sdk.ServiceClient.AiServices;

/// <summary>
///     Body of <c>POST {tenantId}/v1/knowledgePages/{slug}/status</c> of the AI service (AB#10849): the knowledge curator
///     channel, the only path on which a person changes a knowledge page since System.Ai 4.23.0.
/// </summary>
public sealed class SetKnowledgePageStatusRequestDto
{
    /// <summary>New status: <c>Draft</c>, <c>InReview</c>, <c>Verified</c> or <c>Rejected</c>.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Why (stored as the change note of the new version, at most 500 characters); optional.</summary>
    public string? Note { get; set; }

    /// <summary>The page version the person reviewed; the service refuses the change with 409 when the page moved on.</summary>
    public int? ExpectedVersion { get; set; }
}

/// <summary>Answer of a status change: the page and the version that records it.</summary>
public sealed class KnowledgePageStatusDto
{
    /// <summary>Slug of the page.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>The status now set.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>The page's new current version.</summary>
    public int Version { get; set; }

    /// <summary>Well-known name of the new version (<c>&lt;slug&gt;@t&lt;n&gt;</c>).</summary>
    public string VersionName { get; set; } = string.Empty;
}
