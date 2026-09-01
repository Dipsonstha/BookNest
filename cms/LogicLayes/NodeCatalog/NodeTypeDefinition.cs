using LogicLayes.DesignSystem;
using System.Collections.Generic;

namespace LogicLayes.NodeCatalog
{
    // UI metadata for one node type: how it is labelled in the tree, what it may
    // contain, and which props the settings panel should offer. Declared once here so
    // the tree, the add-component palette, nesting validation and the settings panel
    // all agree without each hardcoding its own list.
    public class NodeTypeDefinition
    {
        public string Type { get; set; }

        // Shown to users instead of the raw type/id.
        public string Label { get; set; }
        public string Icon { get; set; }

        // "Layout" or "Content" - groups the palette.
        public string Category { get; set; }

        // Can hold children (drop target).
        public bool IsContainer { get; set; }

        // null/empty = any child type is valid.
        public List<string> AllowedChildTypes { get; set; }

        // Whether this type can repeat over a content source.
        public bool SupportsDataBinding { get; set; }

        // Content fields - what the node says.
        public List<NodePropDefinition> Props { get; set; } = new List<NodePropDefinition>();

        // Design fields - what the node looks like. Populated by the catalog from
        // NodeStyleSchema rather than declared here, so every control the panel renders
        // has a compiler that can render it.
        public List<StylePropertyDefinition> StyleProps { get; set; } = new List<StylePropertyDefinition>();
    }

    public class NodePropDefinition
    {
        public string Name { get; set; }
        public string Label { get; set; }

        // text | textarea | richtext | url | image | select | number
        public string Editor { get; set; } = "text";
        public List<string> Options { get; set; }
        public string Placeholder { get; set; }
        public string Hint { get; set; }
    }
}
