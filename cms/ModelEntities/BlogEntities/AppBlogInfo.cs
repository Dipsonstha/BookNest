using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BlogEntities
{
    public class AppBlogInfo : CommonInfo
    {
        public Guid BlogID { get; set; }
        [Required]
        public string Title { get; set; }
        [Required]
        public string ContentType { get; set; }
        [Required]
        [Display(Name = "Short Description")]
        public string Description { get; set; }
        public string PageUrl { get; set; }
        public Guid PageID { get; set; }
        //[Required]
        public Guid[] PageIDs { get; set; }
        [Required]
        public string Keyword { get; set; }
        public string SeoImage { get; set; }
        public bool IsActive { get; set; }
        public bool IsDraft { get; set; }
        [Display(Name = "Active Form")]
        public DateTime PostedOn { get; set; } = DateTime.UtcNow.Date;
        [Display(Name = "Description")]
        [Required]
        public string Content { get; set; }
        public string MenuName { get; set; }
        public string MenuUrl { get; set; }
    }


    [Table("AppBlogs")]
    public class Blog : CrudCommonInfo
    {
        [Key]
        public Guid BlogID { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string PageUrl { get; set; }
        public Guid? PageID { get; set; }
        public string? Keyword { get; set; }
        public string SeoImage { get; set; }
        public bool? IsDraft { get; set; }
        public DateTime? PostedOn { get; set; }
        public string? Content { get; set; }
        public string? ContentType { get; set; }
    }
}
