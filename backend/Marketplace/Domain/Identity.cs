namespace Marketplace.Domain;

/// <summary>
/// A refresh token for the API's JWT session, stored hashed.
/// </summary>
/// <remarks>
/// The CMS already has <c>AppUserTokenList</c> with almost the right columns and no rows, but
/// it holds tokens in clear text and has nowhere to record revocation. Using it would mean
/// altering a CMS table, which the approved rules forbid, so the marketplace keeps its own.
/// </remarks>
public class RefreshToken
{
    public long RefreshTokenId { get; set; }

    /// <summary><c>AppUser.UserID</c>.</summary>
    public Guid UserId { get; set; }

    /// <summary>SHA-256 of the token. The token itself is never stored, so a database leak
    /// does not hand over live sessions.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    /// <summary>Set when this token is rotated, pointing at its replacement. A reused token
    /// whose successor already exists indicates theft and revokes the whole chain.</summary>
    public long? ReplacedByTokenId { get; set; }

    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }

    public bool IsActive => RevokedAt is null && DateTime.UtcNow < ExpiresAt;
}
