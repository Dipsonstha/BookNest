using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEntities.CmsBuilder
{
    [Table("CmsPage")]
    public class CmsPageInfo : CrudCommonInfo
    {
        [Key]
        public Guid PageID { get; set; }
        public string Title { get; set; }
        public string Slug { get; set; }
        public int Status { get; set; }
        public string PageType { get; set; } = "Generic";
        public string LayoutTemplate { get; set; }

        // Serialized CmsDocument - the page's composition tree and the sole source for
        // rendering and editing. Null only on a page never opened in the builder, which
        // renders as empty.
        public string DocumentJson { get; set; }
    }

    public static class CmsPageStatus
    {
        public const int Draft = 0;
        public const int Published = 1;
    }

    public sealed class CmsPageSummary
    {
        public IEnumerable<CmsPageInfo> ListPages { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
    }
}
