using System.Collections.Generic;

namespace ModelEntities.CmsBuilder
{
    // A node after the render service has resolved it: {{Field}} placeholders
    // substituted, data-bound repeats expanded into real children. The Razor
    // partial walks this and does no data access of its own.
    public class RenderedNode
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public Dictionary<string, string> Props { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> Style { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, NodeResponsiveOverride> Responsive { get; set; }
            = new Dictionary<string, NodeResponsiveOverride>();
        public List<RenderedNode> Children { get; set; } = new List<RenderedNode>();

        // Assigned by the style compiler: the generated class carrying this node's design
        // properties. Nodes with identical styling share one, so a repeated template or a
        // grid of cards emits one rule rather than one per instance.
        public string StyleClass { get; set; }

        public string Prop(string key)
        {
            return Props != null && Props.TryGetValue(key, out var v) ? v : null;
        }

        public string StyleValue(string key)
        {
            return Style != null && Style.TryGetValue(key, out var v) ? v : null;
        }
    }
}
