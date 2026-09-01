using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("MktCart");

        builder.HasKey(c => c.CartId);
        builder.Property(c => c.CartId).UseIdentityColumn();

        builder.Property(c => c.UserId).IsRequired();
        builder.Property(c => c.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(c => c.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(c => c.RowVersion).IsRowVersion();

        // One cart per user, enforced rather than assumed.
        builder.HasIndex(c => c.UserId).IsUnique().HasDatabaseName("UX_MktCart_User");
    }
}

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("MktCartItem", t =>
            t.HasCheckConstraint("CK_MktCartItem_Quantity", "[Quantity] > 0"));

        builder.HasKey(i => i.CartItemId);
        builder.Property(i => i.CartItemId).UseIdentityColumn();

        builder.Property(i => i.Quantity).IsRequired();

        // Shown to the buyer as "the price has changed since you added this". Never used to
        // compute an order total - checkout re-reads the listing price on the server.
        builder.Property(i => i.PriceWhenAdded).HasColumnType("decimal(10,2)").IsRequired();

        builder.Property(i => i.AddedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(i => i.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Adding the same listing twice increments the quantity rather than duplicating a row.
        builder.HasIndex(i => new { i.CartId, i.ListingId })
            .IsUnique()
            .HasDatabaseName("UX_MktCartItem_CartListing");

        builder.HasOne(i => i.Cart)
            .WithMany(c => c.Items)
            .HasForeignKey(i => i.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: a listing is never deleted, only archived, so a cart item can always
        // resolve what it points at.
        builder.HasOne(i => i.Listing)
            .WithMany()
            .HasForeignKey(i => i.ListingId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("MktAddress");

        builder.HasKey(a => a.AddressId);
        builder.Property(a => a.AddressId).UseIdentityColumn();

        builder.Property(a => a.UserId).IsRequired();
        builder.Property(a => a.RecipientName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.Property(a => a.AddressLine1).HasMaxLength(250).IsRequired();
        builder.Property(a => a.AddressLine2).HasMaxLength(250);
        builder.Property(a => a.City).HasMaxLength(120).IsRequired();
        builder.Property(a => a.District).HasMaxLength(120);
        builder.Property(a => a.PostalCode).HasMaxLength(20);
        builder.Property(a => a.IsDefault).HasDefaultValue(false);
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Two indexes over the same column, so both must be declared with an explicit name.
        // Using HasDatabaseName on two HasIndex calls for one property set does not create two
        // indexes - EF treats the second as a rename of the first, and one of them is silently
        // lost.

        // At most one default address per user, ignoring deleted ones.
        builder.HasIndex(a => a.UserId, "UX_MktAddress_Default")
            .IsUnique()
            .HasFilter("[IsDefault] = 1 AND [DeletedAt] IS NULL");

        // Plain lookup: every address belonging to a user.
        builder.HasIndex(a => a.UserId, "IX_MktAddress_User");
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("MktOrder", t =>
        {
            t.HasCheckConstraint("CK_MktOrder_Total", "[Total] = [Subtotal] + [DeliveryFee]");
            t.HasCheckConstraint("CK_MktOrder_Amounts", "[Subtotal] >= 0 AND [DeliveryFee] >= 0");

            // Self-dealing is a schema error, not a service check somebody can forget.
            t.HasCheckConstraint("CK_MktOrder_NotSelfPurchase", "[BuyerUserId] <> [SellerUserId]");
        });

        builder.HasKey(o => o.OrderId);
        builder.Property(o => o.OrderId).UseIdentityColumn();

        builder.Property(o => o.PublicId).HasDefaultValueSql("NEWID()");
        builder.Property(o => o.OrderNumber).HasMaxLength(30).IsRequired();

        // Groups the orders created by one checkout, and ties them to their payment.
        builder.Property(o => o.CheckoutId).IsRequired();

        builder.Property(o => o.BuyerUserId).IsRequired();
        builder.Property(o => o.SellerUserId).IsRequired();

        builder.Property(o => o.Status).HasConversion<byte>().IsRequired();
        builder.Property(o => o.PaymentMethod).HasConversion<byte>().IsRequired();

        // Address copied at checkout, not referenced, so editing a saved address never
        // rewrites the history of a completed order.
        builder.Property(o => o.ShipToName).HasMaxLength(200).IsRequired();
        builder.Property(o => o.ShipToPhone).HasMaxLength(30).IsRequired();
        builder.Property(o => o.ShipToAddressLine1).HasMaxLength(250).IsRequired();
        builder.Property(o => o.ShipToAddressLine2).HasMaxLength(250);
        builder.Property(o => o.ShipToCity).HasMaxLength(120).IsRequired();
        builder.Property(o => o.ShipToDistrict).HasMaxLength(120);
        builder.Property(o => o.ShipToPostalCode).HasMaxLength(20);

        builder.Property(o => o.Subtotal).HasColumnType("decimal(10,2)").IsRequired();
        builder.Property(o => o.DeliveryFee).HasColumnType("decimal(10,2)").HasDefaultValue(0m);
        builder.Property(o => o.Total).HasColumnType("decimal(10,2)").IsRequired();

        builder.Property(o => o.BuyerNotes).HasMaxLength(1000);
        builder.Property(o => o.CancellationReason).HasMaxLength(1000);

        builder.Property(o => o.PlacedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasIndex(o => o.PublicId).IsUnique().HasDatabaseName("UX_MktOrder_PublicId");
        builder.HasIndex(o => o.OrderNumber).IsUnique().HasDatabaseName("UX_MktOrder_OrderNumber");

        builder.HasIndex(o => new { o.BuyerUserId, o.PlacedAt }).HasDatabaseName("IX_MktOrder_Buyer");
        builder.HasIndex(o => new { o.SellerUserId, o.Status }).HasDatabaseName("IX_MktOrder_Seller");
        builder.HasIndex(o => o.CheckoutId).HasDatabaseName("IX_MktOrder_Checkout");
        builder.HasIndex(o => new { o.Status, o.PlacedAt }).HasDatabaseName("IX_MktOrder_StatusPlaced");
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("MktOrderItem", t =>
        {
            t.HasCheckConstraint("CK_MktOrderItem_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_MktOrderItem_LineTotal", "[LineTotal] = [UnitPrice] * [Quantity]");
            t.HasCheckConstraint("CK_MktOrderItem_UnitPrice", "[UnitPrice] > 0");
        });

        builder.HasKey(i => i.OrderItemId);
        builder.Property(i => i.OrderItemId).UseIdentityColumn();

        // Snapshots, so an order still reads correctly after the listing is archived or the
        // book's metadata is corrected.
        builder.Property(i => i.BookTitle).HasMaxLength(400).IsRequired();
        builder.Property(i => i.BookAuthors).HasMaxLength(600);
        builder.Property(i => i.Condition).HasConversion<byte>().IsRequired();

        // Read from the listing on the server at checkout. Never accepted from a client.
        builder.Property(i => i.UnitPrice).HasColumnType("decimal(10,2)").IsRequired();
        builder.Property(i => i.LineTotal).HasColumnType("decimal(10,2)").IsRequired();

        builder.HasIndex(i => i.OrderId).HasDatabaseName("IX_MktOrderItem_Order");
        builder.HasIndex(i => i.ListingId).HasDatabaseName("IX_MktOrderItem_Listing");

        builder.HasOne(i => i.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: a listing must never be removed out from under a sold order.
        builder.HasOne(i => i.Listing)
            .WithMany()
            .HasForeignKey(i => i.ListingId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> builder)
    {
        builder.ToTable("MktOrderEvent");

        builder.HasKey(e => e.OrderEventId);
        builder.Property(e => e.OrderEventId).UseIdentityColumn();

        builder.Property(e => e.FromStatus).HasConversion<byte>().IsRequired();
        builder.Property(e => e.ToStatus).HasConversion<byte>().IsRequired();
        builder.Property(e => e.Actor).HasMaxLength(20).IsRequired();
        builder.Property(e => e.Reason).HasMaxLength(1000);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(e => new { e.OrderId, e.CreatedAt }).HasDatabaseName("IX_MktOrderEvent_Order");

        builder.HasOne(e => e.Order)
            .WithMany(o => o.Events)
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("MktPayment", t =>
            t.HasCheckConstraint("CK_MktPayment_Amount", "[Amount] > 0"));

        builder.HasKey(p => p.PaymentId);
        builder.Property(p => p.PaymentId).UseIdentityColumn();

        builder.Property(p => p.PublicId).HasDefaultValueSql("NEWID()");
        builder.Property(p => p.CheckoutId).IsRequired();
        builder.Property(p => p.BuyerUserId).IsRequired();

        builder.Property(p => p.Method).HasConversion<byte>().IsRequired();
        builder.Property(p => p.Status).HasConversion<byte>().IsRequired();

        builder.Property(p => p.Provider).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Amount).HasColumnType("decimal(10,2)").IsRequired();
        builder.Property(p => p.Currency).HasMaxLength(3).HasDefaultValue("NPR").IsRequired();

        builder.Property(p => p.ProviderReference).HasMaxLength(200);
        builder.Property(p => p.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(p => p.ProviderPayload).HasMaxLength(4000);
        builder.Property(p => p.FailureReason).HasMaxLength(1000);

        builder.Property(p => p.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => p.PublicId).IsUnique().HasDatabaseName("UX_MktPayment_PublicId");

        // A retried checkout after a timeout returns the existing payment rather than
        // charging a second time.
        builder.HasIndex(p => p.IdempotencyKey).IsUnique().HasDatabaseName("UX_MktPayment_Idempotency");

        // One payment per checkout, covering every seller order it produced.
        builder.HasIndex(p => p.CheckoutId).IsUnique().HasDatabaseName("UX_MktPayment_Checkout");

        builder.HasIndex(p => new { p.Status, p.CreatedAt }).HasDatabaseName("IX_MktPayment_Status");
        builder.HasIndex(p => p.ProviderReference).HasDatabaseName("IX_MktPayment_ProviderRef");
    }
}
