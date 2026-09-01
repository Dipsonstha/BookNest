using System.Collections.Generic;

namespace ModelEntities.CmsBuilder
{
    // One node in a page's composition tree. The same shape serves every level of
    // Page -> Section -> Container -> Row -> Column -> Component, so the renderer and
    // the builder only ever deal with nodes, never with section-specific models.
    //
    // Values are kept as strings throughout: everything a node emits ends up as HTML
    // text, an attribute, or a CSS value, and it keeps JSON round-tripping free of
    // JsonElement casting. Numeric-looking settings ("3" columns, "20px") are parsed
    // at the point of use.
    public class CmsNode
    {
        public string Id { get; set; }
        public string Type { get; set; }

        // Content: text, html, src, href, alt, level ("h2"), etc. A value may contain
        // {{FieldName}} placeholders, resolved against the nearest data-bound ancestor.
        public Dictionary<string, string> Props { get; set; } = new Dictionary<string, string>();

        // Design tokens (align, padding, background, columns, gap...). Never raw CSS
        // from the user - the renderer decides which keys it honours.
        public Dictionary<string, string> Style { get; set; } = new Dictionary<string, string>();

        // Breakpoint key ("tablet" / "mobile") -> overrides for that width.
        public Dictionary<string, NodeResponsiveOverride> Responsive { get; set; }
            = new Dictionary<string, NodeResponsiveOverride>();

        // Non-null turns this node into a data-bound region. With Repeat = true its
        // Children act as a per-item template, which is what replaces the old
        // hardcoded card-grid + fixed Title/Image/Description/Rating slots.
        public NodeDataBinding DataBinding { get; set; }

        public List<CmsNode> Children { get; set; } = new List<CmsNode>();
    }

    public class NodeResponsiveOverride
    {
        public bool? Hidden { get; set; }
        public Dictionary<string, string> Style { get; set; } = new Dictionary<string, string>();
    }

    public class NodeDataBinding
    {
        // Key into IContentSourceRegistry (e.g. "Reviews", "Gallery").
        public string SourceType { get; set; }
        public bool Repeat { get; set; } = true;
        public int ItemCount { get; set; } = 6;
        public string SortBy { get; set; }
        public bool SortDescending { get; set; }
    }

    // Node type vocabulary. Adding a component means adding a constant here plus a
    // case in the node renderer - no schema or engine change.
    public static class CmsNodeType
    {
        // Structural
        public const string Section = "Section";
        public const string Container = "Container";
        public const string Row = "Row";
        public const string Column = "Column";

        // A grid fits as many items per line as will hold their minimum width, which is
        // what a card collection wants; a Row is a fixed column count.
        public const string Grid = "Grid";

        // A surface with its own background, border and radius. Structurally a container -
        // it holds whatever the page needs, so it is not a fixed "card" shape.
        public const string Card = "Card";

        // A horizontal band of links, logos and buttons. Composed from ordinary child
        // nodes rather than being a hardcoded navbar.
        public const string Nav = "Nav";

        // Leaf components
        public const string Heading = "Heading";
        public const string Text = "Text";
        public const string Html = "Html";
        public const string Image = "Image";
        public const string Button = "Button";
        public const string Divider = "Divider";
        public const string Spacer = "Spacer";
    }
}
