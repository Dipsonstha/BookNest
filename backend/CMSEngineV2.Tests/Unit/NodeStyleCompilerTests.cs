using CMSEngineV2.Tests.TestSupport;
using LogicLayes.DesignSystem;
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
    // The compiler is what makes per-breakpoint design possible: inline style attributes
    // cannot carry a media query, so styles are compiled to real rules instead.
    public class NodeStyleCompilerTests
    {
        private readonly INodeStyleCompiler compiler = Design.Compiler();

        private static async Task<List<RenderedNode>> Resolve(CmsDocument document)
        {
            var service = new NodeRenderService(new FakeRegistry(), NullLogger<NodeRenderService>.Instance);
            return await service.ResolveAsync(document);
        }

        private static IEnumerable<RenderedNode> Flatten(IEnumerable<RenderedNode> nodes)
        {
            foreach (var n in nodes)
            {
                yield return n;
                foreach (var c in Flatten(n.Children)) { yield return c; }
            }
        }

        private static RenderedNode Find(IEnumerable<RenderedNode> nodes, string id)
            => Flatten(nodes).Single(n => n.Id == id);

        // Generated rules are scoped under the page class so they outrank the design
        // stylesheet's element rules.
        private const string Scope = ".cms-page ";

        // The rule body for a node's generated class, outside any media query.
        private static string BaseRule(string css, string styleClass)
        {
            var withoutMedia = Regex.Replace(css, @"@media[^{]+\{(?:[^{}]*\{[^{}]*\})*\}", "");
            var match = Regex.Match(withoutMedia,
                Regex.Escape(Scope + "." + styleClass) + @"\{([^}]*)\}");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static string MediaRule(string css, string mediaQuery, string styleClass)
        {
            var block = Regex.Match(css,
                Regex.Escape(mediaQuery) + @"\{((?:[^{}]*\{[^{}]*\})*)\}");
            if (!block.Success) { return null; }
            var match = Regex.Match(block.Groups[1].Value,
                Regex.Escape(Scope + "." + styleClass) + @"\{([^}]*)\}");
            return match.Success ? match.Groups[1].Value : null;
        }

        [Fact]
        public void A_node_with_no_styling_gets_no_class_and_no_rule()
        {
            var nodes = new List<RenderedNode>
            {
                new RenderedNode { Id = "a", Type = CmsNodeType.Section }
            };

            var css = compiler.Compile(nodes);

            Assert.Null(nodes[0].StyleClass);
            Assert.Equal("", css);
        }

        [Fact]
        public void Null_input_compiles_to_nothing()
        {
            Assert.Equal("", compiler.Compile(null));
        }

        [Fact]
        public async Task A_styled_node_gets_a_class_and_a_matching_rule()
        {
            var doc = Document(Section("s1")
                .WithStyle("background", "#101820")
                .WithStyle("padding", "80px 24px"));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            var section = Find(nodes, "s1");
            Assert.False(string.IsNullOrEmpty(section.StyleClass));

            var rule = BaseRule(css, section.StyleClass);
            Assert.Contains("background-color:#101820", rule);
            Assert.Contains("padding:80px 24px", rule);
        }

        [Fact]
        public async Task Nodes_with_identical_styling_share_one_class_and_one_rule()
        {
            // A grid of identically styled cards must not emit a rule per card.
            var doc = Document(Section("s1",
                Node(CmsNodeType.Grid, "g1",
                    Node(CmsNodeType.Card, "c1").WithStyle("radius", "large"),
                    Node(CmsNodeType.Card, "c2").WithStyle("radius", "large"),
                    Node(CmsNodeType.Card, "c3").WithStyle("radius", "large"))));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            var first = Find(nodes, "c1").StyleClass;
            Assert.Equal(first, Find(nodes, "c2").StyleClass);
            Assert.Equal(first, Find(nodes, "c3").StyleClass);
            Assert.Equal(1, Regex.Matches(css, Regex.Escape(Scope + "." + first) + "{").Count);
        }

        [Fact]
        public async Task Nodes_of_different_types_never_share_a_class()
        {
            // A few properties compile differently depending on the node they are on, so
            // the node type is part of the sharing key even for identical style values.
            var doc = Document(Section("s1",
                Container("c1").WithStyle("color", "#334455"),
                Container("c2", Heading("Hi", "h1").WithStyle("color", "#334455"))));

            var nodes = await Resolve(doc);
            compiler.Compile(nodes);

            var container = Find(nodes, "c1").StyleClass;
            var heading = Find(nodes, "h1").StyleClass;
            Assert.False(string.IsNullOrEmpty(container));
            Assert.False(string.IsNullOrEmpty(heading));
            Assert.NotEqual(container, heading);
        }

        [Fact]
        public async Task A_node_whose_only_styling_rides_on_a_class_gets_no_empty_rule()
        {
            // Alignment is applied as cms-align-*, so there is nothing for a generated
            // class to carry and none should be attached.
            var doc = Document(Section("s1", Container("c1").WithStyle("align", "center")));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            Assert.Null(Find(nodes, "c1").StyleClass);
            Assert.Equal("", css);
        }

        [Fact]
        public async Task Both_width_options_compile_so_the_control_is_never_inert()
        {
            var doc = Document(
                Section("s1", Container("contained").WithStyle("width", "contained")),
                Section("s2", Container("full").WithStyle("width", "full")));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            Assert.Contains("max-width:var(--cms-container-width, 1200px)",
                BaseRule(css, Find(nodes, "contained").StyleClass));
            Assert.Contains("max-width:none", BaseRule(css, Find(nodes, "full").StyleClass));
        }

        [Fact]
        public async Task A_grid_minimum_item_width_drives_the_property_the_stylesheet_reads()
        {
            var grid = Node(CmsNodeType.Grid, "g1").WithStyle("minItemWidth", "280px");
            grid.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["minItemWidth"] = "100%" }
            };

            var nodes = await Resolve(Document(Section("s1", grid)));
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "g1").StyleClass;

            Assert.Contains("--cms-grid-min:280px", BaseRule(css, styleClass));
            Assert.Contains("--cms-grid-min:100%",
                MediaRule(css, "@media (max-width: 767px)", styleClass));
        }

        [Fact]
        public async Task Generated_rules_outrank_the_design_stylesheet()
        {
            // ".cms-page h2" is (0,1,1). A bare ".cms-sN" is (0,1,0) and would lose, which
            // is how a heading colour control ends up inert. Scoping the generated rule
            // under the page class makes it (0,2,0) and authoritative.
            var doc = Document(Section("s1", Container("c1",
                Heading("Hi", "h1").WithStyle("color", "#ffffff"))));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            Assert.StartsWith(".cms-page .cms-s", css);
            Assert.Contains("color:#ffffff", BaseRule(css, Find(nodes, "h1").StyleClass));
        }

        [Fact]
        public async Task A_wrapper_text_colour_carries_its_headings()
        {
            // Setting a dark section's text to white has to move its headings too, or the
            // control looks broken on the one layout that needs it most.
            var doc = Document(Section("s1").WithStyle("color", "#ffffff"));

            var nodes = await Resolve(doc);
            var rule = BaseRule(compiler.Compile(nodes), Find(nodes, "s1").StyleClass);

            Assert.Contains("color:#ffffff", rule);
            Assert.Contains("--cms-heading-color-local:#ffffff", rule);
        }

        [Fact]
        public async Task A_leaf_text_colour_does_not_leak_a_heading_variable()
        {
            var doc = Document(Section("s1", Container("c1",
                Text("Body", "t1").WithStyle("color", "#ffffff"))));

            var nodes = await Resolve(doc);
            var rule = BaseRule(compiler.Compile(nodes), Find(nodes, "t1").StyleClass);

            Assert.Contains("color:#ffffff", rule);
            Assert.DoesNotContain("--cms-heading-color-local", rule);
        }

        [Fact]
        public async Task A_row_that_states_its_own_column_count_still_collapses_on_smaller_screens()
        {
            // Stating a count makes the node's rule more specific than the stylesheet's
            // blanket collapse, so the collapse has to be emitted alongside it - or a
            // four-column row would stay four columns on a phone.
            var nodes = await Resolve(Document(Section("s1", Row("r1").WithStyle("columns", "4"))));
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "r1").StyleClass;

            Assert.Contains("--cms-row-columns:4", BaseRule(css, styleClass));
            Assert.Contains("--cms-row-columns:2", MediaRule(css, "@media (max-width: 1023px)", styleClass));
            Assert.Contains("--cms-row-columns:1", MediaRule(css, "@media (max-width: 767px)", styleClass));
        }

        [Fact]
        public async Task An_explicit_column_override_beats_the_collapse_default()
        {
            var row = Row("r1").WithStyle("columns", "4");
            row.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "2" }
            };

            var nodes = await Resolve(Document(Section("s1", row)));
            var css = compiler.Compile(nodes);
            var mobile = MediaRule(css, "@media (max-width: 767px)", Find(nodes, "r1").StyleClass);

            Assert.Contains("--cms-row-columns:2", mobile);
            Assert.DoesNotContain("--cms-row-columns:1", mobile);
        }

        [Fact]
        public async Task A_two_column_row_collapses_only_on_a_phone()
        {
            var nodes = await Resolve(Document(Section("s1", Row("r1").WithStyle("columns", "2"))));
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "r1").StyleClass;

            Assert.Null(MediaRule(css, "@media (max-width: 1023px)", styleClass));
            Assert.Contains("--cms-row-columns:1", MediaRule(css, "@media (max-width: 767px)", styleClass));
        }

        [Fact]
        public async Task A_single_column_row_is_left_alone()
        {
            var nodes = await Resolve(Document(Section("s1", Row("r1").WithStyle("columns", "1"))));
            var css = compiler.Compile(nodes);

            Assert.DoesNotContain("@media", css);
        }

        [Fact]
        public async Task A_style_key_the_schema_does_not_declare_is_ignored()
        {
            var doc = Document(Section("s1").WithStyle("notAProperty", "value"));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            Assert.DoesNotContain("notAProperty", css);
            Assert.DoesNotContain("value", css);
        }

        [Fact]
        public async Task A_property_that_does_not_apply_to_the_node_is_ignored()
        {
            // letterSpacing is a typography property; a Row has no text of its own.
            var doc = Document(Section("s1", Row("r1").WithStyle("letterSpacing", "0.4em")));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);

            Assert.DoesNotContain("letter-spacing", css);
        }

        // ---- responsive ----------------------------------------------------------------

        [Fact]
        public async Task A_per_breakpoint_override_becomes_a_media_query_rule()
        {
            var section = Section("s1").WithStyle("padding", "96px 24px");
            section.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["padding"] = "32px 16px" }
            };

            var nodes = await Resolve(Document(section));
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "s1").StyleClass;

            Assert.Contains("padding:96px 24px", BaseRule(css, styleClass));
            Assert.Contains("padding:32px 16px",
                MediaRule(css, "@media (max-width: 767px)", styleClass));
        }

        [Fact]
        public async Task Each_breakpoint_gets_its_own_media_query()
        {
            var row = Row("r1").WithStyle("columns", "4");
            row.Responsive["tablet"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "2" }
            };
            row.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "1" }
            };

            var nodes = await Resolve(Document(Section("s1", row)));
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "r1").StyleClass;

            Assert.Contains("--cms-row-columns:4", BaseRule(css, styleClass));
            Assert.Contains("--cms-row-columns:2", MediaRule(css, "@media (max-width: 1023px)", styleClass));
            Assert.Contains("--cms-row-columns:1", MediaRule(css, "@media (max-width: 767px)", styleClass));
        }

        [Fact]
        public async Task The_narrower_breakpoint_is_emitted_after_the_wider_one()
        {
            // Desktop-first: the mobile rule has to win over the tablet rule, and CSS
            // decides that by source order for equal specificity.
            var row = Row("r1").WithStyle("columns", "4");
            row.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "1" }
            };
            row.Responsive["tablet"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["columns"] = "2" }
            };

            var nodes = await Resolve(Document(Section("s1", row)));
            var css = compiler.Compile(nodes);

            Assert.True(css.IndexOf("@media (max-width: 1023px)") < css.IndexOf("@media (max-width: 767px)"),
                "the tablet block must come before the mobile block");
        }

        [Fact]
        public async Task Order_can_be_overridden_per_device_so_a_split_can_swap_on_mobile()
        {
            // The image/text swap from the brief, expressed without a second page.
            var image = Column("imgCol").WithStyle("order", "1");
            var text = Column("textCol").WithStyle("order", "2");
            image.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["order"] = "2" }
            };
            text.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["order"] = "1" }
            };

            var nodes = await Resolve(Document(Section("s1", Row("r1", image, text))));
            var css = compiler.Compile(nodes);

            Assert.Contains("order:1", BaseRule(css, Find(nodes, "imgCol").StyleClass));
            Assert.Contains("order:2",
                MediaRule(css, "@media (max-width: 767px)", Find(nodes, "imgCol").StyleClass));
            Assert.Contains("order:1",
                MediaRule(css, "@media (max-width: 767px)", Find(nodes, "textCol").StyleClass));
        }

        [Fact]
        public async Task Alignment_is_expressible_per_breakpoint_even_though_it_rides_on_a_class()
        {
            var column = Column("c1").WithStyle("align", "left");
            column.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["align"] = "center" }
            };

            var nodes = await Resolve(Document(Section("s1", Row("r1", column))));
            var css = compiler.Compile(nodes);

            var rule = MediaRule(css, "@media (max-width: 767px)", Find(nodes, "c1").StyleClass);
            Assert.Contains("text-align:center", rule);
            Assert.Contains("align-items:center", rule);
        }

        [Fact]
        public async Task A_hidden_only_override_produces_no_rule_because_visibility_is_a_class()
        {
            var section = Section("s1");
            section.Responsive["mobile"] = new NodeResponsiveOverride { Hidden = true };

            var nodes = await Resolve(Document(section));
            var css = compiler.Compile(nodes);

            Assert.Equal("", css);
            Assert.Null(Find(nodes, "s1").StyleClass);
        }

        [Fact]
        public async Task A_state_property_is_never_emitted_inside_a_media_query()
        {
            var button = Node(CmsNodeType.Button, "b1").WithStyle("hoverBackground", "#123456");
            button.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["hoverBackground"] = "#654321" }
            };

            var nodes = await Resolve(Document(Section("s1", Container("c1", button))));
            var css = compiler.Compile(nodes);

            Assert.DoesNotContain("#654321", css);
        }

        // ---- states and layers ----------------------------------------------------------

        [Fact]
        public async Task A_hover_property_becomes_a_hover_rule()
        {
            var doc = Document(Section("s1", Container("c1",
                Node(CmsNodeType.Button, "b1")
                    .WithStyle("background", "#1f5fbf")
                    .WithStyle("hoverBackground", "#17488f"))));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "b1").StyleClass;

            Assert.Contains("background-color:#1f5fbf", BaseRule(css, styleClass));
            Assert.Matches(Regex.Escape(Scope + "." + styleClass) + @":hover\{[^}]*background-color:#17488f", css);
        }

        [Fact]
        public async Task An_overlay_dresses_its_own_layer_not_the_section()
        {
            var doc = Document(Section("s1")
                .WithStyle("backgroundImage", "/media/hero.jpg")
                .WithStyle("overlay", "#000000")
                .WithStyle("overlayOpacity", "0.55"));

            var nodes = await Resolve(doc);
            var css = compiler.Compile(nodes);
            var styleClass = Find(nodes, "s1").StyleClass;

            // The image is on the section...
            Assert.Contains("background-image:url('/media/hero.jpg')", BaseRule(css, styleClass));
            // ...and the overlay on the layer between it and the content.
            Assert.Matches(
                Regex.Escape(Scope + "." + styleClass) + @" \.cms-overlay\{[^}]*background-color:#000000",
                css);
            Assert.Matches(
                Regex.Escape(Scope + "." + styleClass) + @" \.cms-overlay\{[^}]*opacity:0\.55", css);
            Assert.DoesNotContain("opacity:0.55", BaseRule(css, styleClass) ?? "");
        }

        // ---- output hygiene --------------------------------------------------------------

        [Fact]
        public async Task Compiled_css_is_balanced_and_carries_no_markup()
        {
            var section = Section("s1")
                .WithStyle("background", "#101820")
                .WithStyle("backgroundImage", "/media/hero.jpg")
                .WithStyle("overlay", "#000000")
                .WithStyle("padding", "96px 24px")
                .WithStyle("minHeight", "70vh");
            section.Responsive["mobile"] = new NodeResponsiveOverride
            {
                Style = new Dictionary<string, string> { ["padding"] = "40px 16px" }
            };

            var css = compiler.Compile(await Resolve(Document(section)));

            Assert.Equal(css.Count(ch => ch == '{'), css.Count(ch => ch == '}'));
            Assert.DoesNotContain("<", css);
            Assert.DoesNotContain("</style", css);
        }

        [Fact]
        public async Task Every_repeated_instance_of_a_template_shares_the_templates_rule()
        {
            var provider = new FakeContentSourceProvider("Reviews", new[] { "Title" },
                Enumerable.Range(1, 5).Select(i => new Dictionary<string, object>
                {
                    ["Title"] = "Review " + i
                }).ToList());

            var row = Row("r1", Column("col", Heading("{{Title}}", "hd").WithStyle("color", "muted")))
                .Bind("Reviews", 5);
            var service = new NodeRenderService(new FakeRegistry(provider),
                NullLogger<NodeRenderService>.Instance);

            var nodes = await service.ResolveAsync(Document(Section("s1", row)));
            var css = compiler.Compile(nodes);

            var headings = Flatten(nodes).Where(n => n.Type == CmsNodeType.Heading).ToList();
            Assert.Equal(5, headings.Count);
            Assert.Single(headings.Select(h => h.StyleClass).Distinct());
            Assert.Equal(1, Regex.Matches(css, "color:var\\(--cms-color-muted\\)").Count);
        }
    }
}
