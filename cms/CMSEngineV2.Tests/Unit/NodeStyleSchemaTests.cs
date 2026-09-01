using CMSEngineV2.Tests.TestSupport;
using LogicLayes.DesignSystem;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    // The style schema is the contract that makes "every Builder control has a real
    // rendering path" structural. These tests hold both directions of it.
    public class NodeStyleSchemaTests
    {
        private readonly INodeStyleSchema schema = Design.Schema();

        public static IEnumerable<object[]> AllProperties()
            => Design.Schema().All.Select(p => new object[] { p.Key });

        public static IEnumerable<object[]> AllNodeTypes()
            => Design.Catalog().GetAll().Select(d => new object[] { d.Type });

        // A value that should compile for each editor kind.
        private static string SampleFor(StylePropertyDefinition p)
        {
            if (p.Options != null && p.Options.Any(o => !string.IsNullOrEmpty(o)))
            {
                return p.Options.First(o => !string.IsNullOrEmpty(o));
            }
            switch (p.Editor)
            {
                case "color": return "#123456";
                case "number": return "3";
                case "spacing": return "16px 24px";
                case "image": return "/media/sample.png";
                default: return "12px";
            }
        }

        [Theory]
        [MemberData(nameof(AllProperties))]
        public void Every_property_is_completely_declared(string key)
        {
            var p = schema.Get(key);
            Assert.NotNull(p);
            Assert.False(string.IsNullOrWhiteSpace(p.Label), $"{key} has no Label");
            Assert.Contains(p.Group, schema.Groups);
            Assert.Contains(p.Editor, new[]
            {
                "color", "spacing", "select", "text", "number", "radius", "shadow", "align", "image", "url"
            });
            Assert.NotNull(p.Declarations);
            if (p.Editor == "select" || p.Editor == "align" || p.Editor == "radius" || p.Editor == "shadow")
            {
                Assert.True(p.Options != null && p.Options.Count > 0,
                    $"{key} is a chooser with no Options");
            }
        }

        [Fact]
        public void Property_keys_are_unique()
        {
            var keys = schema.All.Select(p => p.Key).ToList();
            Assert.Equal(keys.Count, keys.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        // ---- the load-bearing invariant ------------------------------------------------

        [Theory]
        [MemberData(nameof(AllProperties))]
        public void Every_property_the_panel_offers_actually_compiles_to_css(string key)
        {
            // This is the test that stops an inert control ever shipping again. The only
            // exemption is the legacy "variant" key, which is retained so old documents
            // round-trip and is explicitly withheld from the panel.
            var p = schema.Get(key);
            if (key == "variant")
            {
                Assert.DoesNotContain(p, Design.Catalog().GetAll().SelectMany(d => d.StyleProps));
                return;
            }

            var nodeType = p.AppliesTo?.FirstOrDefault() ?? CmsNodeType.Section;
            var declarations = p.Declarations(new StyleContext
            {
                Value = SampleFor(p), NodeType = nodeType
            }) ?? Enumerable.Empty<string>();

            Assert.True(declarations.Any(d => !string.IsNullOrWhiteSpace(d)),
                $"'{key}' is offered by the settings panel but compiles to nothing");
        }

        [Theory]
        [MemberData(nameof(AllProperties))]
        public void Every_declaration_a_property_emits_is_well_formed(string key)
        {
            var p = schema.Get(key);
            var nodeType = p.AppliesTo?.FirstOrDefault() ?? CmsNodeType.Section;
            var declarations = p.Declarations(new StyleContext
            {
                Value = SampleFor(p), NodeType = nodeType
            }) ?? Enumerable.Empty<string>();

            foreach (var declaration in declarations)
            {
                Assert.Contains(":", declaration);
                Assert.DoesNotContain(";", declaration);
                Assert.DoesNotContain("}", declaration);
                Assert.DoesNotContain("{", declaration);
            }
        }

        [Theory]
        [MemberData(nameof(AllProperties))]
        public void Every_option_a_chooser_offers_is_a_value_it_can_compile(string key)
        {
            var p = schema.Get(key);
            if (p.Options == null)
            {
                return;
            }
            var nodeType = p.AppliesTo?.FirstOrDefault() ?? CmsNodeType.Section;

            foreach (var option in p.Options.Where(o => !string.IsNullOrEmpty(o)))
            {
                var declarations = p.Declarations(new StyleContext
                {
                    Value = option, NodeType = nodeType
                }) ?? Enumerable.Empty<string>();

                Assert.True(declarations.Any(d => !string.IsNullOrWhiteSpace(d)),
                    $"'{key}' offers '{option}' but compiles it to nothing");
            }
        }

        [Theory]
        [MemberData(nameof(AllNodeTypes))]
        public void Every_node_type_has_at_least_some_design_control(string nodeType)
        {
            Assert.NotEmpty(schema.For(nodeType));
        }

        [Fact]
        public void For_only_returns_properties_that_apply()
        {
            // A heading has no column count; a row has no letter spacing.
            Assert.DoesNotContain("columns", schema.For(CmsNodeType.Heading).Select(p => p.Key));
            Assert.DoesNotContain("letterSpacing", schema.For(CmsNodeType.Row).Select(p => p.Key));
            Assert.Contains("columns", schema.For(CmsNodeType.Row).Select(p => p.Key));
            Assert.Contains("letterSpacing", schema.For(CmsNodeType.Heading).Select(p => p.Key));
        }

        [Fact]
        public void Every_capability_the_brief_asked_for_has_a_property()
        {
            var required = new[]
            {
                "align", "width", "maxWidth", "minHeight", "columns", "columnTemplate",
                "minItemWidth", "direction", "justify", "alignItems", "order",
                "padding", "margin", "gap",
                "fontFamily", "fontSize", "fontWeight", "lineHeight", "letterSpacing",
                "textTransform", "color",
                "background", "backgroundImage", "backgroundSize", "backgroundPosition",
                "overlay", "overlayOpacity",
                "borderWidth", "borderStyle", "borderColor", "radius", "shadow",
                "imageWidth", "imageHeight", "aspectRatio", "objectFit", "objectPosition",
                "hoverBackground", "hoverColor", "height", "position",
            };
            var missing = required.Where(k => schema.Get(k) == null).ToList();
            Assert.True(missing.Count == 0, "missing style properties: " + string.Join(", ", missing));
        }

        [Fact]
        public void Groups_the_panel_renders_all_have_properties_in_them()
        {
            foreach (var group in schema.Groups)
            {
                Assert.True(schema.All.Any(p => p.Group == group), $"group '{group}' is empty");
            }
        }

        [Fact]
        public void A_state_property_is_never_offered_as_a_responsive_override()
        {
            // A hover rule inside a media query would be meaningless on touch devices and
            // the compiler does not emit one, so the panel must not offer it either.
            foreach (var p in schema.All.Where(p => p.State != null))
            {
                Assert.False(p.Responsive, $"{p.Key} is a {p.State} state and cannot be responsive");
            }
        }

        // ---- value safety --------------------------------------------------------------

        [Theory]
        [InlineData("red; } body { display:none")]
        [InlineData("</style><script>alert(1)</script>")]
        [InlineData("url(http://evil.example/x.png)")]
        [InlineData("expression(alert(1))")]
        [InlineData("16px /* } */")]
        [InlineData("@import 'http://evil.example/x.css'")]
        public void A_value_that_could_escape_its_declaration_compiles_to_nothing(string malicious)
        {
            // Style values come from a document an administrator can hand-edit and that
            // the builder posts wholesale, so the compiler refuses what it cannot vouch
            // for rather than trying to escape it.
            foreach (var p in schema.All.Where(p => p.Declarations != null))
            {
                var declarations = p.Declarations(new StyleContext
                {
                    Value = malicious,
                    NodeType = p.AppliesTo?.FirstOrDefault() ?? CmsNodeType.Section,
                }) ?? Enumerable.Empty<string>();

                foreach (var declaration in declarations)
                {
                    Assert.DoesNotContain("}", declaration);
                    Assert.DoesNotContain(";", declaration);
                    Assert.DoesNotContain("<", declaration);
                }
            }
        }

        [Theory]
        [InlineData("#fff", true)]
        [InlineData("#ffffff", true)]
        [InlineData("#ffffffcc", true)]
        [InlineData("rgba(0,0,0,.5)", true)]
        [InlineData("transparent", true)]
        [InlineData("primary", true)]
        [InlineData("red; }", false)]
        [InlineData("url(x)", false)]
        [InlineData("not-a-colour", false)]
        public void A_colour_is_accepted_only_if_it_really_is_one(string value, bool expected)
        {
            var declarations = schema.Get("background").Declarations(new StyleContext
            {
                Value = value, NodeType = CmsNodeType.Section
            });
            Assert.Equal(expected, declarations.Any());
        }

        [Theory]
        [InlineData("/media/hero.jpg", true)]
        [InlineData("https://cdn.example.com/hero.jpg", true)]
        [InlineData("javascript:alert(1)", false)]
        [InlineData("data:text/html;base64,PHNjcmlwdD4=", false)]
        [InlineData("/media/a'); } body { display:none", false)]
        public void A_background_image_is_accepted_only_from_a_safe_source(string value, bool expected)
        {
            var declarations = schema.Get("backgroundImage").Declarations(new StyleContext
            {
                Value = value, NodeType = CmsNodeType.Section
            });
            Assert.Equal(expected, declarations.Any());
        }

        [Fact]
        public void A_colour_token_name_resolves_to_the_theme_variable()
        {
            var declarations = schema.Get("color").Declarations(new StyleContext
            {
                Value = "primary", NodeType = CmsNodeType.Heading
            }).ToList();

            Assert.Contains("color:var(--cms-color-primary)", declarations);
        }

        [Fact]
        public void A_type_step_resolves_to_the_theme_variable_rather_than_a_pixel_value()
        {
            var declarations = schema.Get("fontSize").Declarations(new StyleContext
            {
                Value = "h2", NodeType = CmsNodeType.Heading
            }).ToList();

            Assert.Contains("font-size:var(--cms-text-h2)", declarations);
        }

        [Fact]
        public void Alignment_on_a_flex_container_also_lines_up_its_children()
        {
            var column = schema.Get("align").Declarations(new StyleContext
            {
                Value = "center", NodeType = CmsNodeType.Column
            }).ToList();
            Assert.Contains("text-align:center", column);
            Assert.Contains("align-items:center", column);

            var heading = schema.Get("align").Declarations(new StyleContext
            {
                Value = "center", NodeType = CmsNodeType.Heading
            }).ToList();
            Assert.Contains("text-align:center", heading);
            Assert.DoesNotContain("align-items:center", heading);
        }

        [Fact]
        public void A_column_count_outside_the_grid_range_compiles_to_nothing()
        {
            var p = schema.Get("columns");
            Assert.Empty(p.Declarations(new StyleContext { Value = "0", NodeType = CmsNodeType.Row }));
            Assert.Empty(p.Declarations(new StyleContext { Value = "99", NodeType = CmsNodeType.Row }));
            Assert.Empty(p.Declarations(new StyleContext { Value = "abc", NodeType = CmsNodeType.Row }));
            Assert.Single(p.Declarations(new StyleContext { Value = "4", NodeType = CmsNodeType.Row }));
        }
    }
}
