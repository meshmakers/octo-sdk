namespace Meshmakers.Octo.Communication.Contracts.DataTransferObjects;

/// <summary>
///     Represents a secret for an API.
/// </summary>
public class ApiSecretDto
{
    /// <summary>
    ///     Opaque handle that names the secret in lookup, update and delete (and in the <c>secretValue</c> parameter of the
    ///     <c>RemoveSecret</c> / <c>UpdateSecret</c> methods). The identity service returns it in every secret list and on
    ///     create; it is bound to the tenant and the owner and valid for one hour, so list again to get a fresh one.
    /// </summary>
    public string? Handle { get; set; }

    /// <summary>
    ///     The secret type (for example <c>SharedSecret</c>).
    /// </summary>
    public string? Type { get; set; }

    /// <summary>
    ///     Stored value of the secret. Identity services that issue <see cref="Handle" /> no longer return it (it is an
    ///     unsalted hash of the secret); use <see cref="Handle" />.
    /// </summary>
    public string? ValueEncrypted { get; set; }

    /// <summary>
    ///     Value of the secret in clear text.
    /// </summary>
    public string? ValueClearText { get; set; }

    /// <summary>
    ///     Expiration date of the secret.
    /// </summary>
    public DateTime? ExpirationDate { get; set; }

    /// <summary>
    ///     Description of the secret.
    /// </summary>
    public string? Description { get; set; }
}
