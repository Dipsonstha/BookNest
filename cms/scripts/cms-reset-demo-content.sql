/* =====================================================================
   Clear leftover per-client business data from prior verticals so a fresh
   CMS starts empty, then seed one neutral demo homepage that exercises the
   generic Website Builder (CmsPage -> CmsSection -> ContentSource).

   Generic TABLES are untouched - only rows belonging to previous clients'
   websites are removed. Safe to re-run: the demo page is keyed by slug.
   ===================================================================== */
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

/* ---- 1. Clear prior-client business data -------------------------- */

/* Old college-template events (BIT / B.Tech.ED(IT) / Radiant College). */
DELETE FROM dbo.AppEvent;
GO

/* Junk placeholder reviews left over from development testing. */
DELETE FROM dbo.AppReview;
GO

/* Scratch CmsPages created while building the Builder. Sections cascade
   via FK_CmsSection_Page (ON DELETE CASCADE). */
DELETE FROM dbo.CmsPage WHERE Slug IN ('home, aboutus', 'Test');
GO

/* ---- 2. Neutral demo content for the generic content sources ------- */

INSERT INTO dbo.AppReview (Id, Title, OrderNo, Image, Description, Link, IsActive, IsDeleted, AddedOn, AddedBy)
SELECT NEWID(), v.Title, v.OrderNo, NULL, v.Description, NULL, 1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'
FROM (VALUES
    ('Sarah Mitchell', 1, 'The team delivered exactly what we needed, on time and without fuss. Communication was clear from day one.'),
    ('David Chen',     2, 'Professional, responsive and genuinely invested in getting the details right. We would happily work with them again.'),
    ('Priya Raman',    3, 'A straightforward process and a result that exceeded what we had planned for. Highly recommended.')
) AS v(Title, OrderNo, Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.AppReview WHERE IsDeleted = 0);
GO

/* ---- 3. Demo homepage ---------------------------------------------- */

DECLARE @PageID uniqueidentifier;

SELECT @PageID = PageID FROM dbo.CmsPage WHERE Slug = 'home' AND IsDeleted = 0;

IF @PageID IS NULL
BEGIN
    SET @PageID = NEWID();
    INSERT INTO dbo.CmsPage (PageID, Title, Slug, Status, PageType, IsActive, IsDeleted, AddedOn, AddedBy)
    VALUES (@PageID, 'Home', 'home', 1, 'Home', 1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000');
END

/* Rebuild this page's sections so re-running gives a known-good layout. */
DELETE FROM dbo.CmsSection WHERE PageID = @PageID;

INSERT INTO dbo.CmsSection
    (SectionID, PageID, SectionType, ContentSourceType, OrderIndex, Title, Subtitle,
     LayoutVariant, ManualContentJson, FieldMappingJson, DisplayRulesJson, ResponsiveJson,
     IsActive, IsDeleted, AddedOn, AddedBy)
VALUES
    /* Hero */
    (NEWID(), @PageID, 'RichText', 'Manual', 1,
     'Build your website, without code',
     'Design pages visually, connect your own content, and publish when you are ready.',
     'hero',
     '{"Html":"<p>Start from a template or a blank page. Add sections, choose layouts, and edit everything directly in the visual builder.</p>","ImageUrl":null,"ButtonText":"Get started","ButtonUrl":"/cmsbuilder/pagelist"}',
     NULL, NULL, '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'),

    /* About */
    (NEWID(), @PageID, 'RichText', 'Manual', 2,
     'About',
     'A short introduction to who you are.',
     'text',
     '{"Html":"<p>Replace this text with your own story. Use the builder to change the heading, body copy, image and button on any section.</p>","ImageUrl":null,"ButtonText":null,"ButtonUrl":null}',
     NULL, NULL, '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'),

    /* Features */
    (NEWID(), @PageID, 'RichText', 'Manual', 3,
     'What you can do',
     'Every section on this page was built with the tools you have.',
     'text',
     '{"Html":"<ul><li><strong>Visual editing</strong> - click any section in the preview to edit it.</li><li><strong>Reusable layouts</strong> - pick a section type and a column layout.</li><li><strong>Your own content</strong> - bind a section to your reviews, gallery, team or events.</li><li><strong>Responsive control</strong> - show or hide sections per device.</li></ul>","ImageUrl":null,"ButtonText":null,"ButtonUrl":null}',
     NULL, NULL, '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'),

    /* Testimonials - bound to the generic Reviews content source */
    (NEWID(), @PageID, 'CardGrid', 'Reviews', 4,
     'What people say',
     NULL,
     'grid-3col',
     NULL,
     '{"Mappings":{"Title":"Title","Description":"Description"}}',
     '{"ItemCount":3,"Columns":3,"SortBy":"OrderNo","SortDescending":false,"Filters":{},"ButtonText":null,"ButtonUrl":null}',
     '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'),

    /* Gallery - bound to the generic Gallery content source (empty until images are uploaded) */
    (NEWID(), @PageID, 'CardGrid', 'Gallery', 5,
     'Gallery',
     'Upload images under Client Pages to fill this section.',
     'grid-4col',
     NULL,
     '{"Mappings":{"Title":"GalleryName","Image":"Image"}}',
     '{"ItemCount":8,"Columns":4,"SortBy":"DisplayOrder","SortDescending":false,"Filters":{},"ButtonText":null,"ButtonUrl":null}',
     '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'),

    /* Call to action */
    (NEWID(), @PageID, 'RichText', 'Manual', 6,
     'Ready to start?',
     NULL,
     'text',
     '{"Html":"<p>Open the builder and make this page your own.</p>","ImageUrl":null,"ButtonText":"Open the builder","ButtonUrl":"/cmsbuilder/pagelist"}',
     NULL, NULL, '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000'),

    /* Contact */
    (NEWID(), @PageID, 'RichText', 'Manual', 7,
     'Contact',
     'Add your address, phone and email here.',
     'text',
     '{"Html":"<p>Set your real contact details in the branding panel, then reference them here.</p>","ImageUrl":null,"ButtonText":null,"ButtonUrl":null}',
     NULL, NULL, '{"HideOnDesktop":false,"HideOnTablet":false,"HideOnMobile":false}',
     1, 0, GETDATE(), '00000000-0000-0000-0000-000000000000');
GO
