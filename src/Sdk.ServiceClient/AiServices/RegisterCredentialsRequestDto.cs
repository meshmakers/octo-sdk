namespace Meshmakers.Octo.Sdk.ServiceClient.AiServices;

/// <summary>
///     Body of <c>POST {tenantId}/v1/credentials/register</c>: a Claude subscription credential in the
///     full shape the AI service's workspace materializer needs (AB#10676). Holds secrets:
///     <see cref="ToString" /> never prints a token, and callers must not log the instance.
/// </summary>
public sealed class RegisterCredentialsRequestDto
{
    /// <summary>OAuth access token of the Claude subscription login. Secret.</summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>OAuth refresh token of the Claude subscription login. Secret.</summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>UTC expiry of the access token.</summary>
    public DateTime AccessExpiresAt { get; set; }

    /// <summary>UTC expiry of the refresh token.</summary>
    public DateTime RefreshExpiresAt { get; set; }

    /// <summary>OAuth scopes, comma-separated (for example <c>user:inference,user:profile,user:sessions:claude_code</c>).</summary>
    public string? Scopes { get; set; }

    /// <summary>Subscription type of the login (for example <c>max</c>).</summary>
    public string? SubscriptionType { get; set; }

    /// <summary>Rate-limit tier of the login.</summary>
    public string? RateLimitTier { get; set; }

    /// <summary>Trusted-device token of the login, when Claude Code stored one. Secret.</summary>
    public string? TrustedDeviceToken { get; set; }

    /// <summary>Describes the request without any secret.</summary>
    public override string ToString() =>
        $"RegisterCredentialsRequest(accessExpiresAt={AccessExpiresAt:O}, refreshExpiresAt={RefreshExpiresAt:O}, " +
        $"scopes={Scopes}, subscriptionType={SubscriptionType}, rateLimitTier={RateLimitTier})";
}
