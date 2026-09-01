using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marketplace.Migrations
{
    /// <inheritdoc />
    public partial class InitialMarketplaceSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MktAddress",
                columns: table => new
                {
                    AddressId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AddressLine1 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    AddressLine2 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    City = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    District = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktAddress", x => x.AddressId);
                });

            migrationBuilder.CreateTable(
                name: "MktAuthor",
                columns: table => new
                {
                    AuthorId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktAuthor", x => x.AuthorId);
                });

            migrationBuilder.CreateTable(
                name: "MktCart",
                columns: table => new
                {
                    CartId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktCart", x => x.CartId);
                });

            migrationBuilder.CreateTable(
                name: "MktCategory",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    ParentCategoryId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktCategory", x => x.CategoryId);
                    table.ForeignKey(
                        name: "FK_MktCategory_MktCategory_ParentCategoryId",
                        column: x => x.ParentCategoryId,
                        principalTable: "MktCategory",
                        principalColumn: "CategoryId");
                });

            migrationBuilder.CreateTable(
                name: "MktOrder",
                columns: table => new
                {
                    OrderId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                    OrderNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CheckoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BuyerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SellerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ShipToName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ShipToPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ShipToAddressLine1 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ShipToAddressLine2 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ShipToCity = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ShipToDistrict = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ShipToPostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Subtotal = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(10,2)", nullable: false, defaultValue: 0m),
                    Total = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    PaymentMethod = table.Column<byte>(type: "tinyint", nullable: false),
                    BuyerNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PlacedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ShippedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktOrder", x => x.OrderId);
                    table.CheckConstraint("CK_MktOrder_Amounts", "[Subtotal] >= 0 AND [DeliveryFee] >= 0");
                    table.CheckConstraint("CK_MktOrder_NotSelfPurchase", "[BuyerUserId] <> [SellerUserId]");
                    table.CheckConstraint("CK_MktOrder_Total", "[Total] = [Subtotal] + [DeliveryFee]");
                });

            migrationBuilder.CreateTable(
                name: "MktPayment",
                columns: table => new
                {
                    PaymentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                    CheckoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BuyerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "NPR"),
                    ProviderReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProviderPayload = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    InitiatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktPayment", x => x.PaymentId);
                    table.CheckConstraint("CK_MktPayment_Amount", "[Amount] > 0");
                });

            migrationBuilder.CreateTable(
                name: "MktRefreshToken",
                columns: table => new
                {
                    RefreshTokenId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedByIp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktRefreshToken", x => x.RefreshTokenId);
                    table.ForeignKey(
                        name: "FK_MktRefreshToken_MktRefreshToken_ReplacedByTokenId",
                        column: x => x.ReplacedByTokenId,
                        principalTable: "MktRefreshToken",
                        principalColumn: "RefreshTokenId");
                });

            migrationBuilder.CreateTable(
                name: "MktBook",
                columns: table => new
                {
                    BookId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                    Slug = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Subtitle = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Isbn13 = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: true),
                    Isbn10 = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Publisher = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Edition = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LanguageCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    PublicationYear = table.Column<short>(type: "smallint", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    CoverMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SearchText = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktBook", x => x.BookId);
                    table.ForeignKey(
                        name: "FK_MktBook_MktCategory_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "MktCategory",
                        principalColumn: "CategoryId");
                });

            migrationBuilder.CreateTable(
                name: "MktOrderEvent",
                columns: table => new
                {
                    OrderEventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    FromStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    ToStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktOrderEvent", x => x.OrderEventId);
                    table.ForeignKey(
                        name: "FK_MktOrderEvent_MktOrder_OrderId",
                        column: x => x.OrderId,
                        principalTable: "MktOrder",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MktBookAuthor",
                columns: table => new
                {
                    BookId = table.Column<long>(type: "bigint", nullable: false),
                    AuthorId = table.Column<long>(type: "bigint", nullable: false),
                    Ordinal = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktBookAuthor", x => new { x.BookId, x.AuthorId });
                    table.ForeignKey(
                        name: "FK_MktBookAuthor_MktAuthor_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "MktAuthor",
                        principalColumn: "AuthorId");
                    table.ForeignKey(
                        name: "FK_MktBookAuthor_MktBook_BookId",
                        column: x => x.BookId,
                        principalTable: "MktBook",
                        principalColumn: "BookId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MktListing",
                columns: table => new
                {
                    ListingId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                    SellerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookId = table.Column<long>(type: "bigint", nullable: false),
                    Condition = table.Column<byte>(type: "tinyint", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    QuantityAvailable = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    QuantitySold = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    SellerNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    LocationText = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktListing", x => x.ListingId);
                    table.CheckConstraint("CK_MktListing_Price", "[Price] > 0");
                    table.CheckConstraint("CK_MktListing_QuantityAvailable", "[QuantityAvailable] >= 0");
                    table.CheckConstraint("CK_MktListing_QuantitySold", "[QuantitySold] >= 0");
                    table.ForeignKey(
                        name: "FK_MktListing_MktBook_BookId",
                        column: x => x.BookId,
                        principalTable: "MktBook",
                        principalColumn: "BookId");
                });

            migrationBuilder.CreateTable(
                name: "MktCartItem",
                columns: table => new
                {
                    CartItemId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CartId = table.Column<long>(type: "bigint", nullable: false),
                    ListingId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    PriceWhenAdded = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktCartItem", x => x.CartItemId);
                    table.CheckConstraint("CK_MktCartItem_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_MktCartItem_MktCart_CartId",
                        column: x => x.CartId,
                        principalTable: "MktCart",
                        principalColumn: "CartId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MktCartItem_MktListing_ListingId",
                        column: x => x.ListingId,
                        principalTable: "MktListing",
                        principalColumn: "ListingId");
                });

            migrationBuilder.CreateTable(
                name: "MktListingImage",
                columns: table => new
                {
                    ListingImageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ListingId = table.Column<long>(type: "bigint", nullable: false),
                    MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SortOrder = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktListingImage", x => x.ListingImageId);
                    table.ForeignKey(
                        name: "FK_MktListingImage_MktListing_ListingId",
                        column: x => x.ListingId,
                        principalTable: "MktListing",
                        principalColumn: "ListingId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MktListingModeration",
                columns: table => new
                {
                    ListingModerationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ListingId = table.Column<long>(type: "bigint", nullable: false),
                    ModeratorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FromStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    ToStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktListingModeration", x => x.ListingModerationId);
                    table.ForeignKey(
                        name: "FK_MktListingModeration_MktListing_ListingId",
                        column: x => x.ListingId,
                        principalTable: "MktListing",
                        principalColumn: "ListingId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MktListingView",
                columns: table => new
                {
                    ListingViewId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ListingId = table.Column<long>(type: "bigint", nullable: false),
                    BookId = table.Column<long>(type: "bigint", nullable: false),
                    ViewedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktListingView", x => x.ListingViewId);
                    table.ForeignKey(
                        name: "FK_MktListingView_MktListing_ListingId",
                        column: x => x.ListingId,
                        principalTable: "MktListing",
                        principalColumn: "ListingId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MktOrderItem",
                columns: table => new
                {
                    OrderItemId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    ListingId = table.Column<long>(type: "bigint", nullable: false),
                    BookId = table.Column<long>(type: "bigint", nullable: false),
                    BookTitle = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    BookAuthors = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    Condition = table.Column<byte>(type: "tinyint", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(10,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MktOrderItem", x => x.OrderItemId);
                    table.CheckConstraint("CK_MktOrderItem_LineTotal", "[LineTotal] = [UnitPrice] * [Quantity]");
                    table.CheckConstraint("CK_MktOrderItem_Quantity", "[Quantity] > 0");
                    table.CheckConstraint("CK_MktOrderItem_UnitPrice", "[UnitPrice] > 0");
                    table.ForeignKey(
                        name: "FK_MktOrderItem_MktListing_ListingId",
                        column: x => x.ListingId,
                        principalTable: "MktListing",
                        principalColumn: "ListingId");
                    table.ForeignKey(
                        name: "FK_MktOrderItem_MktOrder_OrderId",
                        column: x => x.OrderId,
                        principalTable: "MktOrder",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MktAddress_User",
                table: "MktAddress",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_MktAddress_Default",
                table: "MktAddress",
                column: "UserId",
                unique: true,
                filter: "[IsDefault] = 1 AND [DeletedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_MktAuthor_NormalizedName",
                table: "MktAuthor",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktBook_Category",
                table: "MktBook",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_MktBook_SearchText",
                table: "MktBook",
                column: "SearchText");

            migrationBuilder.CreateIndex(
                name: "IX_MktBook_Title",
                table: "MktBook",
                column: "Title");

            migrationBuilder.CreateIndex(
                name: "UX_MktBook_Isbn13",
                table: "MktBook",
                column: "Isbn13",
                unique: true,
                filter: "[Isbn13] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_MktBook_PublicId",
                table: "MktBook",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MktBook_Slug",
                table: "MktBook",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktBookAuthor_Author",
                table: "MktBookAuthor",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "UX_MktCart_User",
                table: "MktCart",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktCartItem_ListingId",
                table: "MktCartItem",
                column: "ListingId");

            migrationBuilder.CreateIndex(
                name: "UX_MktCartItem_CartListing",
                table: "MktCartItem",
                columns: new[] { "CartId", "ListingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktCategory_Parent",
                table: "MktCategory",
                column: "ParentCategoryId");

            migrationBuilder.CreateIndex(
                name: "UX_MktCategory_Slug",
                table: "MktCategory",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktListing_Book",
                table: "MktListing",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_MktListing_Condition",
                table: "MktListing",
                column: "Condition");

            migrationBuilder.CreateIndex(
                name: "IX_MktListing_Price",
                table: "MktListing",
                column: "Price");

            migrationBuilder.CreateIndex(
                name: "IX_MktListing_Purchasable",
                table: "MktListing",
                columns: new[] { "Status", "QuantityAvailable" },
                filter: "[Status] = 4 AND [DeletedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MktListing_Seller",
                table: "MktListing",
                column: "SellerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MktListing_StatusCreated",
                table: "MktListing",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_MktListing_PublicId",
                table: "MktListing",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktListingImage_Order",
                table: "MktListingImage",
                columns: new[] { "ListingId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "UX_MktListingImage_Primary",
                table: "MktListingImage",
                column: "ListingId",
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MktListingModeration_Decision",
                table: "MktListingModeration",
                columns: new[] { "Decision", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktListingModeration_Listing",
                table: "MktListingModeration",
                columns: new[] { "ListingId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktListingView_Book",
                table: "MktListingView",
                columns: new[] { "BookId", "ViewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktListingView_Listing",
                table: "MktListingView",
                columns: new[] { "ListingId", "ViewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktListingView_User",
                table: "MktListingView",
                columns: new[] { "UserId", "ViewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktOrder_Buyer",
                table: "MktOrder",
                columns: new[] { "BuyerUserId", "PlacedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktOrder_Checkout",
                table: "MktOrder",
                column: "CheckoutId");

            migrationBuilder.CreateIndex(
                name: "IX_MktOrder_Seller",
                table: "MktOrder",
                columns: new[] { "SellerUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MktOrder_StatusPlaced",
                table: "MktOrder",
                columns: new[] { "Status", "PlacedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_MktOrder_OrderNumber",
                table: "MktOrder",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MktOrder_PublicId",
                table: "MktOrder",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktOrderEvent_Order",
                table: "MktOrderEvent",
                columns: new[] { "OrderId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MktOrderItem_Listing",
                table: "MktOrderItem",
                column: "ListingId");

            migrationBuilder.CreateIndex(
                name: "IX_MktOrderItem_Order",
                table: "MktOrderItem",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MktPayment_ProviderRef",
                table: "MktPayment",
                column: "ProviderReference");

            migrationBuilder.CreateIndex(
                name: "IX_MktPayment_Status",
                table: "MktPayment",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_MktPayment_Checkout",
                table: "MktPayment",
                column: "CheckoutId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MktPayment_Idempotency",
                table: "MktPayment",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MktPayment_PublicId",
                table: "MktPayment",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MktRefreshToken_ReplacedByTokenId",
                table: "MktRefreshToken",
                column: "ReplacedByTokenId");

            migrationBuilder.CreateIndex(
                name: "IX_MktRefreshToken_User",
                table: "MktRefreshToken",
                columns: new[] { "UserId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "UX_MktRefreshToken_TokenHash",
                table: "MktRefreshToken",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MktAddress");

            migrationBuilder.DropTable(
                name: "MktBookAuthor");

            migrationBuilder.DropTable(
                name: "MktCartItem");

            migrationBuilder.DropTable(
                name: "MktListingImage");

            migrationBuilder.DropTable(
                name: "MktListingModeration");

            migrationBuilder.DropTable(
                name: "MktListingView");

            migrationBuilder.DropTable(
                name: "MktOrderEvent");

            migrationBuilder.DropTable(
                name: "MktOrderItem");

            migrationBuilder.DropTable(
                name: "MktPayment");

            migrationBuilder.DropTable(
                name: "MktRefreshToken");

            migrationBuilder.DropTable(
                name: "MktAuthor");

            migrationBuilder.DropTable(
                name: "MktCart");

            migrationBuilder.DropTable(
                name: "MktListing");

            migrationBuilder.DropTable(
                name: "MktOrder");

            migrationBuilder.DropTable(
                name: "MktBook");

            migrationBuilder.DropTable(
                name: "MktCategory");
        }
    }
}
