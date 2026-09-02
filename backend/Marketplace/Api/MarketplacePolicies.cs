namespace Marketplace.Api;

/// <summary>
/// Authorization policies for the marketplace API.
/// </summary>
/// <remarks>
/// <para>Named policies rather than role strings scattered across attributes: the set of roles
/// that counts as an administrator is a decision, and it should exist in one place that can be
/// read and changed.</para>
///
/// <para><b>There is no Buyer or Seller policy, deliberately.</b> BookNest is consumer to
/// consumer - every registered user both buys and sells - so a seller role would be granted to
/// everyone and would prove nothing. The question that actually matters is "is this listing
/// yours", which is a check against <c>Listing.SellerUserId</c> in the service layer. No role
/// and no route-based rule can express it.</para>
/// </remarks>
public static class MarketplacePolicies
{
    /// <summary>
    /// May write to the shared book catalogue. Held by CMS administrators, not by sellers: a
    /// book record is common to every seller offering that title.
    /// </summary>
    public const string CatalogueAdmin = "marketplace:catalogue-admin";

    /// <summary>
    /// May approve, reject or suspend listings. Separate from <see cref="CatalogueAdmin"/> so
    /// moderation can be delegated without granting catalogue write access.
    /// </summary>
    public const string Moderator = "marketplace:moderator";

    /// <summary>
    /// Role names accepted as administrators, matching the roles that exist in
    /// <c>AppRole</c> today plus the neutral name the API's own tokens use.
    /// </summary>
    public static readonly string[] AdminRoles = ["Administrator", "Admin", "Super Admin"];

    /// <summary>Roles that may moderate listings: administrators, plus a dedicated moderator.</summary>
    public static readonly string[] ModeratorRoles = ["Administrator", "Admin", "Super Admin", "Moderator"];
}
