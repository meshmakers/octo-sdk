using System.Net;

namespace Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.CkModelCatalog;

/// <summary>
///     The asset repository has no endpoint for the index states (HTTP 404 without a body): it is older than this client.
///     Nothing is known about the indexes of the tenant.
/// </summary>
[Serializable]
public class CkIndexStatesUnsupportedException : ServiceClientResultException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="inner">The failed call</param>
    public CkIndexStatesUnsupportedException(Exception? inner = null) : base(
        "The asset repository does not offer the index states of a tenant. Update the platform; the state of the " +
        "indexes is not known.", HttpStatusCode.NotFound, inner)
    {
    }
}
