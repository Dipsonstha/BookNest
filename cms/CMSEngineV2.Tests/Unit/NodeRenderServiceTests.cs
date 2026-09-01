using CMSEngineV2.Tests.TestSupport;
using LogicLayes.Rendering;
using Microsoft.Extensions.Logging.Abstractions;
using ModelEntities.CmsBuilder;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;
using static CMSEngineV2.Tests.TestSupport.Nodes;

namespace CMSEngineV2.Tests.Unit
{
    public class NodeRenderServiceTests
    {
        private static NodeRenderService Service(params LogicLayes.ContentSources.IContentSourceProvider[] providers)
            => new NodeRenderService(new FakeRegistry(providers), NullLogger<NodeRenderService>.Instance);

        private static FakeContentSourceProvider Reviews(int count = 3)
        {
            var rows = Enumerable.Range(1, count)
                .Select(i => new Dictionary<string, object>
                {
                    ["Title"] = "Review " + i,
                    ["Description"] = "Body " + i,
                    ["Image"] = "/img/" + i + ".png",
                })
                .ToList();
            return new FakeContentSourceProvider("Reviews", new[] { "Title", "Description", "Image" }, rows);
        }

        private static IEnumerable<RenderedNode> Flatten(IEnumerable<RenderedNode> nodes)
        {
            foreach (var n in nodes)
            {
                yield return n;
                foreach (var c in Flatten(n.Children)) { yield return c; }
            }
        }

        [Fact]
        public async Task Null_document_and_null_root_resolve_to_nothing()
        {
            Assert.Empty(await Service().ResolveAsync(null));
            Assert.Empty(await Service().ResolveAsync(new CmsDocument { Root = null }));
            Assert.Empty(await Service().ResolveAsync(new CmsDocument()));
        }

        [Fact]
        public async Task Static_tree_keeps_its_shape_ids_and_order()
        {
            var doc = Document(
                Section("s1", Container("c1", Heading("One", "h1"), Text("Two", "t1"))),
                Section("s2", Container("c2", Heading("Three", "h3"))));

            var rendered = await Service().ResolveAsync(doc);

            Assert.Equal(new[] { "s1", "s2" }, rendered.Select(n => n.Id));
            var first = rendered[0].Children.Single();
            Assert.Equal("c1", first.Id);
            Assert.Equal(new[] { "h1", "t1" }, first.Children.Select(n => n.Id));
            Assert.Equal("One", first.Children[0].Prop("text"));
        }

        [Fact]
        public async Task Style_and_responsive_survive_resolution()
        {
            var doc = Document(Section("s1", Container("c1").WithStyle("align", "center").HideOn("mobile")));

            var rendered = await Service().ResolveAsync(doc);
            var container = rendered[0].Children.Single();

            Assert.Equal("center", container.StyleValue("align"));
            Assert.True(container.Responsive["mobile"].Hidden);
        }

        [Fact]
        public async Task Placeholders_resolve_to_each_item_inside_a_repeat()
        {
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"))).Bind("Reviews", 3);
            var doc = Document(Section("s1", row));

            var rendered = await Service(Reviews(3)).ResolveAsync(doc);
            var renderedRow = rendered[0].Children.Single();

            Assert.Equal(3, renderedRow.Children.Count);
            var headings = renderedRow.Children.Select(c => c.Children.Single().Prop("text"));
            Assert.Equal(new[] { "Review 1", "Review 2", "Review 3" }, headings);
        }

        [Fact]
        public async Task Every_node_in_a_repeat_gets_a_unique_id_at_every_depth()
        {
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"), Image("{{Image}}", "img")))
                .Bind("Reviews", 3);
            var doc = Document(Section("s1", row));

            var rendered = await Service(Reviews(3)).ResolveAsync(doc);
            var ids = Flatten(rendered).Select(n => n.Id).ToList();

            Assert.Equal(ids.Count, ids.Distinct().Count());
            Assert.Contains("hd__0", ids);
            Assert.Contains("hd__2", ids);
            Assert.Contains("img__2", ids);
        }

        [Fact]
        public async Task An_instance_id_maps_back_to_its_template_id()
        {
            // The canvas strips a trailing __N to turn a clicked instance into the
            // template node the builder edits, so the suffix must be the only difference.
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"))).Bind("Reviews", 2);
            var rendered = await Service(Reviews(2)).ResolveAsync(Document(Section("s1", row)));

            var instanceIds = Flatten(rendered).Select(n => n.Id).Where(i => i.Contains("__"));
            foreach (var id in instanceIds)
            {
                var template = Regex.Replace(id, @"__\d+$", "");
                Assert.Contains(template, new[] { "col", "hd" });
            }
        }

        [Fact]
        public async Task Unbound_placeholders_are_stripped_rather_than_shown_to_a_visitor()
        {
            var doc = Document(Section("s1", Container("c1", Heading("Hello {{Title}}", "hd"))));

            var rendered = await Service().ResolveAsync(doc);
            var heading = rendered[0].Children.Single().Children.Single();

            Assert.Equal("Hello ", heading.Prop("text"));
            Assert.DoesNotContain("{{", heading.Prop("text"));
        }

        [Fact]
        public async Task A_placeholder_for_a_field_the_source_does_not_have_resolves_to_empty()
        {
            var row = Row("r1", Column("col", Heading("{{NotAField}}", "hd"))).Bind("Reviews", 1);
            var rendered = await Service(Reviews(1)).ResolveAsync(Document(Section("s1", row)));

            Assert.Equal("", rendered[0].Children.Single().Children.Single().Children.Single().Prop("text"));
        }

        [Fact]
        public async Task An_unknown_content_source_renders_no_items_and_does_not_throw()
        {
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"))).Bind("NoSuchSource", 3);
            var rendered = await Service(Reviews()).ResolveAsync(Document(Section("s1", row)));

            Assert.Empty(rendered[0].Children.Single().Children);
        }

        [Fact]
        public async Task An_empty_content_source_renders_no_items_and_does_not_throw()
        {
            var empty = new FakeContentSourceProvider("Reviews", new[] { "Title" },
                new List<Dictionary<string, object>>());
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"))).Bind("Reviews", 3);

            var rendered = await Service(empty).ResolveAsync(Document(Section("s1", row)));

            Assert.Empty(rendered[0].Children.Single().Children);
        }

        [Fact]
        public async Task A_content_source_that_throws_only_loses_its_own_section()
        {
            var bad = Reviews(2);
            bad.Throws = true;
            var broken = Section("bad", Row("r1", Column("c", Heading("{{Title}}", "h"))).Bind("Reviews", 2));
            var good = Section("good", Container("c2", Heading("Still here", "h2")));

            var rendered = await Service(bad).ResolveAsync(Document(broken, good));

            Assert.Single(rendered);
            Assert.Equal("good", rendered[0].Id);
        }

        [Fact]
        public async Task ItemCount_of_zero_renders_nothing()
        {
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"))).Bind("Reviews", 0);
            var rendered = await Service(Reviews(5)).ResolveAsync(Document(Section("s1", row)));

            Assert.Empty(rendered[0].Children.Single().Children);
        }

        [Fact]
        public async Task ItemCount_is_capped_so_a_bad_value_cannot_render_an_unbounded_page()
        {
            var source = Reviews(1);
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd"))).Bind("Reviews", 100000);

            await Service(source).ResolveAsync(Document(Section("s1", row)));

            Assert.Equal(200, source.LastQuery.ItemCount);
        }

        [Fact]
        public async Task Sort_settings_are_passed_through_to_the_provider()
        {
            var source = Reviews(2);
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd")))
                .Bind("Reviews", 2, sortBy: "Title", sortDescending: true);

            await Service(source).ResolveAsync(Document(Section("s1", row)));

            Assert.Equal("Title", source.LastQuery.SortBy);
            Assert.True(source.LastQuery.SortDescending);
        }

        [Fact]
        public async Task A_bound_node_with_no_template_children_renders_nothing()
        {
            var row = Row("r1").Bind("Reviews", 3);
            var rendered = await Service(Reviews(3)).ResolveAsync(Document(Section("s1", row)));

            Assert.Empty(rendered[0].Children.Single().Children);
        }

        [Fact]
        public async Task A_tree_deeper_than_the_render_limit_is_truncated_not_crashed()
        {
            CmsNode current = Heading("deep", "deep-leaf");
            for (var i = 0; i < 60; i++)
            {
                current = Container("c" + i, current);
            }
            var doc = Document(Section("s1", current));

            var rendered = await Service().ResolveAsync(doc);
            var ids = Flatten(rendered).Select(n => n.Id).ToList();

            Assert.NotEmpty(ids);
            Assert.DoesNotContain("deep-leaf", ids);
            Assert.True(ids.Count <= 34, "renderer should stop at its depth limit");
        }

        [Fact]
        public async Task Nested_repeats_resolve_and_keep_ids_unique()
        {
            var inner = Row("inner", Column("ic", Heading("{{Title}}", "ih"))).Bind("Reviews", 2);
            var outer = Row("outer", Column("oc", inner)).Bind("Reviews", 2);
            var rendered = await Service(Reviews(2)).ResolveAsync(Document(Section("s1", outer)));

            var all = Flatten(rendered).ToList();
            var ids = all.Select(n => n.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());

            var headings = all.Where(n => n.Type == CmsNodeType.Heading).ToList();
            Assert.Equal(4, headings.Count);
            Assert.All(headings, h => Assert.StartsWith("Review ", h.Prop("text")));
        }

        [Fact]
        public async Task A_binding_with_Repeat_false_is_treated_as_a_plain_container()
        {
            var row = Row("r1", Column("col", Heading("{{Title}}", "hd")));
            row.DataBinding = new NodeDataBinding { SourceType = "Reviews", Repeat = false, ItemCount = 3 };

            var rendered = await Service(Reviews(3)).ResolveAsync(Document(Section("s1", row)));

            // Template renders once, unbound - so the placeholder is stripped.
            var col = rendered[0].Children.Single().Children.Single();
            Assert.Equal("col", col.Id);
            Assert.Equal("", col.Children.Single().Prop("text"));
        }
    }
}
