/*
   Phase 2C - design system.

   Adds the CmsTheme table: the site's design tokens, stored the same way a page is
   stored - one JSON document in one column. Only values that differ from the schema
   defaults are kept, so adding a token to ThemeTokenSchema never requires touching
   stored rows.

   Idempotent and additive. Nothing existing is altered or dropped.
*/
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.CmsTheme', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CmsTheme
    (
        ThemeID     uniqueidentifier NOT NULL CONSTRAINT PK_CmsTheme PRIMARY KEY,
        Name        nvarchar(100)    NOT NULL CONSTRAINT DF_CmsTheme_Name    DEFAULT (N'Default'),
        IsDefault   bit              NOT NULL CONSTRAINT DF_CmsTheme_Default DEFAULT (0),
        TokensJson  nvarchar(max)    NULL,
        IsActive    bit              NOT NULL CONSTRAINT DF_CmsTheme_Active  DEFAULT (1),
        IsDeleted   bit              NOT NULL CONSTRAINT DF_CmsTheme_Deleted DEFAULT (0),
        AddedOn     datetime         NULL,
        AddedBy     uniqueidentifier NULL,
        UpdatedOn   datetime         NULL,
        UpdatedBy   uniqueidentifier NULL,
        DeletedOn   datetime         NULL,
        DeletedBy   uniqueidentifier NULL
    );
END
GO

/* Exactly one active theme. A filtered unique index states that as a rule rather
   than leaving it to the service to remember. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CmsTheme_SingleDefault')
BEGIN
    CREATE UNIQUE INDEX UX_CmsTheme_SingleDefault
        ON dbo.CmsTheme (IsDefault)
        WHERE IsDefault = 1 AND IsDeleted = 0;
END
GO

/* Seed the one row. Empty tokens means "every value comes from the schema default,
   or from the existing branding record where the token declares a legacy source" -
   so an existing site keeps its colours and fonts until someone edits the theme. */
IF NOT EXISTS (SELECT 1 FROM dbo.CmsTheme WHERE IsDefault = 1 AND IsDeleted = 0)
BEGIN
    INSERT INTO dbo.CmsTheme (ThemeID, Name, IsDefault, TokensJson, IsActive, IsDeleted, AddedOn)
    VALUES (NEWID(), N'Default', 1, N'{"SchemaVersion":1,"Values":{}}', 1, 0, GETDATE());
END
GO
