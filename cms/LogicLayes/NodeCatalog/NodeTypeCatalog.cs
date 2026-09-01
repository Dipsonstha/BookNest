using LogicLayes.DesignSystem;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LogicLayes.NodeCatalog
{
    public interface INodeTypeCatalog
    {
        IReadOnlyList<NodeTypeDefinition> GetAll();
        NodeTypeDefinition Get(string type);
        bool CanContain(string parentType, string childType);
    }

    public sealed class NodeTypeCatalog : INodeTypeCatalog
    {
        // What each type IS: its element, what it may contain, and the content it carries.
        // Its design properties are not listed here - they come from NodeStyleSchema, so
        // the panel can only ever offer a control the compiler can render.
        private static readonly List<NodeTypeDefinition> Structure = new List<NodeTypeDefinition>
        {
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Section, Label = "Section", Icon = "fa-window-maximize",
                Category = "Layout", IsContainer = true,
                AllowedChildTypes = new List<string>
                {
                    CmsNodeType.Container, CmsNodeType.Row, CmsNodeType.Grid, CmsNodeType.Nav
                },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Container, Label = "Container", Icon = "fa-square-o",
                Category = "Layout", IsContainer = true,
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Row, Label = "Columns", Icon = "fa-columns",
                Category = "Layout", IsContainer = true, SupportsDataBinding = true,
                AllowedChildTypes = new List<string> { CmsNodeType.Column },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Column, Label = "Column", Icon = "fa-square-o",
                Category = "Layout", IsContainer = true,
            },
            new NodeTypeDefinition
            {
                // Fits as many items per line as will hold their minimum width, so a
                // collection reflows instead of being pinned to a column count.
                Type = CmsNodeType.Grid, Label = "Grid", Icon = "fa-th",
                Category = "Layout", IsContainer = true, SupportsDataBinding = true,
                AllowedChildTypes = new List<string>
                {
                    CmsNodeType.Card, CmsNodeType.Column, CmsNodeType.Container
                },
            },
            new NodeTypeDefinition
            {
                // A surface, not a fixed card shape: it holds whatever the page needs.
                Type = CmsNodeType.Card, Label = "Card", Icon = "fa-clone",
                Category = "Layout", IsContainer = true,
            },
            new NodeTypeDefinition
            {
                // Composed from ordinary children rather than being a hardcoded navbar.
                Type = CmsNodeType.Nav, Label = "Nav bar", Icon = "fa-bars",
                Category = "Layout", IsContainer = true,
                AllowedChildTypes = new List<string>
                {
                    CmsNodeType.Image, CmsNodeType.Heading, CmsNodeType.Text,
                    CmsNodeType.Html, CmsNodeType.Button, CmsNodeType.Container,
                    CmsNodeType.Spacer,
                },
            },

            new NodeTypeDefinition
            {
                Type = CmsNodeType.Heading, Label = "Heading", Icon = "fa-header", Category = "Content",
                Props =
                {
                    new NodePropDefinition { Name = "text", Label = "Text", Editor = "text" },
                    new NodePropDefinition
                    {
                        Name = "level", Label = "Level", Editor = "select",
                        Options = new List<string> { "h1", "h2", "h3", "h4", "h5", "h6" },
                        Hint = "Document structure. Visual size is under Typography.",
                    }
                },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Text, Label = "Text", Icon = "fa-align-left", Category = "Content",
                Props = { new NodePropDefinition { Name = "text", Label = "Text", Editor = "textarea" } },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Html, Label = "Rich Text", Icon = "fa-file-text-o", Category = "Content",
                Props = { new NodePropDefinition { Name = "html", Label = "Content", Editor = "richtext" } },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Image, Label = "Image", Icon = "fa-picture-o", Category = "Content",
                Props =
                {
                    new NodePropDefinition { Name = "src", Label = "Image", Editor = "image" },
                    new NodePropDefinition { Name = "alt", Label = "Alt text", Editor = "text" }
                },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Button, Label = "Button", Icon = "fa-hand-pointer-o", Category = "Content",
                Props =
                {
                    new NodePropDefinition { Name = "text", Label = "Label", Editor = "text" },
                    new NodePropDefinition { Name = "href", Label = "Link", Editor = "url" }
                },
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Divider, Label = "Divider", Icon = "fa-minus", Category = "Content"
            },
            new NodeTypeDefinition
            {
                Type = CmsNodeType.Spacer, Label = "Spacer", Icon = "fa-arrows-v", Category = "Content"
            },
        };

        private readonly List<NodeTypeDefinition> definitions;

        public NodeTypeCatalog(INodeStyleSchema styleSchema)
        {
            // Each type's design properties are whatever the style schema says apply to
            // it. This is the join that makes "no control without a rendering path"
            // structural: there is no second list to fall out of step with.
            definitions = Structure.Select(d => new NodeTypeDefinition
            {
                Type = d.Type,
                Label = d.Label,
                Icon = d.Icon,
                Category = d.Category,
                IsContainer = d.IsContainer,
                AllowedChildTypes = d.AllowedChildTypes,
                SupportsDataBinding = d.SupportsDataBinding,
                Props = d.Props,
                StyleProps = styleSchema.For(d.Type)
                    .Where(p => p.Key != "variant")
                    .ToList(),
            }).ToList();
        }

        public IReadOnlyList<NodeTypeDefinition> GetAll() => definitions;

        public NodeTypeDefinition Get(string type)
        {
            if (string.IsNullOrEmpty(type))
            {
                return null;
            }
            return definitions.FirstOrDefault(d => string.Equals(d.Type, type, StringComparison.OrdinalIgnoreCase));
        }

        public bool CanContain(string parentType, string childType)
        {
            // A section is only ever a top-level node; nothing may contain one.
            if (string.Equals(childType, CmsNodeType.Section, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var parent = Get(parentType);
            if (parent == null || !parent.IsContainer)
            {
                return false;
            }
            // An open container (no explicit whitelist) accepts any non-section type.
            if (parent.AllowedChildTypes == null || parent.AllowedChildTypes.Count == 0)
            {
                return true;
            }
            return parent.AllowedChildTypes.Any(t => string.Equals(t, childType, StringComparison.OrdinalIgnoreCase));
        }
    }
}
