using CMSEngineV2.Tests.TestSupport;
using CommonServices.DataHandling;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;
using static CMSEngineV2.Tests.TestSupport.Nodes;

namespace CMSEngineV2.Tests.EndToEnd
{
    // Signs in and drives the admin surface over HTTP: the full builder round trip
    // (open -> read document -> edit -> save -> reload -> verify), the authorization
    // boundary, and a smoke pass over every admin screen.
    [Collection("live site")]
    public class AdminAndBuilderTests
    {
        private static readonly JsonSerializerOptions Camel =
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        private readonly LiveSiteFixture site;
        private readonly DatabaseFixture db = new DatabaseFixture();

        public AdminAndBuilderTests(LiveSiteFixture site)
        {
            this.site = site;
            site.RequireSite();
        }

        private Guid HomePageId() => (Guid)db
            .Rows("SELECT TOP 1 PageID FROM CmsPage WHERE Slug = 'home' AND IsDeleted = 0")
            .Single()["PageID"];

        // ---------- authorization boundary ----------

        [Theory]
        [InlineData("cmsbuilder/pagelist")]
        [InlineData("cmsbuilder/addpage")]
        [InlineData("cmsbuilder/builder?pageid=00000000-0000-0000-0000-000000000000")]
        [InlineData("cmsbuilder/preview?pageid=00000000-0000-0000-0000-000000000000")]
        [InlineData("cmsbuilder/pagedocument?pageid=00000000-0000-0000-0000-000000000000")]
        [InlineData("cmsbuilder/contentsourcefields?sourceType=Reviews")]
        [InlineData("admin/dashboard")]
        [InlineData("admin/appsettingslist")]
        [InlineData("websitepage/reviewlist")]
        [InlineData("user/userlist")]
        public async Task An_anonymous_visitor_is_sent_to_the_login_page(string path)
        {
            using var response = await site.NoRedirect.GetAsync(path);

            Assert.Equal(HttpStatusCode.Found, response.StatusCode);
            Assert.Contains("/account/login", response.Headers.Location?.OriginalString ?? "",
                StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task An_anonymous_visitor_cannot_post_a_document()
        {
            var body = new StringContent(JsonSerializer.Serialize(Document(Section("x")), Camel),
                Encoding.UTF8, "application/json");
            using var response = await site.NoRedirect.PostAsync(
                "cmsbuilder/savedocument?pageId=" + HomePageId(), body);

            Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        }

        // ---------- login ----------

        [Fact]
        public async Task An_administrator_can_sign_in_and_reach_the_dashboard()
        {
            var client = await site.SignedInAsync();

            using var response = await client.GetAsync("admin/dashboard");
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.DoesNotContain("Cheerful", html, StringComparison.OrdinalIgnoreCase);
        }

        // ---------- the builder round trip ----------

        [Fact]
        public async Task The_builder_opens_with_the_page_document_embedded_for_the_canvas()
        {
            var client = await site.SignedInAsync();
            var pageId = HomePageId();

            using var response = await client.GetAsync("cmsbuilder/builder?pageid=" + pageId);
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("id=\"builderDocument\"", html);
            Assert.Contains("id=\"builderNodeTypes\"", html);
            Assert.Contains("id=\"builderSources\"", html);
            Assert.Contains("cms-builder-canvas.js", html);
            Assert.Contains($"src=\"/cmsbuilder/preview?pageid={pageId}&editable=true\"", html);
        }

        [Fact]
        public async Task The_document_the_builder_is_handed_matches_what_is_stored()
        {
            var client = await site.SignedInAsync();
            var pageId = HomePageId();

            using var response = await client.GetAsync("cmsbuilder/builder?pageid=" + pageId);
            var html = await response.Content.ReadAsStringAsync();

            var embedded = Regex.Match(html,
                "<script type=\"application/json\" id=\"builderDocument\">(?<json>.*?)</script>",
                RegexOptions.Singleline).Groups["json"].Value;
            var fromBuilder = JsonSerializer.Deserialize<CmsDocument>(embedded,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            var stored = await new AppJson().Deserialize<CmsDocument>(
                db.Scalar<string>("SELECT DocumentJson FROM CmsPage WHERE PageID = @id",
                    c => c.Parameters.AddWithValue("@id", pageId)));

            Assert.Equal(new AppJson().Serialize(stored), new AppJson().Serialize(fromBuilder));
        }

        [Fact]
        public async Task An_unknown_page_id_is_a_404_in_the_builder_not_a_crash()
        {
            var client = await site.SignedInAsync();

            using var builder = await client.GetAsync("cmsbuilder/builder?pageid=" + Guid.NewGuid());
            Assert.Equal(HttpStatusCode.NotFound, builder.StatusCode);

            using var preview = await client.GetAsync("cmsbuilder/preview?pageid=" + Guid.NewGuid());
            Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
        }

        [Fact]
        public async Task A_malformed_page_id_is_rejected_rather_than_throwing()
        {
            var client = await site.SignedInAsync();
            using var response = await client.GetAsync("cmsbuilder/builder?pageid=not-a-guid");
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest
                        || response.StatusCode == HttpStatusCode.NotFound,
                $"expected 400 or 404, got {(int)response.StatusCode}");
        }

        [Fact]
        public async Task Edit_save_reload_survives_a_full_server_round_trip()
        {
            var client = await site.SignedInAsync();

            // Work on a page this test owns, never on real content.
            var pageId = Guid.NewGuid();
            var slug = "zz-e2e-" + pageId.ToString("N");
            db.Execute(
                @"INSERT INTO CmsPage (PageID, Title, Slug, Status, PageType, IsActive, IsDeleted, AddedOn)
                  VALUES (@id, 'E2E test page', @slug, 0, 'Generic', 1, 0, GETDATE())",
                c => { c.Parameters.AddWithValue("@id", pageId); c.Parameters.AddWithValue("@slug", slug); });

            try
            {
                // Opening the builder must create a document for a brand-new blank page.
                using (var open = await client.GetAsync("cmsbuilder/builder?pageid=" + pageId))
                {
                    Assert.Equal(HttpStatusCode.OK, open.StatusCode);
                }
                Assert.Equal(1, db.Scalar<int>("SELECT ISJSON(DocumentJson) FROM CmsPage WHERE PageID=@id",
                    c => c.Parameters.AddWithValue("@id", pageId)));

                // Save a real tree the way the canvas does: whole document, camelCase JSON.
                var document = Document(
                    Section("e2e-sec", Container("e2e-con",
                        Heading("End to end heading", "e2e-hd", "h1"),
                        Text("End to end body", "e2e-txt"))));
                document.Root[0].Style["variant"] = "hero";
                document.Root[0].HideOn("mobile");

                using (var save = await client.PostAsync("cmsbuilder/savedocument?pageId=" + pageId,
                           new StringContent(JsonSerializer.Serialize(document, Camel), Encoding.UTF8, "application/json")))
                {
                    Assert.Equal(HttpStatusCode.OK, save.StatusCode);
                }

                // Reload through the read endpoint the builder uses.
                using (var read = await client.GetAsync("cmsbuilder/pagedocument?pageid=" + pageId))
                {
                    var reloaded = JsonSerializer.Deserialize<CmsDocument>(
                        await read.Content.ReadAsStringAsync(),
                        new JsonSerializerOptions(JsonSerializerDefaults.Web));

                    Assert.Single(reloaded.Root);
                    Assert.Equal("e2e-sec", reloaded.Root[0].Id);
                    Assert.Equal("hero", reloaded.Root[0].Style["variant"]);
                    Assert.True(reloaded.Root[0].Responsive["mobile"].Hidden);
                    Assert.Equal("End to end heading", reloaded.Root[0].Children[0].Children[0].Props["text"]);
                }

                // And it must actually render.
                using (var preview = await client.GetAsync($"cmsbuilder/preview?pageid={pageId}"))
                {
                    var html = await preview.Content.ReadAsStringAsync();
                    Assert.Contains("End to end heading", html);
                    Assert.Contains("data-node-id=\"e2e-hd\"", html);
                    Assert.Contains("<h1", html);
                }
            }
            finally
            {
                db.Execute("DELETE FROM CmsPage WHERE PageID = @id",
                    c => c.Parameters.AddWithValue("@id", pageId));
            }
        }

        [Fact]
        public async Task Every_style_setting_the_catalog_offers_reaches_the_rendered_html()
        {
            // Regression guard for a defect this audit found: a Heading is the one node
            // the renderer builds by hand rather than as literal markup, and it was
            // emitting no style attribute at all - so the Alignment control the settings
            // panel offers on a heading silently did nothing.
            var client = await site.SignedInAsync();

            var pageId = Guid.NewGuid();
            db.Execute(
                @"INSERT INTO CmsPage (PageID, Title, Slug, Status, PageType, IsActive, IsDeleted, AddedOn)
                  VALUES (@id, 'Style test page', @slug, 0, 'Generic', 1, 0, GETDATE())",
                c =>
                {
                    c.Parameters.AddWithValue("@id", pageId);
                    c.Parameters.AddWithValue("@slug", "zz-style-" + pageId.ToString("N"));
                });

            try
            {
                var heading = Heading("Aligned heading", "st-hd", "h3").WithStyle("align", "right");
                var text = Text("Aligned text", "st-txt").WithStyle("align", "center");
                var row = Row("st-row", Column("st-col", heading, text))
                    .WithStyle("columns", "2").WithStyle("gap", "42px");
                var spacer = Node(CmsNodeType.Spacer, "st-spacer").WithStyle("height", "77px");
                var section = Section("st-sec", Container("st-con", row, spacer))
                    .WithStyle("align", "left");
                section.HideOn("tablet");

                using (var save = await client.PostAsync("cmsbuilder/savedocument?pageId=" + pageId,
                           new StringContent(JsonSerializer.Serialize(Document(section), Camel),
                               Encoding.UTF8, "application/json")))
                {
                    Assert.Equal(HttpStatusCode.OK, save.StatusCode);
                }

                using var preview = await client.GetAsync("cmsbuilder/preview?pageid=" + pageId);
                var html = await preview.Content.ReadAsStringAsync();

                // Alignment is emitted as a class so the stylesheet can use it for flex
                // alignment as well as text-align; columns drive a custom property so a
                // per-breakpoint override can replace the value without a new rule.
                Assert.Matches("<h3[^>]*cms-align-right[^>]*data-node-id=\"st-hd\"", html);
                Assert.Matches("<p[^>]*cms-align-center[^>]*data-node-id=\"st-txt\"", html);
                Assert.Matches("<section[^>]*cms-align-left[^>]*data-node-id=\"st-sec\"", html);
                Assert.Contains("--cms-row-columns:2;", html);
                Assert.Contains("column-gap:42px", html);
                Assert.Contains("height:77px", html);
                Assert.Contains("cms-hide-tablet", html);
            }
            finally
            {
                db.Execute("DELETE FROM CmsPage WHERE PageID = @id",
                    c => c.Parameters.AddWithValue("@id", pageId));
            }
        }

        [Fact]
        public async Task A_save_with_no_body_is_rejected_with_a_message_not_a_500()
        {
            var client = await site.SignedInAsync();
            using var response = await client.PostAsync("cmsbuilder/savedocument?pageId=" + HomePageId(),
                new StringContent("null", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task A_save_with_malformed_json_is_rejected_rather_than_stored()
        {
            var client = await site.SignedInAsync();
            var pageId = HomePageId();
            var before = db.Scalar<string>("SELECT DocumentJson FROM CmsPage WHERE PageID=@id",
                c => c.Parameters.AddWithValue("@id", pageId));

            using var response = await client.PostAsync("cmsbuilder/savedocument?pageId=" + pageId,
                new StringContent("{ not json", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(before, db.Scalar<string>("SELECT DocumentJson FROM CmsPage WHERE PageID=@id",
                c => c.Parameters.AddWithValue("@id", pageId)));
        }

        [Fact]
        public async Task The_editable_preview_carries_the_selection_wiring_the_canvas_needs()
        {
            var client = await site.SignedInAsync();
            var pageId = HomePageId();

            using var response = await client.GetAsync($"cmsbuilder/preview?pageid={pageId}&editable=true");
            var html = await response.Content.ReadAsStringAsync();

            Assert.Contains("cms-editing", html);
            Assert.Contains("cms-node-selected", html);
            Assert.Contains("cms-highlight-node", html);
            Assert.Contains("cms-canvas-ready", html);
            Assert.Contains("data-node-id=", html);
        }

        [Fact]
        public async Task The_non_editable_preview_carries_none_of_it()
        {
            var client = await site.SignedInAsync();

            using var response = await client.GetAsync($"cmsbuilder/preview?pageid={HomePageId()}");
            var html = await response.Content.ReadAsStringAsync();

            Assert.DoesNotContain("cms-editing", html);
            Assert.DoesNotContain("cms-highlight-node", html);
        }

        [Fact]
        public async Task The_content_source_field_endpoint_answers_for_every_registered_source()
        {
            var client = await site.SignedInAsync();

            foreach (var source in new[] { "Reviews", "Gallery", "Members", "Events" })
            {
                using var response = await client.GetAsync("cmsbuilder/contentsourcefields?sourceType=" + source);
                var json = await response.Content.ReadAsStringAsync();

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                using var parsed = JsonDocument.Parse(json);
                Assert.True(parsed.RootElement.GetArrayLength() > 0, $"{source} advertised no fields");
                Assert.True(parsed.RootElement[0].TryGetProperty("fieldName", out _));
            }
        }

        [Fact]
        public async Task An_unknown_content_source_returns_an_empty_list_not_an_error()
        {
            var client = await site.SignedInAsync();
            using var response = await client.GetAsync("cmsbuilder/contentsourcefields?sourceType=NoSuchThing");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("[]", (await response.Content.ReadAsStringAsync()).Trim());
        }

        // ---------- admin screens ----------

        public static IEnumerable<object[]> AdminScreens() => new[]
        {
            new object[] { "admin/dashboard" },
            new object[] { "cmsbuilder/pagelist" },
            new object[] { "cmsbuilder/addpage" },
            new object[] { "admin/appsettingslist" },
            new object[] { "admin/siteinfo" },
            new object[] { "admin/addnewmenu" },
            new object[] { "admin/gallerylist" },
            new object[] { "admin/contactuslist" },
            new object[] { "admin/messagelist" },
            new object[] { "admin/rolelist" },
            new object[] { "websitepage/reviewlist" },
            new object[] { "websitepage/memberlist" },
            new object[] { "websitepage/eventlist" },
            new object[] { "websitepage/bloglist" },
            new object[] { "user/userlist" },
            new object[] { "permission/grouplist" },
            new object[] { "permission/showlist" },
            new object[] { "permission/givepermission" },
            new object[] { "collection/collectionlist" },
            new object[] { "collection/countrylist" },
            new object[] { "email/emailtemplatelist" },
            new object[] { "clientsitemenu/addclientsitemenu" },
        };

        [Theory]
        [MemberData(nameof(AdminScreens))]
        public async Task Every_admin_screen_still_loads(string path)
        {
            var client = await site.SignedInAsync();
            using var response = await client.GetAsync(path);
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.DoesNotContain("An unhandled exception", html, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [MemberData(nameof(AdminScreens))]
        public async Task No_admin_screen_mentions_the_previous_owners_product(string path)
        {
            var client = await site.SignedInAsync();
            using var response = await client.GetAsync(path);
            var html = await response.Content.ReadAsStringAsync();

            foreach (var term in new[] { "Cheerful", "TravelSite", "TourPackage", "TravelDestination", "Himalaya" })
            {
                Assert.DoesNotContain(term, html, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public async Task The_retired_section_editing_routes_are_gone()
        {
            var client = await site.SignedInAsync();

            foreach (var path in new[]
                     {
                         "cmsbuilder/sectionlist", "cmsbuilder/addsection",
                         "cmsbuilder/deletesection", "cmsbuilder/reordersections",
                     })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            }
        }

        [Fact]
        public async Task The_admin_menu_offers_no_route_from_the_previous_owners_product()
        {
            var client = await site.SignedInAsync();
            using var response = await client.GetAsync("admin/dashboard");
            var html = await response.Content.ReadAsStringAsync();

            Assert.DoesNotContain("/travel/", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("/travelsite/", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("/cmsbuilder/pagelist", html);
        }
    }
}
