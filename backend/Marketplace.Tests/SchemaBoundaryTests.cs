using System;
using System.Collections.Generic;
using System.Linq;
using Marketplace.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Marketplace.Tests;

/// <summary>
/// The boundary between the marketplace and everything else in the <c>booknest</c> database.
///
/// This database also holds the CMS's own <c>App*</c> and <c>Cms*</c> tables and a dormant
/// <c>Movie*</c> schema belonging to an unrelated application. The rule that keeps them safe is
/// that EF Core maps <c>Mkt*</c> and nothing else — and a rule stated only in a document is one
/// a future migration can quietly break. These tests fail the build instead.
/// </summary>
public class SchemaBoundaryTests
{
    private static MarketplaceDbContext CreateContext()
    {
        // A connection string is required to build the model but never opened: these tests
        // read metadata only and touch no database.
        var options = new DbContextOptionsBuilder<MarketplaceDbContext>()
            .UseSqlServer("Server=(unused);Database=model-only;Integrated Security=True;")
            .Options;

        return new MarketplaceDbContext(options);
    }

    private static IReadOnlyList<string> MappedTableNames()
    {
        using var context = CreateContext();

        return context.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .Where(name => name is not null)
            .Select(name => name!)
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    [Fact]
    public void Every_mapped_table_is_prefixed_Mkt()
    {
        var offenders = MappedTableNames()
            .Where(name => !name.StartsWith("Mkt", StringComparison.Ordinal))
            .ToList();

        Assert.True(
            offenders.Count == 0,
            "The marketplace context maps tables outside its own schema: " + string.Join(", ", offenders));
    }

    [Theory]
    [InlineData("AppUser")]
    [InlineData("AppRole")]
    [InlineData("AppUserInRole")]
    [InlineData("AppCategory")]
    [InlineData("AppMedias")]
    [InlineData("AppSettings")]
    [InlineData("AppMenu")]
    [InlineData("AppUserTokenList")]
    [InlineData("CmsPage")]
    [InlineData("CmsSection")]
    [InlineData("CmsTheme")]
    [InlineData("Movies")]
    [InlineData("MovieReviews")]
    [InlineData("UserWatchlist")]
    [InlineData("Users")]
    [InlineData("OrderDetails")]
    public void Named_tables_belonging_to_other_applications_are_not_mapped(string table)
    {
        Assert.DoesNotContain(table, MappedTableNames());
    }

    [Fact]
    public void The_mapped_set_is_exactly_the_sixteen_approved_tables()
    {
        // Pinned deliberately. Adding a table is a schema decision, so it should require
        // updating this list and therefore be visible in review.
        var expected = new[]
        {
            "MktAddress",
            "MktAuthor",
            "MktBook",
            "MktBookAuthor",
            "MktCart",
            "MktCartItem",
            "MktCategory",
            "MktListing",
            "MktListingImage",
            "MktListingModeration",
            "MktListingView",
            "MktOrder",
            "MktOrderEvent",
            "MktOrderItem",
            "MktPayment",
            "MktRefreshToken",
        };

        Assert.Equal(expected, MappedTableNames());
    }

    [Fact]
    public void Identity_is_referenced_by_value_and_never_mapped_as_a_relationship()
    {
        using var context = CreateContext();

        // Every user-owning column is a plain Guid. If any of these ever became a navigation
        // property, EF would want to map AppUser - which is what must never happen.
        var userColumns = new[]
        {
            ("MktListing", "SellerUserId"),
            ("MktOrder", "BuyerUserId"),
            ("MktOrder", "SellerUserId"),
            ("MktCart", "UserId"),
            ("MktAddress", "UserId"),
            ("MktListingModeration", "ModeratorUserId"),
            ("MktListingView", "UserId"),
            ("MktRefreshToken", "UserId"),
            ("MktPayment", "BuyerUserId"),
        };

        foreach (var (table, column) in userColumns)
        {
            var entity = context.Model.GetEntityTypes().Single(e => e.GetTableName() == table);
            var property = entity.FindProperty(column);

            Assert.True(property is not null, $"{table}.{column} is missing");
            Assert.Equal(typeof(Guid), Nullable.GetUnderlyingType(property!.ClrType) ?? property.ClrType);
        }
    }

    [Fact]
    public void No_foreign_key_points_outside_the_marketplace()
    {
        using var context = CreateContext();

        var crossing = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetForeignKeys())
            .Select(fk => fk.PrincipalEntityType.GetTableName())
            .Where(name => name is not null && !name.StartsWith("Mkt", StringComparison.Ordinal))
            .Distinct()
            .ToList();

        Assert.True(
            crossing.Count == 0,
            "Foreign keys point at tables outside the marketplace: " + string.Join(", ", crossing));
    }

    [Fact]
    public void Money_columns_are_fixed_precision_decimals()
    {
        using var context = CreateContext();

        var moneyColumns = new[]
        {
            ("MktListing", "Price"),
            ("MktCartItem", "PriceWhenAdded"),
            ("MktOrder", "Subtotal"),
            ("MktOrder", "DeliveryFee"),
            ("MktOrder", "Total"),
            ("MktOrderItem", "UnitPrice"),
            ("MktOrderItem", "LineTotal"),
            ("MktPayment", "Amount"),
        };

        foreach (var (table, column) in moneyColumns)
        {
            var entity = context.Model.GetEntityTypes().Single(e => e.GetTableName() == table);
            var property = entity.FindProperty(column);

            Assert.True(property is not null, $"{table}.{column} is missing");
            Assert.Equal("decimal(10,2)", property!.GetColumnType());
        }
    }

    [Fact]
    public void Tables_that_can_be_written_concurrently_carry_a_row_version()
    {
        using var context = CreateContext();

        foreach (var table in new[] { "MktListing", "MktCart", "MktOrder", "MktPayment", "MktBook" })
        {
            var entity = context.Model.GetEntityTypes().Single(e => e.GetTableName() == table);

            Assert.Contains(
                entity.GetProperties(),
                p => p.IsConcurrencyToken && p.ValueGenerated == Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
        }
    }
}
