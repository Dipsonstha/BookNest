/* =====================================================================
   Website Builder - Phase 1 schema
   Generic Page/Section engine that replaces AppPages/HomePageSection/
   ClientSiteHomePages for builder-driven pages. Idempotent: safe to run
   multiple times. AppPages/HomePageSection/ClientSiteHomePages are left
   untouched by this script.
   ===================================================================== */
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------- CmsPage ---------------- */
IF OBJECT_ID('dbo.CmsPage', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CmsPage (
        PageID          uniqueidentifier NOT NULL PRIMARY KEY DEFAULT NEWID(),
        Title           nvarchar(200)    NOT NULL,
        Slug            nvarchar(200)    NOT NULL,
        Status          int              NOT NULL DEFAULT 0,        -- 0=Draft, 1=Published
        PageType        nvarchar(50)     NOT NULL DEFAULT 'Generic',
        LayoutTemplate  nvarchar(100)    NULL,
        IsActive        bit              NOT NULL DEFAULT 1,
        IsDeleted       bit              NOT NULL DEFAULT 0,
        AddedOn         datetime         NULL,
        AddedBy         uniqueidentifier NULL,
        UpdatedOn       datetime         NULL,
        UpdatedBy       uniqueidentifier NULL,
        DeletedOn       datetime         NULL,
        DeletedBy       uniqueidentifier NULL
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CmsPage_Slug')
    CREATE UNIQUE INDEX UX_CmsPage_Slug ON dbo.CmsPage(Slug) WHERE IsDeleted = 0;
GO

/* ---------------- CmsSection ---------------- */
IF OBJECT_ID('dbo.CmsSection', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CmsSection (
        SectionID          uniqueidentifier NOT NULL PRIMARY KEY DEFAULT NEWID(),
        PageID             uniqueidentifier NOT NULL,
        SectionType        nvarchar(50)     NOT NULL,               -- 'RichText' | 'CardGrid'
        ContentSourceType  nvarchar(50)     NOT NULL DEFAULT 'Manual', -- key into the Content Source Registry
        OrderIndex         int              NOT NULL DEFAULT 0,
        Title              nvarchar(200)    NULL,
        Subtitle           nvarchar(500)    NULL,
        LayoutVariant      nvarchar(50)     NULL,
        ManualContentJson  nvarchar(max)    NULL,                    -- used when ContentSourceType='Manual'
        FieldMappingJson   nvarchar(max)    NULL,                    -- used when ContentSourceType<>'Manual'
        DisplayRulesJson   nvarchar(max)    NULL,
        IsActive           bit              NOT NULL DEFAULT 1,
        IsDeleted          bit              NOT NULL DEFAULT 0,
        AddedOn            datetime         NULL,
        AddedBy            uniqueidentifier NULL,
        UpdatedOn          datetime         NULL,
        UpdatedBy          uniqueidentifier NULL,
        DeletedOn          datetime         NULL,
        DeletedBy          uniqueidentifier NULL,
        CONSTRAINT FK_CmsSection_Page FOREIGN KEY (PageID) REFERENCES dbo.CmsPage(PageID) ON DELETE CASCADE
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CmsSection_Page' AND object_id = OBJECT_ID('dbo.CmsSection'))
    CREATE INDEX IX_CmsSection_Page ON dbo.CmsSection(PageID, OrderIndex);
GO
