namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
///     Request body that names one stored client or API resource secret, for
///     <c>POST {tenant}/v1/apiSecrets/{client|apiResource}/{id}/delete</c> and <c>.../lookup</c>. It travels in the body,
///     never in the URL.
/// </summary>
public class ApiSecretReferenceDto
{
    /// <summary>
    ///     The handle of the secret (<see cref="ApiSecretDto.Handle" />).
    /// </summary>
    public string? Handle { get; set; }

    /// <summary>
    ///     Deprecated: the stored value or the clear text of the secret. Identity services that issue handles also accept a
    ///     handle here.
    /// </summary>
    public string? ValueEncrypted { get; set; }

    /// <summary>
    ///     Never carries the handle or the value.
    /// </summary>
    public override string ToString() => nameof(ApiSecretReferenceDto);
}
