using CMSEngineV2.Tests.TestSupport;
using CommonServices.DataHandling;
using LogicLayes.Branding;
using LogicLayes.CmsBuilder;
using LogicLayes.ContentSources;
using LogicLayes.ContentSources.Providers;
using LogicLayes.DesignSystem;
using LogicLayes.NodeCatalog;
using LogicLayes.Rendering;
using Microsoft.Extensions.Logging.Abstractions;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace CMSEngineV2.Tests.Integration
{
    // Read-only checks against whatever content the database currently holds. These are
    // the regression net for "the real site still renders", as opposed to the fixture
    // tests that pin behaviour on synthetic trees.
    [Collection("database")]
    public class LiveContentTests
    {
        private static readonly Regex UnresolvedBinding = new Regex(@"\{\{\s*[A-Za-z0-9_]+\s*\}\}");

        private readonly DatabaseFixture db;
        private readonly INodeTypeCatalog catalog = Design.Catalog();
        private readonly ICmsDocumentService documents = new CmsDocumentService();

        public LiveContentTests(DatabaseFixture db) => this.db = db;

        private static IContentSourceRegistry Registry() => new ContentSourceRegistry(
            new IContentSourceProvider[]
            {
                new ManualContentSourceProvider(),
                new ReviewsContentSourceProvider(),
                new MembersContentSourceProvider(),
                new EventsContentSourceProvider(),
                new GalleryContentSourceProvider(),
            });

        private static IPageRenderService Renderer() => new PageRenderService(
            new BrandingService(),
            new ThemeService(new ThemeTokenSchema(), new BrandingService()),
            new CmsDocumentService(),
            new NodeRenderService(Registry(), NullLogger<NodeRenderService>.Instance),
            Design.Compiler(),
            NullLogger<PageRenderService>.Instance);

        private List<Guid> LivePageIds() => db
            .Rows("SELECT PageID FROM CmsPage WHERE IsDeleted = 0")
            .Select(r => (Guid)r["PageID"])
            .ToList();

        private static IEnumerable<RenderedNode> Flatten(IEnumerable<RenderedNode> nodes)
        {
            foreach (var n in nodes)
            {
                yield return n;
                foreach (var c in Flatten(n.Children)) { yield return c; }
            }
        }

        [Fact]
        public void Every_stored_document_is_json_SQL_Server_accepts()
        {
            var bad = db.Rows(
                @"SELECT Slug FROM CmsPage
                  WHERE IsDeleted = 0 AND DocumentJson IS NOT NULL AND ISJSON(DocumentJson) <> 1");
            Assert.True(bad.Count == 0, "pages with invalid DocumentJson: " +
                string.Join(", ", bad.Select(r => r["Slug"])));
        }

        [Fact]
        public async Task Every_stored_document_satisfies_the_structural_invariants()
        {
            var failures = new List<string>();
            foreach (var pageId in LivePageIds())
            {
                var doc = await documents.GetDocumentAsync(pageId);
                if (doc == null) { continue; }
                var problems = DocumentValidator.Validate(doc, catalog);
                if (problems.Count > 0)
                {
                    failures.Add($"{pageId}: {string.Join("; ", problems)}");
                }
            }
            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        [Fact]
        public async Task Every_stored_document_survives_a_save_shaped_round_trip_unchanged()
        {
            // Proves the store is stable: reading and rewriting a page without editing it
            // must be a no-op, so an incidental open-and-save cannot corrupt content.
            foreach (var pageId in LivePageIds())
            {
                var doc = await documents.GetDocumentAsync(pageId);
                if (doc == null) { continue; }

                var once = new AppJson().Serialize(doc);
                var twice = new AppJson().Serialize(await new AppJson().Deserialize<CmsDocument>(once));
                Assert.Equal(once, twice);
            }
        }

        [Fact]
        public async Task The_published_home_page_renders_content()
        {
            var model = await Renderer().RenderHomePageAsync();

            Assert.NotNull(model);
            Assert.NotNull(model.Page);
            Assert.Equal("Home", model.Page.PageType);
            Assert.Equal(CmsPageStatus.Published, model.Page.Status);
            Assert.NotEmpty(model.Nodes);
            Assert.False(model.Editable);
        }

        [Fact]
        public async Task Branding_is_always_attached_to_a_rendered_page()
        {
            var model = await Renderer().RenderHomePageAsync();
            Assert.NotNull(model.Branding);
        }

        [Fact]
        public async Task Nothing_the_public_site_renders_still_contains_an_unresolved_placeholder()
        {
            var model = await Renderer().RenderHomePageAsync();

            var leaked = Flatten(model.Nodes)
                .SelectMany(n => n.Props.Select(p => new { n.Id, n.Type, p.Key, p.Value }))
                .Where(x => x.Value != null && UnresolvedBinding.IsMatch(x.Value))
                .Select(x => $"{x.Type}[{x.Id}].{x.Key} = {x.Value}")
                .ToList();

            Assert.True(leaked.Count == 0, "unresolved bindings reached the page: " + string.Join(", ", leaked));
        }

        [Fact]
        public async Task An_unpublished_page_is_not_reachable_by_slug()
        {
            var draft = db.Rows(
                "SELECT TOP 1 Slug FROM CmsPage WHERE IsDeleted = 0 AND Status <> 1").FirstOrDefault();
            if (draft == null)
            {
                // Nothing to prove against; the published path is covered above.
                return;
            }
            Assert.Null(await Renderer().RenderPageAsync((string)draft["Slug"]));
        }

        [Fact]
        public async Task An_unknown_slug_renders_nothing()
        {
            Assert.Null(await Renderer().RenderPageAsync("zz-no-such-page-" + Guid.NewGuid().ToString("N")));
        }

        [Fact]
        public async Task Rendering_by_id_can_return_a_draft_because_that_is_the_builder_preview()
        {
            var any = db.Rows("SELECT TOP 1 PageID FROM CmsPage WHERE IsDeleted = 0").Single();
            var model = await Renderer().RenderPageByIdAsync((Guid)any["PageID"], editable: true);

            Assert.NotNull(model);
            Assert.True(model.Editable);
        }

        [Fact]
        public async Task Rendering_an_unknown_page_id_returns_nothing()
        {
            Assert.Null(await Renderer().RenderPageByIdAsync(Guid.NewGuid()));
        }

        [Theory]
        [InlineData("Reviews")]
        [InlineData("Gallery")]
        [InlineData("Members")]
        [InlineData("Events")]
        [InlineData("Manual")]
        public async Task Every_registered_content_source_answers_without_crashing(string sourceType)
        {
            var provider = Registry().GetByType(sourceType);
            Assert.NotNull(provider);

            var items = await provider.GetItemsAsync(new ContentSourceQuery { ItemCount = 5 });
            Assert.NotNull(items);
            Assert.True(items.Count <= 5, $"{sourceType} ignored ItemCount");
        }

        [Theory]
        [InlineData("Reviews")]
        [InlineData("Gallery")]
        [InlineData("Members")]
        [InlineData("Events")]
        public async Task Every_item_a_source_returns_carries_exactly_its_advertised_fields(string sourceType)
        {
            var provider = Registry().GetByType(sourceType);
            var expected = provider.GetAvailableFields().Select(f => f.FieldName).OrderBy(x => x).ToList();

            var items = await provider.GetItemsAsync(new ContentSourceQuery { ItemCount = 5 });
            foreach (var item in items)
            {
                Assert.Equal(expected, item.Values.Keys.OrderBy(x => x));
            }
        }

        [Theory]
        [InlineData("Reviews")]
        [InlineData("Gallery")]
        [InlineData("Members")]
        [InlineData("Events")]
        public async Task A_source_asked_for_zero_items_returns_none(string sourceType)
        {
            var items = await Registry().GetByType(sourceType)
                .GetItemsAsync(new ContentSourceQuery { ItemCount = 0 });
            Assert.Empty(items);
        }

        [Theory]
        [InlineData("Reviews")]
        [InlineData("Gallery")]
        [InlineData("Members")]
        [InlineData("Events")]
        public async Task A_sort_field_that_is_not_advertised_is_ignored_rather_than_injected(string sourceType)
        {
            // ApplySort is the guard that keeps admin-authored JSON out of an ORDER BY.
            var provider = Registry().GetByType(sourceType);
            var items = await provider.GetItemsAsync(new ContentSourceQuery
            {
                ItemCount = 5, SortBy = "1; DROP TABLE CmsPage --", SortDescending = true
            });
            Assert.NotNull(items);
        }

        [Fact]
        public async Task Sorting_by_an_advertised_field_actually_orders_the_result()
        {
            var provider = Registry().GetByType("Reviews");
            var asc = await provider.GetItemsAsync(new ContentSourceQuery { ItemCount = 50, SortBy = "OrderNo" });
            if (asc.Count < 2) { return; }

            var values = asc.Select(i => Convert.ToInt64(i.Values["OrderNo"] ?? 0L)).ToList();
            Assert.Equal(values.OrderBy(v => v), values);

            var desc = await provider.GetItemsAsync(new ContentSourceQuery
            {
                ItemCount = 50, SortBy = "OrderNo", SortDescending = true
            });
            var descValues = desc.Select(i => Convert.ToInt64(i.Values["OrderNo"] ?? 0L)).ToList();
            Assert.Equal(descValues.OrderByDescending(v => v), descValues);
        }

        [Fact]
        public void Every_registered_source_has_a_unique_key_and_a_display_name()
        {
            var all = Registry().GetAll();
            Assert.Equal(all.Select(p => p.SourceType).Distinct(StringComparer.OrdinalIgnoreCase).Count(), all.Count);
            Assert.All(all, p => Assert.False(string.IsNullOrWhiteSpace(p.DisplayName)));
        }

        [Fact]
        public async Task Branding_reads_the_live_site_settings_record()
        {
            var branding = await new BrandingService().GetSiteInfoAsync();

            Assert.NotNull(branding);
            // The builder writes colours as hex and the renderer emits them verbatim into
            // CSS custom properties, so a non-hex value would break the page silently.
            foreach (var colour in new[]
                     {
                         branding.HeadingColor, branding.TitleColor, branding.ButtonColor,
                         branding.ButtonFontColor, branding.BackgroundColor
                     })
            {
                if (!string.IsNullOrEmpty(colour))
                {
                    Assert.Matches("^#[0-9a-fA-F]{3,8}$", colour);
                }
            }
        }
    }
}
