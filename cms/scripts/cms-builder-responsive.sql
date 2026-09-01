/* =====================================================================
   Website Builder - Phase 2 addition: per-section responsive visibility.
   Idempotent, additive only - no existing column/table is touched.
   ===================================================================== */
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.CmsSection') AND name = 'ResponsiveJson')
    ALTER TABLE dbo.CmsSection ADD ResponsiveJson nvarchar(max) NULL;
GO
