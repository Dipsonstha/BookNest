/* =====================================================================
   Remove the CheerfulHolidays/travel legacy from the live CMS database.
   Idempotent (every step is guarded) and scoped to the database the app
   actually uses (`CMS` - see appsettings.json ConnectionStrings). The old
   travel-*.sql scripts targeted a separate, unused `Cheerfulholiday`
   database and are being removed from the repo, not run.

   Confirmed via audit: TourBookings/TravelInquiries/NewsletterSubscribers
   are empty in this database - no real customer/lead data is lost here,
   only demo/seed content (173 rows total across the 10 tables).
   ===================================================================== */
USE [CMS];
GO
SET QUOTED_IDENTIFIER ON;
GO

/* Drop children before the parents they FK to. */
IF OBJECT_ID('dbo.TourBookings', 'U') IS NOT NULL DROP TABLE dbo.TourBookings;
GO
IF OBJECT_ID('dbo.TourItineraryDays', 'U') IS NOT NULL DROP TABLE dbo.TourItineraryDays;
GO
IF OBJECT_ID('dbo.TravelFaqs', 'U') IS NOT NULL DROP TABLE dbo.TravelFaqs;
GO
IF OBJECT_ID('dbo.TourPackages', 'U') IS NOT NULL DROP TABLE dbo.TourPackages;
GO
IF OBJECT_ID('dbo.TravelDestinations', 'U') IS NOT NULL DROP TABLE dbo.TravelDestinations;
GO
IF OBJECT_ID('dbo.HeroBanners', 'U') IS NOT NULL DROP TABLE dbo.HeroBanners;
GO
IF OBJECT_ID('dbo.Testimonials', 'U') IS NOT NULL DROP TABLE dbo.Testimonials;
GO
IF OBJECT_ID('dbo.TravelInformation', 'U') IS NOT NULL DROP TABLE dbo.TravelInformation;
GO
IF OBJECT_ID('dbo.TravelInquiries', 'U') IS NOT NULL DROP TABLE dbo.TravelInquiries;
GO
IF OBJECT_ID('dbo.NewsletterSubscribers', 'U') IS NOT NULL DROP TABLE dbo.NewsletterSubscribers;
GO

/* Wholly travel-specific AppSettings record. */
DELETE FROM dbo.AppSettings WHERE SettingName = 'TravelSiteSettings';
GO

/* Reset only the travel-specific VALUES on the generic "site info" branding
   record - the fields themselves (colors, fonts, logo path, contact info)
   are generic infra and stay; they just get neutral placeholder values.
   One UPDATE per field: simpler to verify than one giant nested chain. */
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.WebsiteName', 'My Website') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Description', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Email', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.PhoneNumber', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Location', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.City', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.PostalCode', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Country', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Logo', NULL) WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.GoogleMap', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Facebook', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Instagram', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Linkedin', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Twitter', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.TikTok', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Youtube', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Whatsapp', '') WHERE SettingName = 'site info';
GO
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Viber', '') WHERE SettingName = 'site info';
GO

/* The outbound-mail sender display name. This is the From name on every email the
   CMS sends, so a stale value here is the one piece of prior-client branding that
   reaches people outside the system. Found by the audit's admin regression test. */
UPDATE dbo.AppSettings SET Settings = JSON_MODIFY(Settings, '$.Name', 'My Website')
WHERE SettingName = 'SMTP' AND ISJSON(Settings) = 1
  AND JSON_VALUE(Settings, '$.Name') = 'Cheerful Holiday';
GO

/* Travel admin menu: "Travel CMS" and "Bookings & Leads" groups + children. */
DELETE FROM dbo.AppMenu WHERE MenuID IN (
    'A1000000-0000-0000-0000-000000000001', -- Travel CMS (parent)
    'A71F9ED7-7857-49C2-9C72-52C0FBE9CCBD', -- Hero Banners
    'E7089798-5948-4374-AB4D-B66FE6103A35', -- Destinations
    '0B3B09C4-5D72-4B84-B976-0BE20BC0E6D2', -- Tour Packages
    '029655BC-A8D8-49AF-BBE2-092D4F0E4FA3', -- Testimonials
    '4662B5A6-ABE5-4F2B-959E-342D6BAAE5DB', -- Travel Information
    '9DC972B0-45DC-4351-8C71-9CBBC8D9ACE0', -- FAQs
    'A1000000-0000-0000-0000-000000000002', -- Bookings & Leads (parent)
    '65AB4A56-E1F5-49EA-BC9A-E422F59D206A', -- Tour Bookings
    '362815DB-2E6D-4C12-9FA5-C3EE35BCFA7C', -- Inquiries
    'CBE547C6-DBB2-4129-8488-FB4BDDED44A0'  -- Newsletter Subscribers
);
GO

/* Travel demo photos seeded into the generic Gallery table by the old
   travel-content-migration.sql. The Gallery TABLE is generic infrastructure
   and stays; only these travel rows go. They also point at
   wwwroot/media/travel/* image files that no longer exist. */
DELETE FROM dbo.Gallery
WHERE Image LIKE '%media%travel%'
   OR CoverImage LIKE '%media%travel%'
   OR GalleryName LIKE 'CH Live Site:%';
GO
