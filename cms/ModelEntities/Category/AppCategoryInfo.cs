using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Category
{
    public class AppCategoryInfo : CommonInfo
    {
        public Guid CategoryGUID { get; set; }
        public int CategoryID { get; set; }
        public int ParentCategory { get; set; }
        [Required]
        [RegularExpression(@"^[0-9a-zA-Z''-'\s]{1,40}$", ErrorMessage = "special characters are not  allowed.")]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Maximum 20 characters")]
        public string CategoryName { get; set; }
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Maximum 100 characters")]
        public string CompleteName { get; set; }
        [StringLength(500, MinimumLength = 0, ErrorMessage = "Maximum 500 characters")]
        public string ShortDescription { get; set; }
        public string FullDescription { get; set; }
        public int DisplayOrder { get; set; }
        public bool Published { get; set; }
        public bool Showonhomepage { get; set; }
        public bool ShowInCollection { get; set; }
        public string CategoryImage { get; set; }
        public int LimitedtToCustomerRoles { get; set; }
        public int GridStyleID { get; set; }
        public string BadgeStyle { get; set; }
        public string BadgeText { get; set; }
        public string URLAlias { get; set; }
    }

    public class SummaryCategory
    {
        public PageListed<AppCategoryInfo> Page { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public List<AppCategoryInfo> LstCateogry { get; set; }
    }
}
