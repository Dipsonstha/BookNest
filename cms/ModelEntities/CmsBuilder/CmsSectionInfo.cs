using ModelEntities.CommonEntities;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEntities.CmsBuilder
{
    // MIGRATION ONLY. The retired flat section store, kept so
    // CmsSectionToDocumentConverter can still lift a pre-node-engine page into a
    // composition document. Nothing reads this for rendering or editing - a page's
    // structure lives in CmsPage.DocumentJson. Do not add features against it.
    [Table("CmsSection")]
    public class CmsSectionInfo : CrudCommonInfo
    {
        [Key]
        public Guid SectionID { get; set; }
        public Guid PageID { get; set; }
        public string SectionType { get; set; }
        public string ContentSourceType { get; set; } = "Manual";
        public int OrderIndex { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string LayoutVariant { get; set; }
        public string ManualContentJson { get; set; }
        public string FieldMappingJson { get; set; }
        public string DisplayRulesJson { get; set; }
        public string ResponsiveJson { get; set; }
    }

    // Still active: the sentinel that marks a node/section as hand-authored rather
    // than bound to a content source.
    public static class CmsContentSourceType
    {
        public const string Manual = "Manual";
    }
}
