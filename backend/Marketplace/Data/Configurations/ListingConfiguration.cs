using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.ToTable("MktListing", t =>
        {
            // The database's own refusal to oversell. Even if the service layer and optimistic
            // concurrency both failed, this write is rejected.
            t.HasCheckConstraint("CK_MktListing_QuantityAvailable", "[QuantityAvailable] >= 0");
            t.HasCheckConstraint("CK_MktListing_QuantitySold", "[QuantitySold] >= 0");
            t.HasCheckConstraint("CK_MktListing_Price", "[Price] > 0");
        });

        builder.HasKey(l => l.ListingId);
        builder.Property(l => l.ListingId).UseIdentityColumn();

        builder.Property(l => l.PublicId).HasDefaultValueSql("NEWID()");

        // AppUser.UserID. Deliberately no navigation and no FK - see MarketplaceDbContext.
        builder.Property(l => l.SellerUserId).IsRequired();

        builder.Property(l => l.Condition).HasConversion<byte>().IsRequired();
        builder.Property(l => l.Status).HasConversion<byte>().IsRequired();

        builder.Property(l => l.Price).HasColumnType("decimal(10,2)").IsRequired();
        builder.Property(l => l.QuantityAvailable).HasDefaultValue(0);
        builder.Property(l => l.QuantitySold).HasDefaultValue(0);

        builder.Property(l => l.SellerNotes).HasMaxLength(2000);
        builder.Property(l => l.LocationText).HasMaxLength(200);

        builder.Property(l => l.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(l => l.RowVersion).IsRowVersion();

        // Computed in C# from Status, QuantityAvailable and DeletedAt. Storing it would let it
        // drift out of step with the quantity.
        builder.Ignore(l => l.IsPurchasable);

        builder.HasIndex(l => l.PublicId).IsUnique().HasDatabaseName("UX_MktListing_PublicId");

        // The browse and search query: published listings that still have stock. Filtered so
        // the index stays small and covers only rows a buyer can actually reach.
        builder.HasIndex(l => new { l.Status, l.QuantityAvailable })
            .HasFilter("[Status] = 4 AND [DeletedAt] IS NULL")
            .HasDatabaseName("IX_MktListing_Purchasable");

        builder.HasIndex(l => l.SellerUserId).HasDatabaseName("IX_MktListing_Seller");
        builder.HasIndex(l => l.BookId).HasDatabaseName("IX_MktListing_Book");
        builder.HasIndex(l => new { l.Status, l.CreatedAt }).HasDatabaseName("IX_MktListing_StatusCreated");
        builder.HasIndex(l => l.Price).HasDatabaseName("IX_MktListing_Price");
        builder.HasIndex(l => l.Condition).HasDatabaseName("IX_MktListing_Condition");

        // NoAction: a book is never deleted while listings reference it.
        builder.HasOne(l => l.Book)
            .WithMany(b => b.Listings)
            .HasForeignKey(l => l.BookId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class ListingImageConfiguration : IEntityTypeConfiguration<ListingImage>
{
    public void Configure(EntityTypeBuilder<ListingImage> builder)
    {
        builder.ToTable("MktListingImage");

        builder.HasKey(i => i.ListingImageId);
        builder.Property(i => i.ListingImageId).UseIdentityColumn();

        // AppMedias.MediaId. The bytes live in the CMS media library and on disk, never here.
        builder.Property(i => i.MediaId).IsRequired();

        builder.Property(i => i.SortOrder).HasDefaultValue((byte)0);
        builder.Property(i => i.IsPrimary).HasDefaultValue(false);
        builder.Property(i => i.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Exactly one primary image per listing, enforced by the database rather than by
        // whoever remembers to check.
        builder.HasIndex(i => i.ListingId)
            .IsUnique()
            .HasFilter("[IsPrimary] = 1")
            .HasDatabaseName("UX_MktListingImage_Primary");

        builder.HasIndex(i => new { i.ListingId, i.SortOrder }).HasDatabaseName("IX_MktListingImage_Order");

        builder.HasOne(i => i.Listing)
            .WithMany(l => l.Images)
            .HasForeignKey(i => i.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ListingModerationConfiguration : IEntityTypeConfiguration<ListingModeration>
{
    public void Configure(EntityTypeBuilder<ListingModeration> builder)
    {
        builder.ToTable("MktListingModeration");

        builder.HasKey(m => m.ListingModerationId);
        builder.Property(m => m.ListingModerationId).UseIdentityColumn();

        // AppUser.UserID of the moderator.
        builder.Property(m => m.ModeratorUserId).IsRequired();

        builder.Property(m => m.Decision).HasConversion<byte>().IsRequired();
        builder.Property(m => m.FromStatus).HasConversion<byte>().IsRequired();
        builder.Property(m => m.ToStatus).HasConversion<byte>().IsRequired();
        builder.Property(m => m.Reason).HasMaxLength(1000);
        builder.Property(m => m.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(m => new { m.ListingId, m.CreatedAt }).HasDatabaseName("IX_MktListingModeration_Listing");
        builder.HasIndex(m => new { m.Decision, m.CreatedAt }).HasDatabaseName("IX_MktListingModeration_Decision");

        builder.HasOne(m => m.Listing)
            .WithMany(l => l.ModerationHistory)
            .HasForeignKey(m => m.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ListingViewConfiguration : IEntityTypeConfiguration<ListingView>
{
    public void Configure(EntityTypeBuilder<ListingView> builder)
    {
        builder.ToTable("MktListingView");

        builder.HasKey(v => v.ListingViewId);
        builder.Property(v => v.ListingViewId).UseIdentityColumn();

        // AppUser.UserID. Views are only recorded for signed-in users.
        builder.Property(v => v.UserId).IsRequired();
        builder.Property(v => v.ViewedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Recently viewed, newest first.
        builder.HasIndex(v => new { v.UserId, v.ViewedAt }).HasDatabaseName("IX_MktListingView_User");

        // Popularity within a window.
        builder.HasIndex(v => new { v.ListingId, v.ViewedAt }).HasDatabaseName("IX_MktListingView_Listing");
        builder.HasIndex(v => new { v.BookId, v.ViewedAt }).HasDatabaseName("IX_MktListingView_Book");

        builder.HasOne(v => v.Listing)
            .WithMany()
            .HasForeignKey(v => v.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
