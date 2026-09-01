IF OBJECT_ID(N'[__MktMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__MktMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___MktMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktAddress] (
        [AddressId] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [RecipientName] nvarchar(200) NOT NULL,
        [PhoneNumber] nvarchar(30) NOT NULL,
        [AddressLine1] nvarchar(250) NOT NULL,
        [AddressLine2] nvarchar(250) NULL,
        [City] nvarchar(120) NOT NULL,
        [District] nvarchar(120) NULL,
        [PostalCode] nvarchar(20) NULL,
        [IsDefault] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2 NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_MktAddress] PRIMARY KEY ([AddressId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktAuthor] (
        [AuthorId] bigint NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        [NormalizedName] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MktAuthor] PRIMARY KEY ([AuthorId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktCart] (
        [CartId] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MktCart] PRIMARY KEY ([CartId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktCategory] (
        [CategoryId] int NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        [Slug] nvarchar(140) NOT NULL,
        [ParentCategoryId] int NULL,
        [Description] nvarchar(1000) NULL,
        [DisplayOrder] int NOT NULL DEFAULT 0,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_MktCategory] PRIMARY KEY ([CategoryId]),
        CONSTRAINT [FK_MktCategory_MktCategory_ParentCategoryId] FOREIGN KEY ([ParentCategoryId]) REFERENCES [MktCategory] ([CategoryId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktOrder] (
        [OrderId] bigint NOT NULL IDENTITY,
        [PublicId] uniqueidentifier NOT NULL DEFAULT (NEWID()),
        [OrderNumber] nvarchar(30) NOT NULL,
        [CheckoutId] uniqueidentifier NOT NULL,
        [BuyerUserId] uniqueidentifier NOT NULL,
        [SellerUserId] uniqueidentifier NOT NULL,
        [Status] tinyint NOT NULL,
        [ShipToName] nvarchar(200) NOT NULL,
        [ShipToPhone] nvarchar(30) NOT NULL,
        [ShipToAddressLine1] nvarchar(250) NOT NULL,
        [ShipToAddressLine2] nvarchar(250) NULL,
        [ShipToCity] nvarchar(120) NOT NULL,
        [ShipToDistrict] nvarchar(120) NULL,
        [ShipToPostalCode] nvarchar(20) NULL,
        [Subtotal] decimal(10,2) NOT NULL,
        [DeliveryFee] decimal(10,2) NOT NULL DEFAULT 0.0,
        [Total] decimal(10,2) NOT NULL,
        [PaymentMethod] tinyint NOT NULL,
        [BuyerNotes] nvarchar(1000) NULL,
        [CancellationReason] nvarchar(1000) NULL,
        [PlacedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ConfirmedAt] datetime2 NULL,
        [ShippedAt] datetime2 NULL,
        [DeliveredAt] datetime2 NULL,
        [ClosedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MktOrder] PRIMARY KEY ([OrderId]),
        CONSTRAINT [CK_MktOrder_Amounts] CHECK ([Subtotal] >= 0 AND [DeliveryFee] >= 0),
        CONSTRAINT [CK_MktOrder_NotSelfPurchase] CHECK ([BuyerUserId] <> [SellerUserId]),
        CONSTRAINT [CK_MktOrder_Total] CHECK ([Total] = [Subtotal] + [DeliveryFee])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktPayment] (
        [PaymentId] bigint NOT NULL IDENTITY,
        [PublicId] uniqueidentifier NOT NULL DEFAULT (NEWID()),
        [CheckoutId] uniqueidentifier NOT NULL,
        [BuyerUserId] uniqueidentifier NOT NULL,
        [Method] tinyint NOT NULL,
        [Status] tinyint NOT NULL,
        [Provider] nvarchar(50) NOT NULL,
        [Amount] decimal(10,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL DEFAULT N'NPR',
        [ProviderReference] nvarchar(200) NULL,
        [IdempotencyKey] nvarchar(100) NOT NULL,
        [ProviderPayload] nvarchar(4000) NULL,
        [FailureReason] nvarchar(1000) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [InitiatedAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MktPayment] PRIMARY KEY ([PaymentId]),
        CONSTRAINT [CK_MktPayment_Amount] CHECK ([Amount] > 0)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktRefreshToken] (
        [RefreshTokenId] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ExpiresAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        [ReplacedByTokenId] bigint NULL,
        [CreatedByIp] nvarchar(64) NULL,
        [UserAgent] nvarchar(400) NULL,
        CONSTRAINT [PK_MktRefreshToken] PRIMARY KEY ([RefreshTokenId]),
        CONSTRAINT [FK_MktRefreshToken_MktRefreshToken_ReplacedByTokenId] FOREIGN KEY ([ReplacedByTokenId]) REFERENCES [MktRefreshToken] ([RefreshTokenId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktBook] (
        [BookId] bigint NOT NULL IDENTITY,
        [PublicId] uniqueidentifier NOT NULL DEFAULT (NEWID()),
        [Slug] nvarchar(220) NOT NULL,
        [Title] nvarchar(400) NOT NULL,
        [Subtitle] nvarchar(400) NULL,
        [Isbn13] nvarchar(13) NULL,
        [Isbn10] nvarchar(10) NULL,
        [Publisher] nvarchar(200) NULL,
        [Edition] nvarchar(100) NULL,
        [LanguageCode] nvarchar(8) NULL,
        [PublicationYear] smallint NULL,
        [Description] nvarchar(4000) NULL,
        [CategoryId] int NOT NULL,
        [CoverMediaId] uniqueidentifier NULL,
        [SearchText] nvarchar(1200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeletedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MktBook] PRIMARY KEY ([BookId]),
        CONSTRAINT [FK_MktBook_MktCategory_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [MktCategory] ([CategoryId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktOrderEvent] (
        [OrderEventId] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [FromStatus] tinyint NOT NULL,
        [ToStatus] tinyint NOT NULL,
        [ActorUserId] uniqueidentifier NULL,
        [Actor] nvarchar(20) NOT NULL,
        [Reason] nvarchar(1000) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MktOrderEvent] PRIMARY KEY ([OrderEventId]),
        CONSTRAINT [FK_MktOrderEvent_MktOrder_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [MktOrder] ([OrderId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktBookAuthor] (
        [BookId] bigint NOT NULL,
        [AuthorId] bigint NOT NULL,
        [Ordinal] tinyint NOT NULL DEFAULT CAST(0 AS tinyint),
        CONSTRAINT [PK_MktBookAuthor] PRIMARY KEY ([BookId], [AuthorId]),
        CONSTRAINT [FK_MktBookAuthor_MktAuthor_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [MktAuthor] ([AuthorId]),
        CONSTRAINT [FK_MktBookAuthor_MktBook_BookId] FOREIGN KEY ([BookId]) REFERENCES [MktBook] ([BookId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktListing] (
        [ListingId] bigint NOT NULL IDENTITY,
        [PublicId] uniqueidentifier NOT NULL DEFAULT (NEWID()),
        [SellerUserId] uniqueidentifier NOT NULL,
        [BookId] bigint NOT NULL,
        [Condition] tinyint NOT NULL,
        [Price] decimal(10,2) NOT NULL,
        [QuantityAvailable] int NOT NULL DEFAULT 0,
        [QuantitySold] int NOT NULL DEFAULT 0,
        [Status] tinyint NOT NULL,
        [SellerNotes] nvarchar(2000) NULL,
        [LocationText] nvarchar(200) NULL,
        [SubmittedAt] datetime2 NULL,
        [PublishedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeletedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MktListing] PRIMARY KEY ([ListingId]),
        CONSTRAINT [CK_MktListing_Price] CHECK ([Price] > 0),
        CONSTRAINT [CK_MktListing_QuantityAvailable] CHECK ([QuantityAvailable] >= 0),
        CONSTRAINT [CK_MktListing_QuantitySold] CHECK ([QuantitySold] >= 0),
        CONSTRAINT [FK_MktListing_MktBook_BookId] FOREIGN KEY ([BookId]) REFERENCES [MktBook] ([BookId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktCartItem] (
        [CartItemId] bigint NOT NULL IDENTITY,
        [CartId] bigint NOT NULL,
        [ListingId] bigint NOT NULL,
        [Quantity] int NOT NULL,
        [PriceWhenAdded] decimal(10,2) NOT NULL,
        [AddedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MktCartItem] PRIMARY KEY ([CartItemId]),
        CONSTRAINT [CK_MktCartItem_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [FK_MktCartItem_MktCart_CartId] FOREIGN KEY ([CartId]) REFERENCES [MktCart] ([CartId]) ON DELETE CASCADE,
        CONSTRAINT [FK_MktCartItem_MktListing_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [MktListing] ([ListingId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktListingImage] (
        [ListingImageId] bigint NOT NULL IDENTITY,
        [ListingId] bigint NOT NULL,
        [MediaId] uniqueidentifier NOT NULL,
        [SortOrder] tinyint NOT NULL DEFAULT CAST(0 AS tinyint),
        [IsPrimary] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MktListingImage] PRIMARY KEY ([ListingImageId]),
        CONSTRAINT [FK_MktListingImage_MktListing_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [MktListing] ([ListingId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktListingModeration] (
        [ListingModerationId] bigint NOT NULL IDENTITY,
        [ListingId] bigint NOT NULL,
        [ModeratorUserId] uniqueidentifier NOT NULL,
        [Decision] tinyint NOT NULL,
        [Reason] nvarchar(1000) NULL,
        [FromStatus] tinyint NOT NULL,
        [ToStatus] tinyint NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MktListingModeration] PRIMARY KEY ([ListingModerationId]),
        CONSTRAINT [FK_MktListingModeration_MktListing_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [MktListing] ([ListingId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktListingView] (
        [ListingViewId] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ListingId] bigint NOT NULL,
        [BookId] bigint NOT NULL,
        [ViewedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MktListingView] PRIMARY KEY ([ListingViewId]),
        CONSTRAINT [FK_MktListingView_MktListing_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [MktListing] ([ListingId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE TABLE [MktOrderItem] (
        [OrderItemId] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [ListingId] bigint NOT NULL,
        [BookId] bigint NOT NULL,
        [BookTitle] nvarchar(400) NOT NULL,
        [BookAuthors] nvarchar(600) NULL,
        [Condition] tinyint NOT NULL,
        [UnitPrice] decimal(10,2) NOT NULL,
        [Quantity] int NOT NULL,
        [LineTotal] decimal(10,2) NOT NULL,
        CONSTRAINT [PK_MktOrderItem] PRIMARY KEY ([OrderItemId]),
        CONSTRAINT [CK_MktOrderItem_LineTotal] CHECK ([LineTotal] = [UnitPrice] * [Quantity]),
        CONSTRAINT [CK_MktOrderItem_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [CK_MktOrderItem_UnitPrice] CHECK ([UnitPrice] > 0),
        CONSTRAINT [FK_MktOrderItem_MktListing_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [MktListing] ([ListingId]),
        CONSTRAINT [FK_MktOrderItem_MktOrder_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [MktOrder] ([OrderId]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktAddress_User] ON [MktAddress] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_MktAddress_Default] ON [MktAddress] ([UserId]) WHERE [IsDefault] = 1 AND [DeletedAt] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktAuthor_NormalizedName] ON [MktAuthor] ([NormalizedName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktBook_Category] ON [MktBook] ([CategoryId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktBook_SearchText] ON [MktBook] ([SearchText]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktBook_Title] ON [MktBook] ([Title]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_MktBook_Isbn13] ON [MktBook] ([Isbn13]) WHERE [Isbn13] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktBook_PublicId] ON [MktBook] ([PublicId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktBook_Slug] ON [MktBook] ([Slug]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktBookAuthor_Author] ON [MktBookAuthor] ([AuthorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktCart_User] ON [MktCart] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktCartItem_ListingId] ON [MktCartItem] ([ListingId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktCartItem_CartListing] ON [MktCartItem] ([CartId], [ListingId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktCategory_Parent] ON [MktCategory] ([ParentCategoryId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktCategory_Slug] ON [MktCategory] ([Slug]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListing_Book] ON [MktListing] ([BookId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListing_Condition] ON [MktListing] ([Condition]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListing_Price] ON [MktListing] ([Price]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_MktListing_Purchasable] ON [MktListing] ([Status], [QuantityAvailable]) WHERE [Status] = 4 AND [DeletedAt] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListing_Seller] ON [MktListing] ([SellerUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListing_StatusCreated] ON [MktListing] ([Status], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktListing_PublicId] ON [MktListing] ([PublicId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListingImage_Order] ON [MktListingImage] ([ListingId], [SortOrder]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_MktListingImage_Primary] ON [MktListingImage] ([ListingId]) WHERE [IsPrimary] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListingModeration_Decision] ON [MktListingModeration] ([Decision], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListingModeration_Listing] ON [MktListingModeration] ([ListingId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListingView_Book] ON [MktListingView] ([BookId], [ViewedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListingView_Listing] ON [MktListingView] ([ListingId], [ViewedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktListingView_User] ON [MktListingView] ([UserId], [ViewedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrder_Buyer] ON [MktOrder] ([BuyerUserId], [PlacedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrder_Checkout] ON [MktOrder] ([CheckoutId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrder_Seller] ON [MktOrder] ([SellerUserId], [Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrder_StatusPlaced] ON [MktOrder] ([Status], [PlacedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktOrder_OrderNumber] ON [MktOrder] ([OrderNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktOrder_PublicId] ON [MktOrder] ([PublicId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrderEvent_Order] ON [MktOrderEvent] ([OrderId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrderItem_Listing] ON [MktOrderItem] ([ListingId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktOrderItem_Order] ON [MktOrderItem] ([OrderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktPayment_ProviderRef] ON [MktPayment] ([ProviderReference]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktPayment_Status] ON [MktPayment] ([Status], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktPayment_Checkout] ON [MktPayment] ([CheckoutId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktPayment_Idempotency] ON [MktPayment] ([IdempotencyKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktPayment_PublicId] ON [MktPayment] ([PublicId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktRefreshToken_ReplacedByTokenId] ON [MktRefreshToken] ([ReplacedByTokenId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE INDEX [IX_MktRefreshToken_User] ON [MktRefreshToken] ([UserId], [ExpiresAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MktRefreshToken_TokenHash] ON [MktRefreshToken] ([TokenHash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__MktMigrationsHistory]
    WHERE [MigrationId] = N'20260901123727_InitialMarketplaceSchema'
)
BEGIN
    INSERT INTO [__MktMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260901123727_InitialMarketplaceSchema', N'8.0.11');
END;
GO

COMMIT;
GO

