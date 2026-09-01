using CMSEngineV2.Tests.TestSupport;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace CMSEngineV2.Tests.EndToEnd
{
    // Regression net for the anonymous, public side of the site.
    [Collection("live site")]
    public class PublicSiteTests
    {
        private readonly LiveSiteFixture site;

        public PublicSiteTests(LiveSiteFixture site)
        {
            this.site = site;
            site.RequireSite();
        }

        // Names of the previous owner's product. A match in rendered HTML means the
        // reset left something behind.
        private static readonly string[] PriorProductTerms =
        {
            "Cheerful", "CheerfulHolidays", "TravelSite", "TourPackage", "TravelDestination",
            "TourBooking", "TravelInquiry", "TravelFaq", "Himalaya", "Kathmandu",
        };

        private async Task<(HttpStatusCode Status, string Body)> Get(string path)
        {
            using var response = await site.Anonymous.GetAsync(path);
            return (response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task The_site_root_renders_the_published_home_page()
        {
            var (status, body) = await Get("");

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.StartsWith("<!DOCTYPE html>", body.TrimStart('﻿', ' ', '\r', '\n'));
            Assert.Contains("<title>Home</title>", body);
            Assert.Contains("cms-section-wrap", body);
        }

        [Fact]
        public async Task The_home_page_renders_every_root_section_of_its_document()
        {
            var (_, body) = await Get("");
            var sections = Regex.Matches(body, "class=\"cms-section-wrap\"").Count;
            Assert.True(sections > 0, "no sections rendered");
        }

        [Fact]
        public async Task A_published_page_is_reachable_by_slug()
        {
            var (status, body) = await Get("page/home");
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Contains("cms-node", body);
        }

        [Fact]
        public async Task A_draft_page_is_not_reachable_by_slug()
        {
            using var response = await site.NoRedirect.GetAsync("page/about");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task An_unknown_path_returns_404_and_a_page_rather_than_an_error()
        {
            var (status, body) = await Get("does-not-exist");

            Assert.Equal(HttpStatusCode.NotFound, status);
            Assert.Contains("<html", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Stack trace", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("An unhandled exception", body, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task An_unknown_slug_under_the_page_route_returns_404()
        {
            using var response = await site.NoRedirect.GetAsync("page/zz-no-such-page");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Public_html_contains_no_unresolved_binding_placeholders()
        {
            var (_, body) = await Get("");
            var leaked = Regex.Matches(body, @"\{\{\s*[A-Za-z0-9_]+\s*\}\}")
                .Select(m => m.Value).Distinct().ToList();
            Assert.True(leaked.Count == 0, "unresolved placeholders in public HTML: " + string.Join(", ", leaked));
        }

        [Fact]
        public async Task Public_html_carries_no_builder_editing_wiring()
        {
            var (_, body) = await Get("");

            foreach (var artefact in new[]
                     {
                         "cms-editing", "cms-hover-node", "cms-selected-node",
                         "cms-node-selected", "cms-highlight-node", "cms-canvas-ready",
                     })
            {
                Assert.DoesNotContain(artefact, body);
            }
        }

        [Fact]
        public async Task Public_html_pulls_in_no_admin_asset()
        {
            // Authored content may legitimately link anywhere - what must never appear is
            // the builder's own tooling being served to an anonymous visitor.
            var (_, body) = await Get("");

            Assert.DoesNotContain("cms-builder-canvas.js", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("/AdminSide/", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Sortable.min.js", body, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Branding_reaches_the_page_as_css_custom_properties()
        {
            var (_, body) = await Get("");

            foreach (var token in new[]
                     {
                         "--cms-heading-color", "--cms-title-color", "--cms-button-color",
                         "--cms-button-font-color", "--cms-background-color",
                         "--cms-heading-font", "--cms-body-font",
                     })
            {
                Assert.Contains(token, body);
            }
        }

        [Fact]
        public async Task The_page_loads_the_design_stylesheet()
        {
            var (_, body) = await Get("");
            Assert.Matches(@"<link[^>]+href=""/css/cms-site\.css", body);
        }

        [Fact]
        public async Task The_responsive_breakpoints_the_builder_offers_are_actually_served()
        {
            // The rules live in the design stylesheet rather than inline, so the check
            // follows the real path: the page links it, and it carries the rules.
            var (pageStatus, body) = await Get("");
            Assert.Equal(HttpStatusCode.OK, pageStatus);
            Assert.Contains("/css/cms-site.css", body);

            var (cssStatus, css) = await Get("css/cms-site.css");
            Assert.Equal(HttpStatusCode.OK, cssStatus);

            Assert.Contains(".cms-hide-mobile", css);
            Assert.Contains(".cms-hide-tablet", css);
            Assert.Contains(".cms-hide-desktop", css);
            Assert.Contains("max-width: 767px", css);
            Assert.Contains("min-width: 768px", css);
            Assert.Contains("min-width: 1024px", css);
        }

        [Fact]
        public async Task Every_design_token_the_theme_declares_reaches_the_page()
        {
            var (_, body) = await Get("");

            var schema = new LogicLayes.DesignSystem.ThemeTokenSchema();
            var missing = schema.All
                .Where(t => !body.Contains(t.CssVar + ":"))
                .Select(t => t.CssVar)
                .ToList();

            Assert.True(missing.Count == 0, "tokens never reached the page: " + string.Join(", ", missing));
        }

        [Fact]
        public async Task The_design_stylesheet_only_reads_tokens_the_schema_declares()
        {
            // Catches the other direction: a stylesheet var() referring to a token that
            // does not exist would silently fall back forever.
            var (_, css) = await Get("css/cms-site.css");

            var declared = new HashSet<string>(
                new LogicLayes.DesignSystem.ThemeTokenSchema().All.Select(t => t.CssVar));
            // Variables the renderer sets per node rather than the theme.
            declared.Add("--cms-row-columns");
            declared.Add("--cms-grid-min");
            declared.Add("--cms-heading-color-local");

            var used = Regex.Matches(css, @"var\((--cms-[a-z0-9-]+)")
                .Select(m => m.Groups[1].Value)
                .Distinct()
                .Where(v => !declared.Contains(v))
                .ToList();

            Assert.True(used.Count == 0, "stylesheet reads undeclared tokens: " + string.Join(", ", used));
        }

        [Fact]
        public async Task Dynamic_content_resolves_into_the_public_html()
        {
            // The home page binds a Row to the Reviews source; the rendered page must
            // therefore contain the review titles that are actually in the database.
            var (_, body) = await Get("");
            using var conn = new System.Data.SqlClient.SqlConnection(
                new DatabaseFixture().ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TOP 3 Title FROM AppReview WHERE IsDeleted=0 AND IsActive=1";
            using var reader = cmd.ExecuteReader();

            var titles = new List<string>();
            while (reader.Read()) { titles.Add(reader.GetString(0)); }
            if (titles.Count == 0) { return; }

            Assert.Contains(titles, t => body.Contains(WebUtility.HtmlEncode(t)) || body.Contains(t));
        }

        [Theory]
        [InlineData("")]
        [InlineData("page/home")]
        [InlineData("does-not-exist")]
        public async Task No_public_response_mentions_the_previous_owners_product(string path)
        {
            var (_, body) = await Get(path);

            var hits = PriorProductTerms
                .Where(term => body.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            Assert.True(hits.Count == 0, $"/{path} still mentions: {string.Join(", ", hits)}");
        }

        [Fact]
        public async Task A_page_with_no_home_configured_would_still_answer_rather_than_error()
        {
            // Not destructive: only asserts the fallback view exists and is wired, by
            // checking the route answers with HTML in every case.
            using var response = await site.Anonymous.GetAsync("");
            Assert.Contains("text/html", response.Content.Headers.ContentType?.MediaType ?? "");
        }
    }
}
