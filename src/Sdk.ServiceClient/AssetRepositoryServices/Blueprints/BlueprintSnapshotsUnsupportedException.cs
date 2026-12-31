using System.Net;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Blueprints;

/// <summary>
///     The asset repository has no endpoint for blueprint snapshots: it is older than this client and saves none.
/// </summary>
[Serializable]
public class BlueprintSnapshotsUnsupportedException : ServiceClientResultException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="httpStatusCode">The status of the answer (404 or 405)</param>
    /// <param name="inner">The failed call</param>
    public BlueprintSnapshotsUnsupportedException(HttpStatusCode httpStatusCode = HttpStatusCode.NotFound,
        Exception? inner = null) : base(
        "The asset repository does not offer blueprint snapshots. Update the platform; until then a blueprint update " +
        "saves no overwritten values.", httpStatusCode, inner)
    {
    }
}
