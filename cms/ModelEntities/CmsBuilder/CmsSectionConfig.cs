using System.Collections.Generic;

namespace ModelEntities.CmsBuilder
{
    public class ManualContentConfig
    {
        public string Html { get; set; }
        public string ImageUrl { get; set; }
        public string ButtonText { get; set; }
        public string ButtonUrl { get; set; }
    }

    public class DisplayRules
    {
        public int ItemCount { get; set; } = 6;
        public int Columns { get; set; } = 3;
        public string SortBy { get; set; }
        public bool SortDescending { get; set; }
        public Dictionary<string, string> Filters { get; set; } = new Dictionary<string, string>();
        public string ButtonText { get; set; }
        public string ButtonUrl { get; set; }
    }

    // Semantic field (Title/Image/Description/Rating/...) -> source's own field name.
    public class FieldMapping
    {
        public Dictionary<string, string> Mappings { get; set; } = new Dictionary<string, string>();
    }

    // Foundation for the responsive engine - visibility only for now. Extending this later
    // (per-breakpoint columns, order, spacing) means adding fields here, not new columns.
    public class ResponsiveConfig
    {
        public bool HideOnDesktop { get; set; }
        public bool HideOnTablet { get; set; }
        public bool HideOnMobile { get; set; }
    }
}
