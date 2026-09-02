-- BookNest marketplace: starter category tree.
--
-- Data only. Creates no schema object and alters nothing existing. Idempotent - matched on
-- Slug, which carries a unique index, so re-running changes nothing.
--
-- The CMS's own AppCategory table holds twenty jewellery categories belonging to a previous
-- product and is not used by the marketplace; see MktCategory's documentation for why the
-- marketplace owns its own taxonomy.
--
-- Run with:  sqlcmd -S .\SQLEXPRESS -E -C -I -d booknest -i seed-categories.sql

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @roots TABLE (Name nvarchar(120), Slug nvarchar(140), DisplayOrder int);

INSERT INTO @roots (Name, Slug, DisplayOrder) VALUES
    (N'Academic',            N'academic',            10),
    (N'Fiction',             N'fiction',             20),
    (N'Non-fiction',         N'non-fiction',         30),
    (N'Children & Young Adult', N'children-young-adult', 40),
    (N'Competitive Exams',   N'competitive-exams',   50),
    (N'Reference',           N'reference',           60);

INSERT INTO MktCategory (Name, Slug, ParentCategoryId, DisplayOrder, IsActive, CreatedAt)
SELECT r.Name, r.Slug, NULL, r.DisplayOrder, 1, SYSUTCDATETIME()
FROM @roots r
WHERE NOT EXISTS (SELECT 1 FROM MktCategory c WHERE c.Slug = r.Slug);

DECLARE @children TABLE (ParentSlug nvarchar(140), Name nvarchar(120), Slug nvarchar(140), DisplayOrder int);

INSERT INTO @children (ParentSlug, Name, Slug, DisplayOrder) VALUES
    (N'academic',    N'School (Grades 1-10)',   N'school',                 10),
    (N'academic',    N'Higher Secondary (+2)',  N'higher-secondary',       20),
    (N'academic',    N'Bachelor',               N'bachelor',               30),
    (N'academic',    N'Master',                 N'master',                 40),
    (N'academic',    N'Engineering',            N'engineering',            50),
    (N'academic',    N'Medical',                N'medical',                60),
    (N'academic',    N'Management',             N'management',             70),
    (N'fiction',     N'Literary Fiction',       N'literary-fiction',       10),
    (N'fiction',     N'Mystery & Thriller',     N'mystery-thriller',       20),
    (N'fiction',     N'Science Fiction & Fantasy', N'science-fiction-fantasy', 30),
    (N'fiction',     N'Nepali Literature',      N'nepali-literature',      40),
    (N'non-fiction', N'Biography & Memoir',     N'biography-memoir',       10),
    (N'non-fiction', N'History',                N'history',                20),
    (N'non-fiction', N'Business & Economics',   N'business-economics',     30),
    (N'non-fiction', N'Self-help',              N'self-help',              40),
    (N'non-fiction', N'Technology & Computing', N'technology-computing',   50),
    (N'children-young-adult', N'Picture Books', N'picture-books',          10),
    (N'children-young-adult', N'Young Adult',   N'young-adult',            20),
    (N'competitive-exams',    N'Loksewa',       N'loksewa',                10),
    (N'competitive-exams',    N'IELTS & TOEFL', N'ielts-toefl',            20),
    (N'reference',   N'Dictionaries',           N'dictionaries',           10),
    (N'reference',   N'Atlases & Maps',         N'atlases-maps',           20);

INSERT INTO MktCategory (Name, Slug, ParentCategoryId, DisplayOrder, IsActive, CreatedAt)
SELECT ch.Name, ch.Slug, p.CategoryId, ch.DisplayOrder, 1, SYSUTCDATETIME()
FROM @children ch
JOIN MktCategory p ON p.Slug = ch.ParentSlug
WHERE NOT EXISTS (SELECT 1 FROM MktCategory c WHERE c.Slug = ch.Slug);

COMMIT TRANSACTION;

SELECT COUNT(*) AS TotalCategories,
       SUM(CASE WHEN ParentCategoryId IS NULL THEN 1 ELSE 0 END) AS RootCategories
FROM MktCategory;
