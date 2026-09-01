using DapperCrud.Attribute;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEntities.SystemManageModel
{
    [Table("Gallery")]
    public class GalleryInfo : CrudCommonInfo
    {
        [Key]
        public Guid GalleryID { get; set; }
        public string GalleryName { get; set; }
        public string VideoLink { get; set; }
        public string CoverImage { get; set; }
        public string Image { get; set; }
        public string DeleteImg { get; set; }
        public bool IsVideo { get; set; }
        public string Category { get; set; }
        public bool IsFeatured { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class GallerySummary
    {
        public FilterInfo Filter { get; set; }
        public PageListed<GalleryInfo> PageGallery { get; set; }
        public PageListed<GalleryInfo> VideoGallery { get; set; }
        public List<FacebookPost> FacebookPosts { get; set; }
    }
}
