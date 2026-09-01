using CMSEngineV2.Tests.TestSupport;
using LogicLayes.NodeCatalog;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    public class NodeTypeCatalogTests
    {
        private readonly INodeTypeCatalog catalog = Design.Catalog();

        public static IEnumerable<object[]> AllTypes()
            => Design.Catalog().GetAll().Select(d => new object[] { d.Type });

        [Fact]
        public void Catalog_covers_every_declared_node_type()
        {
            var declared = typeof(CmsNodeType).GetFields()
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .ToList();

            var registered = catalog.GetAll().Select(d => d.Type).ToList();

            Assert.Equal(declared.OrderBy(x => x), registered.OrderBy(x => x));
        }

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void Every_type_has_ui_metadata(string type)
        {
            var d = catalog.Get(type);
            Assert.NotNull(d);
            Assert.False(string.IsNullOrWhiteSpace(d.Label), $"{type} has no Label");
            Assert.False(string.IsNullOrWhiteSpace(d.Icon), $"{type} has no Icon");
            Assert.Contains(d.Category, new[] { "Layout", "Content" });
        }

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void Every_content_field_is_usable_by_the_settings_panel(string type)
        {
            var d = catalog.Get(type);
            foreach (var p in d.Props)
            {
                Assert.False(string.IsNullOrWhiteSpace(p.Name), $"{type} has a prop with no Name");
                Assert.False(string.IsNullOrWhiteSpace(p.Label), $"{type}.{p.Name} has no Label");
                Assert.Contains(p.Editor, new[] { "text", "textarea", "richtext", "url", "image", "select", "number" });
                if (p.Editor == "select")
                {
                    Assert.True(p.Options != null && p.Options.Count > 0,
                        $"{type}.{p.Name} is a select with no Options");
                }
            }
        }

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void Every_design_field_comes_from_the_style_schema(string type)
        {
            // The catalog does not declare design fields of its own; it projects the
            // schema. If that ever changes, a control could exist with no compiler.
            var schema = Design.Schema();
            var expected = schema.For(type).Where(p => p.Key != "variant").Select(p => p.Key);
            Assert.Equal(expected, catalog.Get(type).StyleProps.Select(p => p.Key));
        }

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void Field_names_are_unique_within_a_type(string type)
        {
            var d = catalog.Get(type);
            Assert.Equal(d.Props.Select(p => p.Name).Distinct().Count(), d.Props.Count);
            Assert.Equal(d.StyleProps.Select(p => p.Key).Distinct().Count(), d.StyleProps.Count);
        }

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void A_content_field_and_a_design_field_never_share_a_name(string type)
        {
            // They live in different dictionaries on the node, so a clash would make the
            // settings panel render two controls that write to different places.
            var d = catalog.Get(type);
            var contentNames = d.Props.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain(d.StyleProps.Select(p => p.Key), k => contentNames.Contains(k));
        }

        [Fact]
        public void Get_is_case_insensitive_and_null_safe()
        {
            Assert.NotNull(catalog.Get("heading"));
            Assert.NotNull(catalog.Get("HEADING"));
            Assert.Null(catalog.Get("NotAType"));
            Assert.Null(catalog.Get(null));
            Assert.Null(catalog.Get(""));
        }

        // The nesting matrix. Section is top-level only; Row holds Columns only;
        // Container/Column are open; leaves hold nothing.
        [Theory]
        [InlineData("Section", "Container", true)]
        [InlineData("Section", "Row", true)]
        [InlineData("Section", "Grid", true)]
        [InlineData("Section", "Nav", true)]
        [InlineData("Grid", "Card", true)]
        [InlineData("Grid", "Heading", false)]
        [InlineData("Card", "Heading", true)]
        [InlineData("Card", "Row", true)]
        [InlineData("Nav", "Button", true)]
        [InlineData("Nav", "Row", false)]
        [InlineData("Section", "Heading", false)]
        [InlineData("Section", "Section", false)]
        [InlineData("Container", "Heading", true)]
        [InlineData("Container", "Row", true)]
        [InlineData("Container", "Section", false)]
        [InlineData("Row", "Column", true)]
        [InlineData("Row", "Heading", false)]
        [InlineData("Row", "Container", false)]
        [InlineData("Column", "Heading", true)]
        [InlineData("Column", "Row", true)]
        [InlineData("Column", "Section", false)]
        [InlineData("Heading", "Text", false)]
        [InlineData("Text", "Text", false)]
        [InlineData("Image", "Text", false)]
        [InlineData("Button", "Text", false)]
        [InlineData("Divider", "Text", false)]
        [InlineData("Spacer", "Text", false)]
        public void CanContain_enforces_the_nesting_matrix(string parent, string child, bool expected)
        {
            Assert.Equal(expected, catalog.CanContain(parent, child));
        }

        [Fact]
        public void No_container_may_ever_hold_a_Section()
        {
            foreach (var d in catalog.GetAll())
            {
                Assert.False(catalog.CanContain(d.Type, CmsNodeType.Section),
                    $"{d.Type} wrongly accepts a Section");
            }
        }

        [Fact]
        public void Unknown_or_null_parent_contains_nothing()
        {
            Assert.False(catalog.CanContain("NotAType", "Heading"));
            Assert.False(catalog.CanContain(null, "Heading"));
        }

        [Fact]
        public void Only_container_types_advertise_themselves_as_drop_targets()
        {
            var containers = catalog.GetAll().Where(d => d.IsContainer).Select(d => d.Type).OrderBy(x => x);
            Assert.Equal(
                new[] { "Card", "Column", "Container", "Grid", "Nav", "Row", "Section" },
                containers);
        }

        [Fact]
        public void The_repeating_layout_types_support_data_binding()
        {
            var bindable = catalog.GetAll().Where(d => d.SupportsDataBinding)
                .Select(d => d.Type).OrderBy(x => x);
            Assert.Equal(new[] { CmsNodeType.Grid, CmsNodeType.Row }, bindable);
        }

        [Fact]
        public void A_whitelisted_container_rejects_types_outside_its_whitelist()
        {
            var row = catalog.Get(CmsNodeType.Row);
            Assert.Equal(new List<string> { CmsNodeType.Column }, row.AllowedChildTypes);
            foreach (var d in catalog.GetAll().Where(x => x.Type != CmsNodeType.Column))
            {
                Assert.False(catalog.CanContain(CmsNodeType.Row, d.Type));
            }
        }
    }
}
