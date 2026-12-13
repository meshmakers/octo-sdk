namespace Meshmakers.Octo.Sdk.ServiceClient.BotServices;

/// <summary>
///     Raised by <see cref="IBotServicesClient" /> when a call goes to the deprecated job API <c>system/v1/jobs</c>
///     of the bot service (REST wave <c>BotJobs1</c>, AB#10948): the job status read, which has no replacement
///     for every job type yet, or a download that fell back from the tenant route because the service does not offer it.
///     A caller logs it once, so a deprecated call is visible before the endpoint is removed.
/// </summary>
public sealed class BotDeprecatedEndpointEventArgs : EventArgs
{
    /// <summary>
    ///     Creates the event data.
    /// </summary>
    /// <param name="endpoint">The deprecated endpoint as method and route template, e.g. <c>GET system/v1/jobs</c>.</param>
    /// <param name="reason">Why the deprecated endpoint was called.</param>
    public BotDeprecatedEndpointEventArgs(string endpoint, string reason)
    {
        Endpoint = endpoint;
        Reason = reason;
    }

    /// <summary>
    ///     The deprecated endpoint as method and route template (never a tenant or a job id).
    /// </summary>
    public string Endpoint { get; }

    /// <summary>
    ///     Why the deprecated endpoint was called.
    /// </summary>
    public string Reason { get; }

    /// <summary>
    ///     The text a caller logs: the endpoint, that it is deprecated and why it was used.
    /// </summary>
    public override string ToString() =>
        $"{Endpoint} is deprecated (bot REST wave BotJobs1, see {DocumentationLink}); {Reason}";

    /// <summary>
    ///     Documentation of the asynchronous methods that replace the job API.
    /// </summary>
    public const string DocumentationLink =
        "https://docs.meshmakers.cloud/docs/technologyGuide/dataAccess/reference/backupRestore#async-methods";
}
