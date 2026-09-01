/* =====================================================================
   Website Builder - composition document storage.

   Adds CmsPage.DocumentJson: the recursive node tree (Section > Container >
   Row > Column > Components) for a page, stored as one JSON document so a
   save is atomic and undo/redo + draft/publish can work on snapshots.

   Additive and idempotent. The existing flat CmsSection table is untouched
   and still renders any page that has no document yet.
   ===================================================================== */
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.CmsPage') AND name = 'DocumentJson')
    ALTER TABLE dbo.CmsPage ADD DocumentJson nvarchar(max) NULL;
GO
