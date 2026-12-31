using System.Net;
using System.Text.Json;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Blueprints;

/// <summary>
///     The asset repository stopped a blueprint update or install because of the snapshot of the overwritten values:
///     HTTP 409 with one of the codes below. <see cref="Detail" /> says whether something was changed.
/// </summary>
[Serializable]
public class BlueprintSnapshotException : ServiceClientResultException
{
    /// <summary>Another update of the same blueprint runs on the tenant.</summary>
    public const string UpdateRunning = "BLUEPRINT_UPDATE_RUNNING";

    /// <summary>The snapshot is larger than the limit of the installation.</summary>
    public const string SnapshotTooLarge = "BLUEPRINT_SNAPSHOT_TOO_LARGE";

    /// <summary>The overwritten values could not be read or saved.</summary>
    public const string SnapshotFailed = "BLUEPRINT_SNAPSHOT_FAILED";

    /// <summary>Creates the exception.</summary>
    /// <param name="code">One of the codes of this class</param>
    /// <param name="blueprintId">The blueprint of the call</param>
    /// <param name="detail">English explanation of the service</param>
    public BlueprintSnapshotException(string code, string? blueprintId, string? detail)
        : base(MessageOf(code, detail), HttpStatusCode.Conflict)
    {
        Code = code;
        BlueprintId = blueprintId;
        Detail = detail;
    }

    /// <summary>The stable error code.</summary>
    public string Code { get; }

    /// <summary>The blueprint of the call (full id).</summary>
    public string? BlueprintId { get; }

    /// <summary>English explanation of the service: what went wrong and whether something was changed.</summary>
    public string? Detail { get; }

    /// <summary>
    ///     Reads a failed call; <c>null</c> when it is another failure, also another 409 such as
    ///     <c>CK_UPGRADE_BLOCKED</c>, so the caller falls back to the generic error.
    /// </summary>
    internal static BlueprintSnapshotException? TryParse(HttpStatusCode statusCode, string? content)
    {
        if (statusCode != HttpStatusCode.Conflict || string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            return Read(root, "code") is (UpdateRunning or SnapshotTooLarge or SnapshotFailed) and var code
                ? new BlueprintSnapshotException(code, Read(root, "blueprintId"), Read(root, "detail"))
                {
                    ResponseContent = content
                }
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Read(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // The service usually starts the detail with the code.
    private static string MessageOf(string code, string? detail) =>
        string.IsNullOrWhiteSpace(detail) ? code :
        detail.Contains(code, StringComparison.Ordinal) ? detail : $"{code}: {detail}";
}
