using ModelEntities.CmsDesign;
using ModelEntities.SystemManageModel;
using System.Collections.Generic;

namespace ModelEntities.CmsBuilder
{
    public class PageRenderModel
    {
        public CmsPageInfo Page { get; set; }
        public SiteInfo Branding { get; set; }

        // The site's design system with every token resolved. Emitted as CSS custom
        // properties, and the vocabulary node styles are expressed in.
        public ResolvedTheme Theme { get; set; }

        // When true (builder canvas only, never the public route), nodes render with the
        // click-to-select, hover and selection-overlay wiring.
        public bool Editable { get; set; }

        // The resolved composition tree - the only content source for a rendered page.
        // Empty for a page that has no document yet.
        public List<RenderedNode> Nodes { get; set; } = new List<RenderedNode>();

        // The stylesheet the nodes' generated classes need, compiled from their design
        // properties. Written into the page head after the design stylesheet, so a node's
        // own settings win over the theme defaults.
        public string GeneratedCss { get; set; }
    }
}
