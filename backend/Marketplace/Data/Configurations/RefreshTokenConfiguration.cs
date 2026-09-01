using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

/// <summary>
/// Refresh tokens for the API's JWT sessions.
/// </summary>
/// <remarks>
/// <b>Only a hash is stored, never the token.</b> The column is <c>TokenHash</c> and holds a
/// base64 SHA-256 digest; the token itself exists only in the client's httpOnly cookie. A
/// database leak therefore does not hand an attacker live sessions.
/// </remarks>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("MktRefreshToken");

        builder.HasKey(t => t.RefreshTokenId);
        builder.Property(t => t.RefreshTokenId).UseIdentityColumn();

        // AppUser.UserID.
        builder.Property(t => t.UserId).IsRequired();

        // Base64 of a 32-byte SHA-256 digest is 44 characters.
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();

        builder.Property(t => t.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(t => t.ExpiresAt).IsRequired();

        builder.Property(t => t.CreatedByIp).HasMaxLength(64);
        builder.Property(t => t.UserAgent).HasMaxLength(400);

        // Computed from RevokedAt and ExpiresAt; a stored copy could disagree with them.
        builder.Ignore(t => t.IsActive);

        // The lookup performed on every refresh.
        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("UX_MktRefreshToken_TokenHash");

        // Revoking every session for one user, and pruning expired rows.
        builder.HasIndex(t => new { t.UserId, t.ExpiresAt }).HasDatabaseName("IX_MktRefreshToken_User");

        // Rotation chain. A token presented after it has been replaced indicates theft, and
        // the whole chain is revoked.
        builder.HasOne<RefreshToken>()
            .WithMany()
            .HasForeignKey(t => t.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
