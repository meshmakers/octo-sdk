using System.Text.Json.Serialization;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;

/// <summary>
///     The states of a declared index. The service sends and accepts the first three; the other two are the readable form
///     of a <c>null</c> state (<see cref="CkIndexStateItemDto.EffectiveState" />).
/// </summary>
public static class CkIndexStateNames
{
    /// <summary>The database holds the index.</summary>
    public const string Applied = "applied";

    /// <summary>The last build of the index failed.</summary>
    public const string Failed = "failed";

    /// <summary>The database does not hold the index and no failure is recorded.</summary>
    public const string Missing = "missing";

    /// <summary>The indexes of a collection could not be read, so the state cannot be told.</summary>
    public const string Unknown = "unknown";

    /// <summary>No collection stores the type, so there is nothing to index yet.</summary>
    public const string NoCollection = "noCollection";
}

/// <summary>
///     Result of <c>GET {tenantId}/v1/Models/IndexStates</c>: which indexes the CK types of a tenant declare and whether
///     the database holds them. The counts cover every selected type, also the indexes a state filter leaves out of
///     <see cref="Items" />.
/// </summary>
public class CkIndexStatesResponseDto
{
    /// <summary>
    ///     Number of selected types that were evaluated; only types of <c>Available</c> models are. 0 means that nothing was
    ///     checked: the model or type of the request is misspelled, or its model is not <c>Available</c>. Never read it as a
    ///     tenant without a problem.
    /// </summary>
    public int EvaluatedTypeCount { get; set; }

    /// <summary>Number of declared indexes whose last build failed.</summary>
    public int FailedCount { get; set; }

    /// <summary>Number of declared indexes the database does not hold, without a recorded failure.</summary>
    public int MissingCount { get; set; }

    /// <summary>
    ///     Number of declared indexes without a known state because the indexes of a collection could not be read. An index
    ///     that is already failed or missing because of another collection is not counted here, so 0 alone does not prove
    ///     that every collection was read; see <see cref="CkIndexStateItemDto.HasUnreadCollection" />.
    /// </summary>
    public int UnknownCount { get; set; }

    /// <summary>The declared indexes in the requested states, ordered by type.</summary>
    public List<CkIndexStateItemDto> Items { get; set; } = [];
}

/// <summary>An index a CK type declares, with its state over all collections that need it.</summary>
public class CkIndexStateItemDto
{
    /// <summary>The model of the type, for example <c>Energy-2.1.0</c>.</summary>
    public string CkModelId { get; set; } = string.Empty;

    /// <summary>The declaring type without versions, for example <c>Energy/MeteringPoint</c>.</summary>
    public string CkTypeId { get; set; } = string.Empty;

    /// <summary>
    ///     Name of the index in the database, or the name it gets when it is built; <c>null</c> when no collection needs it.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>Kind of the index: <c>ascending</c>, <c>text</c>, <c>unique</c> or <c>uniqueNotDeleted</c>.</summary>
    public string IndexType { get; set; } = string.Empty;

    /// <summary>The attribute paths as the model declares them.</summary>
    public List<string> Fields { get; set; } = [];

    /// <summary>Whether the index prevents duplicates.</summary>
    public bool IsUnique { get; set; }

    /// <summary>
    ///     The worst state over the collections: applied, failed or missing; <c>null</c> when it cannot be told: no
    ///     collection stores the type (<see cref="CollectionCount" /> is 0), or the indexes of a collection could not be read.
    /// </summary>
    public string? State { get; set; }

    /// <summary>
    ///     Error of the last failed build, without entity values. Display only, never parse it. An applied index has one when
    ///     its rebuild into the current shape failed.
    /// </summary>
    public string? ErrorText { get; set; }

    /// <summary>When the state was recorded (UTC); <c>null</c> for a missing index.</summary>
    public DateTime? RecordedAt { get; set; }

    /// <summary>Number of collections that need the index.</summary>
    public int CollectionCount { get; set; }

    /// <summary>The collections where the index is not applied.</summary>
    public List<CkIndexStateCollectionDto> AffectedCollections { get; set; } = [];

    /// <summary>
    ///     <see cref="State" />, with <see cref="CkIndexStateNames.Unknown" /> or <see cref="CkIndexStateNames.NoCollection" />
    ///     instead of <c>null</c>. Computed by the client, not part of the answer.
    /// </summary>
    [JsonIgnore]
    public string EffectiveState =>
        State ?? (CollectionCount > 0 ? CkIndexStateNames.Unknown : CkIndexStateNames.NoCollection);

    /// <summary>
    ///     True when the indexes of a collection that needs this index could not be read, whatever <see cref="State" /> says.
    ///     Computed by the client, not part of the answer.
    /// </summary>
    [JsonIgnore]
    public bool HasUnreadCollection =>
        CollectionCount > 0 && (State == null || AffectedCollections.Exists(c => c.State == null));
}

/// <summary>State of a declared index in one collection.</summary>
public class CkIndexStateCollectionDto
{
    /// <summary>The database collection.</summary>
    public string CollectionName { get; set; } = string.Empty;

    /// <summary>Name of the index in the collection, or the name it gets when it is built.</summary>
    public string IndexName { get; set; } = string.Empty;

    /// <summary>
    ///     State in this collection: applied, failed or missing; <c>null</c> when its indexes could not be read.
    /// </summary>
    public string? State { get; set; }

    /// <summary>See <see cref="CkIndexStateItemDto.ErrorText" />.</summary>
    public string? ErrorText { get; set; }

    /// <summary>See <see cref="CkIndexStateItemDto.RecordedAt" />.</summary>
    public DateTime? RecordedAt { get; set; }
}
