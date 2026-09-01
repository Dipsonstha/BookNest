/*
   Demo content for the sample homepage.

   Six neutral Gallery rows pointing at the abstract SVG panels in
   wwwroot/media/demo. They exist so the Gallery-bound section on the demo page has
   something to render; they carry no client, industry or product assumption.

   Idempotent, and safe to delete: the marker in GalleryName is what identifies them.

       DELETE FROM dbo.Gallery WHERE GalleryName LIKE 'Sample project%';
*/
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Gallery WHERE GalleryName LIKE 'Sample project%')
BEGIN
    INSERT INTO dbo.Gallery
        (GalleryID, GalleryName, Image, CoverImage, Category,
         IsActive, IsDeleted, IsFeatured, DisplayOrder, AddedOn)
    VALUES
        (NEWID(), N'Sample project one',   N'/media/demo/panel-1.svg', N'/media/demo/panel-1.svg', N'Demo', 1, 0, 0, 1, GETDATE()),
        (NEWID(), N'Sample project two',   N'/media/demo/panel-2.svg', N'/media/demo/panel-2.svg', N'Demo', 1, 0, 0, 2, GETDATE()),
        (NEWID(), N'Sample project three', N'/media/demo/panel-3.svg', N'/media/demo/panel-3.svg', N'Demo', 1, 0, 0, 3, GETDATE()),
        (NEWID(), N'Sample project four',  N'/media/demo/panel-4.svg', N'/media/demo/panel-4.svg', N'Demo', 1, 0, 0, 4, GETDATE()),
        (NEWID(), N'Sample project five',  N'/media/demo/panel-5.svg', N'/media/demo/panel-5.svg', N'Demo', 1, 0, 0, 5, GETDATE()),
        (NEWID(), N'Sample project six',   N'/media/demo/panel-6.svg', N'/media/demo/panel-6.svg', N'Demo', 1, 0, 0, 6, GETDATE());
END
GO
