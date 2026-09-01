using ModelEntities.SystemManageModel;
using System.Collections.Generic;

namespace ModelEntities.CmsBuilder
{
    public class BuilderViewModel
    {
        public CmsPageInfo Page { get; set; }
        public List<CmsPageInfo> AllPages { get; set; } = new List<CmsPageInfo>();
        public SiteInfo Branding { get; set; }

        // The page's composition tree. The canvas, the node tree panel and the settings
        // panel all operate on this single document - the same one the preview renders.
        public CmsDocument Document { get; set; }
    }
}
