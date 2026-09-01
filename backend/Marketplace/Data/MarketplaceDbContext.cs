using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data;

/// <summary>
/// EF Core context for the BookNest marketplace.
/// </summary>
/// <remarks>
/// <para><b>This context maps <c>Mkt*</c> tables and nothing else.</b> It shares the
/// <c>booknest</c> database with CMSEngineV2, which keeps its own Dapper and stored-procedure
/// stack over <c>App*</c> and <c>Cms*</c>, and with a dormant <c>Movie*</c> schema belonging to
/// an unrelated application. None of those is a <see cref="DbSet{TEntity}"/> here, so no
/// migration generated from this context can alter or drop one.</para>
///
/// <para><b>Identity and media are referenced, not owned.</b> <c>SellerUserId</c>,
/// <c>BuyerUserId</c>, <c>ModeratorUserId</c> and <c>MediaId</c> hold values from
/// <c>AppUser.UserID</c> and <c>AppMedias.MediaId</c>, but they are plain <see cref="Guid"/>
/// columns with no navigation property and no foreign key. Declaring a real FK would require
/// mapping the CMS tables, which is exactly what must not happen. Referential integrity across
/// that boundary is enforced in the service layer, and the CMS never hard-deletes users.</para>
///
/// <para><b>Every entity is configured explicitly.</b> Nothing relies on convention for column
/// types, string lengths, decimal precision, delete behaviour or index shape - conventions
/// change between EF versions, and this schema shares a database with two other applications.</para>
/// </remarks>
public class MarketplaceDbContext : DbContext
{
    public MarketplaceDbContext(DbContextOptions<MarketplaceDbContext> options)
        : base(options)
    {
    }

    // ---- Catalogue ---------------------------------------------------------------
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookAuthor> BookAuthors => Set<BookAuthor>();

    // ---- Listings ----------------------------------------------------------------
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingImage> ListingImages => Set<ListingImage>();
    public DbSet<ListingModeration> ListingModerations => Set<ListingModeration>();
    public DbSet<ListingView> ListingViews => Set<ListingView>();

    // ---- Cart and ordering -------------------------------------------------------
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderEvent> OrderEvents => Set<OrderEvent>();
    public DbSet<Payment> Payments => Set<Payment>();

    // ---- API identity ------------------------------------------------------------
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Applies every IEntityTypeConfiguration in this assembly. Configuration lives beside
        // the entities it configures rather than in one long method here.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MarketplaceDbContext).Assembly);
    }
}
