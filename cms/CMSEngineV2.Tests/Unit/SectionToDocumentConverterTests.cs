using CMSEngineV2.Tests.TestSupport;
using CommonServices.DataHandling;
using LogicLayes.CmsBuilder;
using LogicLayes.NodeCatalog;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    // CmsSectionToDocumentConverter is the only remaining reader of the retired
    // CmsSection table: it runs once, the first time a pre-node-engine page is opened
    // in the builder. These tests pin that one-way migration.
    public class SectionToDocumentConverterTests
    {
        private readonly CmsSectionToDocumentConverter converter = new CmsSectionToDocumentConverter();
        private readonly INodeTypeCatalog catalog = Design.Catalog();

        private static CmsSectionInfo Manual(string title, string subtitle = null, string html = null,
            string image = null, string buttonText = null, string buttonUrl = null, int order = 1,
            string variant = null, Guid? id = null)
        {
            return new CmsSectionInfo
            {
                SectionID = id ?? Guid.NewGuid(),
                PageID = Guid.NewGuid(),
                SectionType = "RichText",
                ContentSourceType = CmsContentSourceType.Manual,
                OrderIndex = order,
                Title = title,
                Subtitle = subtitle,
                LayoutVariant = variant,
                ManualContentJson = new AppJson().Serialize(new ManualContentConfig
                {
                    Html = html, ImageUrl = image, ButtonText = buttonText, ButtonUrl = buttonUrl
                }),
            };
        }

        private static CmsSectionInfo Bound(string title, string sourceType,
            Dictionary<string, string> mappings, DisplayRules rules = null, int order = 1)
        {
            return new CmsSectionInfo
            {
                SectionID = Guid.NewGuid(),
                PageID = Guid.NewGuid(),
                SectionType = "CardGrid",
                ContentSourceType = sourceType,
                OrderIndex = order,
                Title = title,
                FieldMappingJson = new AppJson().Serialize(new FieldMapping { Mappings = mappings }),
                DisplayRulesJson = new AppJson().Serialize(rules ?? new DisplayRules()),
            };
        }

        [Fact]
        public async Task An_empty_section_list_converts_to_an_empty_document()
        {
            var doc = await converter.ConvertAsync(new List<CmsSectionInfo>());
            Assert.Equal(1, doc.SchemaVersion);
            Assert.Empty(doc.Root);
        }

        [Fact]
        public async Task Sections_convert_in_OrderIndex_order_regardless_of_input_order()
        {
            var doc = await converter.ConvertAsync(new[]
            {
                Manual("Third", order: 3), Manual("First", order: 1), Manual("Second", order: 2)
            });

            var titles = doc.Root
                .Select(s => s.Children.Single().Children.First().Props["text"]);
            Assert.Equal(new[] { "First", "Second", "Third" }, titles);
        }

        [Fact]
        public async Task A_section_keeps_its_own_id_so_selection_survives_the_cutover()
        {
            var id = Guid.NewGuid();
            var doc = await converter.ConvertAsync(new[] { Manual("Hi", id: id) });

            Assert.Equal(id.ToString(), doc.Root.Single().Id);
        }

        [Fact]
        public async Task A_manual_section_becomes_heading_subheading_image_html_and_button()
        {
            var doc = await converter.ConvertAsync(new[]
            {
                Manual("Title", "Subtitle", "<p>Body</p>", "/img/a.png", "Go", "/go")
            });

            var children = doc.Root.Single().Children.Single().Children;
            Assert.Equal(
                new[] { CmsNodeType.Heading, CmsNodeType.Heading, CmsNodeType.Image, CmsNodeType.Html, CmsNodeType.Button },
                children.Select(c => c.Type));
            Assert.Equal("h2", children[0].Props["level"]);
            Assert.Equal("h4", children[1].Props["level"]);
            Assert.Equal("/img/a.png", children[2].Props["src"]);
            Assert.Equal("<p>Body</p>", children[3].Props["html"]);
            Assert.Equal("/go", children[4].Props["href"]);
        }

        [Fact]
        public async Task Absent_manual_fields_produce_no_nodes_at_all()
        {
            var doc = await converter.ConvertAsync(new[] { Manual("Only a title") });

            var children = doc.Root.Single().Children.Single().Children;
            Assert.Single(children);
            Assert.Equal(CmsNodeType.Heading, children[0].Type);
        }

        [Fact]
        public async Task A_button_with_text_but_no_url_is_dropped()
        {
            var doc = await converter.ConvertAsync(new[] { Manual("T", buttonText: "Go", buttonUrl: null) });

            Assert.DoesNotContain(DocumentValidator.Flatten(doc), n => n.Type == CmsNodeType.Button);
        }

        [Fact]
        public async Task A_data_bound_section_becomes_a_repeating_Row_over_a_single_Column_template()
        {
            var doc = await converter.ConvertAsync(new[]
            {
                Bound("What people say", "Reviews",
                    new Dictionary<string, string> { ["Title"] = "Title", ["Description"] = "Description" },
                    new DisplayRules { ItemCount = 4, Columns = 2, SortBy = "OrderNo", SortDescending = true })
            });

            var row = doc.Root.Single().Children.Single().Children.Last();
            Assert.Equal(CmsNodeType.Row, row.Type);
            Assert.Equal("Reviews", row.DataBinding.SourceType);
            Assert.True(row.DataBinding.Repeat);
            Assert.Equal(4, row.DataBinding.ItemCount);
            Assert.Equal("OrderNo", row.DataBinding.SortBy);
            Assert.True(row.DataBinding.SortDescending);
            Assert.Equal("2", row.Style["columns"]);
            Assert.Equal(CmsNodeType.Column, row.Children.Single().Type);
        }

        [Fact]
        public async Task The_four_fixed_semantic_slots_become_inline_field_placeholders()
        {
            // This is the unlock the node engine was built for: the old model could only
            // ever express Title/Image/Description/Rating, and only through a mapping
            // table. After conversion those are ordinary {{Field}} references that the
            // user can edit, remove or extend to any field the provider exposes.
            var doc = await converter.ConvertAsync(new[]
            {
                Bound("Reviews", "Reviews", new Dictionary<string, string>
                {
                    ["Image"] = "Image", ["Title"] = "Title",
                    ["Rating"] = "OrderNo", ["Description"] = "Description",
                })
            });

            var card = DocumentValidator.Flatten(doc).Single(n => n.Type == CmsNodeType.Column);
            Assert.Equal("{{Image}}", card.Children[0].Props["src"]);
            Assert.Equal("{{Title}}", card.Children[1].Props["text"]);
            Assert.Equal("{{OrderNo}}", card.Children[2].Props["text"]);
            Assert.Equal("{{Description}}", card.Children[3].Props["html"]);
        }

        [Fact]
        public async Task An_unmapped_slot_produces_no_node()
        {
            var doc = await converter.ConvertAsync(new[]
            {
                Bound("Reviews", "Reviews", new Dictionary<string, string> { ["Title"] = "Title" })
            });

            var card = DocumentValidator.Flatten(doc).Single(n => n.Type == CmsNodeType.Column);
            Assert.Single(card.Children);
            Assert.Equal(CmsNodeType.Heading, card.Children[0].Type);
        }

        [Fact]
        public async Task Zero_columns_falls_back_to_three_rather_than_dividing_by_zero()
        {
            var doc = await converter.ConvertAsync(new[]
            {
                Bound("R", "Reviews", new Dictionary<string, string> { ["Title"] = "Title" },
                    new DisplayRules { Columns = 0 })
            });

            var row = DocumentValidator.Flatten(doc).Single(n => n.Type == CmsNodeType.Row);
            Assert.Equal("3", row.Style["columns"]);
        }

        [Fact]
        public async Task Responsive_visibility_flags_carry_over_to_the_section_node()
        {
            var section = Manual("T");
            section.ResponsiveJson = new AppJson().Serialize(new ResponsiveConfig
            {
                HideOnTablet = true, HideOnMobile = true
            });

            var node = (await converter.ConvertAsync(new[] { section })).Root.Single();

            Assert.True(node.Responsive["tablet"].Hidden);
            Assert.True(node.Responsive["mobile"].Hidden);
            Assert.False(node.Responsive.ContainsKey("desktop"));
        }

        [Fact]
        public async Task A_layout_variant_carries_over_as_a_style_token()
        {
            var node = (await converter.ConvertAsync(new[] { Manual("T", variant: "hero") })).Root.Single();
            Assert.Equal("hero", node.Style["variant"]);
        }

        [Fact]
        public async Task Null_and_malformed_config_json_convert_without_throwing()
        {
            var section = new CmsSectionInfo
            {
                SectionID = Guid.NewGuid(), SectionType = "CardGrid", ContentSourceType = "Reviews",
                Title = "T", ManualContentJson = "not json", FieldMappingJson = null,
                DisplayRulesJson = "{ broken", ResponsiveJson = "",
            };

            var doc = await converter.ConvertAsync(new[] { section });

            Assert.Single(doc.Root);
            Assert.Empty(DocumentValidator.Validate(doc, catalog));
        }

        [Fact]
        public async Task Every_converted_document_is_structurally_valid_and_uniquely_identified()
        {
            var doc = await converter.ConvertAsync(new[]
            {
                Manual("Hero", "Sub", "<p>x</p>", "/i.png", "Go", "/go", order: 1, variant: "hero"),
                Bound("Reviews", "Reviews",
                    new Dictionary<string, string> { ["Title"] = "Title", ["Image"] = "Image" },
                    new DisplayRules { ItemCount = 3, Columns = 3, ButtonText = "More", ButtonUrl = "/more" },
                    order: 2),
                Manual("Contact", order: 3),
            });

            var problems = DocumentValidator.Validate(doc, catalog);
            Assert.Empty(problems);

            var ids = DocumentValidator.Flatten(doc).Select(n => n.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
        }
    }
}
