using CommonServices.DataHandling;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.CmsBuilder
{
    // Lifts the legacy flat CmsSection rows into a composition document so existing
    // pages keep rendering identically once the node engine takes over.
    //
    // The important translation: the old model mapped four fixed semantic slots
    // (Title/Image/Description/Rating) onto a content source's field names. Nodes drop
    // that vocabulary entirely and reference the source's own field names inline as
    // {{FieldName}}, so a converted section can afterwards bind any field the provider
    // exposes without a code change.
    public sealed class CmsSectionToDocumentConverter
    {
        public async Task<CmsDocument> ConvertAsync(IEnumerable<CmsSectionInfo> sections)
        {
            var document = new CmsDocument();
            foreach (var section in sections.OrderBy(s => s.OrderIndex))
            {
                document.Root.Add(await ConvertSectionAsync(section));
            }
            return document;
        }

        private async Task<CmsNode> ConvertSectionAsync(CmsSectionInfo section)
        {
            var json = new AppJson();
            var isManual = string.Equals(section.ContentSourceType, CmsContentSourceType.Manual,
                StringComparison.OrdinalIgnoreCase);

            var container = new CmsNode { Id = NewId(), Type = CmsNodeType.Container };

            if (!string.IsNullOrWhiteSpace(section.Title))
            {
                container.Children.Add(Heading(section.Title, "h2"));
            }
            if (!string.IsNullOrWhiteSpace(section.Subtitle))
            {
                container.Children.Add(Heading(section.Subtitle, "h4"));
            }

            if (isManual)
            {
                var manual = await json.Deserialize<ManualContentConfig>(section.ManualContentJson)
                             ?? new ManualContentConfig();

                if (!string.IsNullOrWhiteSpace(manual.ImageUrl))
                {
                    container.Children.Add(Image(manual.ImageUrl, section.Title));
                }
                if (!string.IsNullOrWhiteSpace(manual.Html))
                {
                    container.Children.Add(new CmsNode
                    {
                        Id = NewId(),
                        Type = CmsNodeType.Html,
                        Props = new Dictionary<string, string> { ["html"] = manual.Html }
                    });
                }
                if (!string.IsNullOrWhiteSpace(manual.ButtonText) && !string.IsNullOrWhiteSpace(manual.ButtonUrl))
                {
                    container.Children.Add(Button(manual.ButtonText, manual.ButtonUrl));
                }
            }
            else
            {
                var mapping = await json.Deserialize<FieldMapping>(section.FieldMappingJson) ?? new FieldMapping();
                var rules = await json.Deserialize<DisplayRules>(section.DisplayRulesJson) ?? new DisplayRules();

                container.Children.Add(BuildRepeatRow(section, mapping, rules));

                if (!string.IsNullOrWhiteSpace(rules.ButtonText) && !string.IsNullOrWhiteSpace(rules.ButtonUrl))
                {
                    container.Children.Add(Button(rules.ButtonText, rules.ButtonUrl));
                }
            }

            var sectionNode = new CmsNode
            {
                // Reuse the section's own id so builder selection/preview highlighting
                // keeps working across the cutover.
                Id = section.SectionID.ToString(),
                Type = CmsNodeType.Section,
                Children = { container }
            };
            if (!string.IsNullOrWhiteSpace(section.LayoutVariant))
            {
                sectionNode.Style["variant"] = section.LayoutVariant;
            }

            var responsive = await json.Deserialize<ResponsiveConfig>(section.ResponsiveJson) ?? new ResponsiveConfig();
            AddHidden(sectionNode, "desktop", responsive.HideOnDesktop);
            AddHidden(sectionNode, "tablet", responsive.HideOnTablet);
            AddHidden(sectionNode, "mobile", responsive.HideOnMobile);

            return sectionNode;
        }

        // The old CardGrid: a data-bound repeat whose per-item template is one Column.
        private static CmsNode BuildRepeatRow(CmsSectionInfo section, FieldMapping mapping, DisplayRules rules)
        {
            var row = new CmsNode
            {
                Id = NewId(),
                Type = CmsNodeType.Row,
                DataBinding = new NodeDataBinding
                {
                    SourceType = section.ContentSourceType,
                    Repeat = true,
                    ItemCount = rules.ItemCount,
                    SortBy = rules.SortBy,
                    SortDescending = rules.SortDescending,
                }
            };
            row.Style["columns"] = (rules.Columns > 0 ? rules.Columns : 3).ToString();

            var card = new CmsNode { Id = NewId(), Type = CmsNodeType.Column };

            // Each old semantic slot becomes a direct {{field}} reference on a component.
            if (TryField(mapping, "Image", out var imageField))
            {
                card.Children.Add(Image(Binding(imageField), null));
            }
            if (TryField(mapping, "Title", out var titleField))
            {
                card.Children.Add(Heading(Binding(titleField), "h5"));
            }
            if (TryField(mapping, "Rating", out var ratingField))
            {
                card.Children.Add(Text(Binding(ratingField)));
            }
            if (TryField(mapping, "Description", out var descriptionField))
            {
                card.Children.Add(new CmsNode
                {
                    Id = NewId(),
                    Type = CmsNodeType.Html,
                    Props = new Dictionary<string, string> { ["html"] = Binding(descriptionField) }
                });
            }

            row.Children.Add(card);
            return row;
        }

        private static bool TryField(FieldMapping mapping, string slot, out string field)
        {
            field = null;
            if (mapping?.Mappings == null)
            {
                return false;
            }
            return mapping.Mappings.TryGetValue(slot, out field) && !string.IsNullOrWhiteSpace(field);
        }

        private static string Binding(string fieldName) => "{{" + fieldName + "}}";

        private static void AddHidden(CmsNode node, string breakpoint, bool hidden)
        {
            if (hidden)
            {
                node.Responsive[breakpoint] = new NodeResponsiveOverride { Hidden = true };
            }
        }

        private static string NewId() => Guid.NewGuid().ToString();

        private static CmsNode Heading(string text, string level) => new CmsNode
        {
            Id = NewId(),
            Type = CmsNodeType.Heading,
            Props = new Dictionary<string, string> { ["text"] = text, ["level"] = level }
        };

        private static CmsNode Text(string text) => new CmsNode
        {
            Id = NewId(),
            Type = CmsNodeType.Text,
            Props = new Dictionary<string, string> { ["text"] = text }
        };

        private static CmsNode Image(string src, string alt) => new CmsNode
        {
            Id = NewId(),
            Type = CmsNodeType.Image,
            Props = new Dictionary<string, string> { ["src"] = src, ["alt"] = alt ?? string.Empty }
        };

        private static CmsNode Button(string text, string url) => new CmsNode
        {
            Id = NewId(),
            Type = CmsNodeType.Button,
            Props = new Dictionary<string, string> { ["text"] = text, ["href"] = url }
        };
    }
}
