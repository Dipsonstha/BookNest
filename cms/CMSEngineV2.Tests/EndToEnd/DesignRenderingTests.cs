using CMSEngineV2.Tests.TestSupport;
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
    // Proves the whole path for the design system: a document saved through the
    // builder's own endpoint comes back as HTML with the rules it needs. Unit tests
    // cover the compiler in isolation; these cover the seam between it, the Razor
    // layer and the response a visitor actually receives.
    [Collection("live site")]
    public class DesignRenderingTests : IDisposable
    {
        private const string Marker = "zz-design-";

        private static readonly JsonSerializerOptions Camel =
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        private readonly LiveSiteFixture site;
        private readonly DatabaseFixture db = new DatabaseFixture();

        public DesignRenderingTests(LiveSiteFixture site)
        {
            this.site = site;
            site.RequireSite();
            Cleanup();
        }

        public void Dispose() => Cleanup();

        private void Cleanup() => db.Execute($"DELETE FROM CmsPage WHERE Slug LIKE '{Marker}%'");

        // Saves a document the way the canvas does and returns the rendered preview HTML.
        private async Task<string> RenderAsync(CmsDocument document)
        {
            var client = await site.SignedInAsync();
            var pageId = Guid.NewGuid();
            db.Execute(
                @"INSERT INTO CmsPage (PageID, Title, Slug, Status, PageType, IsActive, IsDeleted, AddedOn)
                  VALUES (@id, 'Design test', @slug, 0, 'Generic', 1, 0, GETDATE())",
                c =>
                {
                    c.Parameters.AddWithValue("@id", pageId);
                    c.Parameters.AddWithValue("@slug", Marker + pageId.ToString("N"));
                });

            using var save = await client.PostAsync("cmsbuilder/savedocument?pageId=" + pageId,
                new StringContent(JsonSerializer.Serialize(document, Camel), Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.OK, save.StatusCode);

            using var response = await client.GetAsync("cmsbuilder/preview?pageid=" + pageId);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }

        private static string GeneratedCss(string html)
        {
            var matches = Regex.Matches(html, "<style>(.*?)</style>", RegexOptions.Singleline);
            return string.Join("\n", matches.Select(m => m.Groups[1].Value));
        }

        [Fact]
        public async Task A_full_set_of_design_properties_reaches_the_page_as_rules()
        {
            var section = Section("s1", Container("c1", Heading("Styled", "h1")))
                .WithStyle("background", "#101820")
                .WithStyle("padding", "120px 24px")
                .WithStyle("minHeight", "60vh")
                .WithStyle("radius", "large")
                .WithStyle("shadow", "strong")
                .WithStyle("borderWidth", "2px")
                .WithStyle("borderColor", "border");

            var css = GeneratedCss(await RenderAsync(Document(section)));

            Assert.Contains("background-color:#101820", css);
            Assert.Contains("padding:120px 24px", css);
            Assert.Contains("min-height:60vh", css);
            Assert.Contains("border-radius:20px", css);
            Assert.Contains("box-shadow:", css);
            Assert.Contains("border-width:2px", css);
            Assert.Contains("border-color:var(--cms-color-border)", css);
        }

        [Fact]
        public async Task Typography_set_on_a_node_wins_over_the_theme_defaults()
        {
            var heading = Heading("Loud", "h3", "hd")
                .WithStyle("fontSize", "h1")
                .WithStyle("fontWeight", "800")
                .WithStyle("letterSpacing", "-0.03em")
                .WithStyle("textTransform", "uppercase")
                .WithStyle("color", "accent");

            var html = await RenderAsync(Document(Section("s1", Container("c1", heading))));
            var css = GeneratedCss(html);

            // Scoped under the page class, or the stylesheet's own h3 rule would win.
            Assert.Matches(@"\.cms-page \.cms-s\d+\{[^}]*font-size:var\(--cms-text-h1\)", css);
            Assert.Contains("font-weight:800", css);
            Assert.Contains("letter-spacing:-0.03em", css);
            Assert.Contains("text-transform:uppercase", css);
            Assert.Contains("color:var(--cms-color-accent)", css);
        }

        [Fact]
        public async Task Per_breakpoint_overrides_reach_the_page_as_media_queries()
        {
            var row = Row("r1", Column("a"), Column("b")).WithStyle("columns", "4");
            row.Responsive["tablet"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "2" }
            };
            row.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "1", ["gap"] = "12px" }
            };

            var css = GeneratedCss(await RenderAsync(Document(Section("s1", row))));

            Assert.Contains("@media (max-width: 1023px)", css);
            Assert.Contains("@media (max-width: 767px)", css);
            Assert.Contains("--cms-row-columns:4", css);
            Assert.Contains("--cms-row-columns:2", css);
            Assert.Contains("--cms-row-columns:1", css);
            Assert.Contains("column-gap:12px", css);
            Assert.True(css.IndexOf("@media (max-width: 1023px)") < css.IndexOf("@media (max-width: 767px)"),
                "the tablet block must precede the mobile block so the narrower one wins");
        }

        [Fact]
        public async Task An_image_and_text_split_swaps_on_mobile_from_one_document()
        {
            var imageColumn = Column("imgCol", Image("/media/demo/panel-1.svg", "img"))
                .WithStyle("order", "1");
            var textColumn = Column("textCol", Heading("Copy", "h2", "copy")).WithStyle("order", "2");
            imageColumn.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["order"] = "2" }
            };
            textColumn.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["order"] = "1" }
            };

            var css = GeneratedCss(await RenderAsync(Document(
                Section("s1", Row("r1", imageColumn, textColumn).WithStyle("columns", "2")))));

            var mobile = Regex.Match(css, @"@media \(max-width: 767px\)\{(.*?)\}\s*$",
                RegexOptions.Singleline).Groups[1].Value;
            Assert.Contains("order:2", mobile);
            Assert.Contains("order:1", mobile);
        }

        [Fact]
        public async Task A_section_overlay_renders_as_its_own_layer()
        {
            var section = Section("s1", Container("c1", Heading("On top", "h1", "hd")))
                .WithStyle("backgroundImage", "/media/demo/panel-5.svg")
                .WithStyle("overlay", "#000000")
                .WithStyle("overlayOpacity", "0.6");

            var html = await RenderAsync(Document(section));
            var css = GeneratedCss(html);

            Assert.Contains("class=\"cms-overlay\"", html);
            Assert.Matches(@"\.cms-page \.cms-s\d+ \.cms-overlay\{[^}]*background-color:#000000", css);
            Assert.Matches(@"\.cms-page \.cms-s\d+ \.cms-overlay\{[^}]*opacity:0\.6", css);
            Assert.Contains("background-image:url('/media/demo/panel-5.svg')", css);
        }

        [Fact]
        public async Task A_button_hover_state_renders_as_a_hover_rule()
        {
            var button = Node(CmsNodeType.Button, "b1");
            button.Props["text"] = "Press me";
            button.Props["href"] = "/somewhere";
            button.Style["background"] = "primary";
            button.Style["hoverBackground"] = "#17488f";
            button.Style["radius"] = "pill";

            var html = await RenderAsync(Document(Section("s1", Container("c1", button))));
            var css = GeneratedCss(html);

            Assert.Matches(@"\.cms-page \.cms-s\d+:hover\{[^}]*background-color:#17488f", css);
            Assert.Contains("border-radius:999px", css);
            Assert.Contains("cms-section-button", html);
            Assert.Contains("href=\"/somewhere\"", html);
        }

        [Fact]
        public async Task Cards_in_a_grid_render_once_and_share_one_rule()
        {
            var cards = Enumerable.Range(1, 4)
                .Select(i => Node(CmsNodeType.Card, "card" + i,
                        Heading("Card " + i, "h5", "ch" + i))
                    .WithStyle("radius", "medium")
                    .WithStyle("background", "surface")
                    .WithStyle("padding", "28px"))
                .ToArray();

            var grid = Node(CmsNodeType.Grid, "g1", cards).WithStyle("minItemWidth", "260px");
            var html = await RenderAsync(Document(Section("s1", grid)));
            var css = GeneratedCss(html);

            Assert.Equal(4, Regex.Matches(html, "cms-node-card").Count);
            Assert.Contains("--cms-grid-min:260px", css);
            // One rule for four identically styled cards.
            Assert.Equal(1, Regex.Matches(css, Regex.Escape("padding:28px")).Count);
        }

        [Fact]
        public async Task A_nav_renders_as_a_nav_element_composed_from_ordinary_children()
        {
            var nav = Node(CmsNodeType.Nav, "n1",
                    Heading("Brand", "h5", "brand"),
                    Node(CmsNodeType.Button, "cta"))
                .WithStyle("justify", "between")
                .WithStyle("alignItems", "center");
            nav.Children[1].Props["text"] = "Contact";
            nav.Children[1].Props["href"] = "#contact";

            var html = await RenderAsync(Document(Section("s1", nav)));
            var css = GeneratedCss(html);

            Assert.Contains("<nav class=\"cms-node cms-node-nav", html);
            Assert.Contains("justify-content:space-between", css);
            Assert.Contains("align-items:center", css);
        }

        [Fact]
        public async Task A_hand_edited_style_value_cannot_inject_css_into_the_page()
        {
            var section = Section("s1", Container("c1", Heading("Hi", "h1", "hd")))
                .WithStyle("background", "red; } body { display:none")
                .WithStyle("padding", "</style><script>alert(1)</script>")
                .WithStyle("backgroundImage", "javascript:alert(1)");

            var html = await RenderAsync(Document(section));
            var css = GeneratedCss(html);

            Assert.DoesNotContain("display:none", css);
            Assert.DoesNotContain("<script", html);
            Assert.DoesNotContain("javascript:alert", css);
            Assert.Equal(css.Count(ch => ch == '{'), css.Count(ch => ch == '}'));
        }

        [Fact]
        public async Task The_published_page_carries_the_design_but_none_of_the_editor()
        {
            var section = Section("s1", Container("c1", Heading("Public", "h1", "hd")))
                .WithStyle("background", "#101820")
                .WithStyle("padding", "80px 24px");
            var pageId = Guid.NewGuid();
            var slug = Marker + pageId.ToString("N");

            var client = await site.SignedInAsync();
            db.Execute(
                @"INSERT INTO CmsPage (PageID, Title, Slug, Status, PageType, IsActive, IsDeleted, AddedOn)
                  VALUES (@id, 'Design public', @slug, 1, 'Generic', 1, 0, GETDATE())",
                c =>
                {
                    c.Parameters.AddWithValue("@id", pageId);
                    c.Parameters.AddWithValue("@slug", slug);
                });

            using (var save = await client.PostAsync("cmsbuilder/savedocument?pageId=" + pageId,
                       new StringContent(JsonSerializer.Serialize(Document(section), Camel),
                           Encoding.UTF8, "application/json")))
            {
                Assert.Equal(HttpStatusCode.OK, save.StatusCode);
            }

            using var response = await site.Anonymous.GetAsync("page/" + slug);
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("background-color:#101820", html);
            Assert.Contains("padding:80px 24px", html);
            Assert.Contains("/css/cms-site.css", html);

            foreach (var artefact in new[]
                     {
                         "cms-editing", "cms-hover-node", "cms-selected-node",
                         "cms-node-selected", "cms-highlight-node", "cms-canvas-ready",
                     })
            {
                Assert.DoesNotContain(artefact, html);
            }
        }

        [Fact]
        public async Task The_demo_home_page_demonstrates_the_whole_design_system()
        {
            // Guards the sample page against silently degrading. Every assertion here is
            // a capability, not a wording choice.
            var (status, html) = (0, "");
            using (var response = await site.Anonymous.GetAsync(""))
            {
                status = (int)response.StatusCode;
                html = await response.Content.ReadAsStringAsync();
            }
            Assert.Equal(200, status);

            var css = GeneratedCss(html);

            // Structure: navigation, a grid, cards, an overlay, a footer band.
            Assert.Contains("<nav class=\"cms-node cms-node-nav", html);
            Assert.Contains("cms-node-grid", html);
            Assert.Contains("cms-node-card", html);
            Assert.Contains("class=\"cms-overlay\"", html);

            // Design: a background image, a hover state, radius, shadow, sticky nav.
            Assert.Contains("background-image:url(", css);
            Assert.Contains(":hover{", css);
            Assert.Contains("border-radius:", css);
            Assert.Contains("box-shadow:", css);
            Assert.Contains("position:sticky", css);

            // Responsive: both breakpoints, driven from one document.
            Assert.Contains("@media (max-width: 1023px)", css);
            Assert.Contains("@media (max-width: 767px)", css);
            Assert.Contains("order:", css);

            // Dynamic: the testimonial and gallery sections are bound to real tables.
            var reviewTitles = db.Rows(
                "SELECT TOP 3 Title FROM AppReview WHERE IsDeleted=0 AND IsActive=1");
            if (reviewTitles.Count > 0)
            {
                Assert.Contains(reviewTitles,
                    r => html.Contains(WebUtility.HtmlEncode((string)r["Title"])));
            }
            var galleryNames = db.Rows(
                "SELECT TOP 3 GalleryName FROM Gallery WHERE IsDeleted=0 AND IsActive=1");
            if (galleryNames.Count > 0)
            {
                Assert.Contains(galleryNames, g => html.Contains((string)g["GalleryName"]));
            }

            // Nothing unresolved, nothing from the editor.
            Assert.DoesNotMatch(@"\{\{\s*[A-Za-z0-9_]+\s*\}\}", html);
            Assert.DoesNotContain("cms-editing", html);
        }
    }
}
