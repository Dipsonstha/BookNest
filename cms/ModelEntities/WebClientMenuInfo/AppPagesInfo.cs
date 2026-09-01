using Microsoft.AspNetCore.Builder;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    [Table("AppPages")]
    public sealed class AppPagesInfo : CrudCommonInfo
    {
        [Key]
        public Guid PageID { get; set; }
        public Guid MenuID { get; set; }
        public int PageOrder { get; set; }
        [Required]
        public string Title { get; set; }
        public string Description { get; set; }
        public string PageUrl { get; set; }
        [Required]
        public string KeyWord { get; set; }
        public string SeoImage { get; set; }
        [Required]
        public string PageType { get; set; }
    }
    public sealed class PageSummary
    {
        public IEnumerable<AppPagesInfo> ListPage { get; set; }
        public PageListed<AppPagesInfo> Page { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
    }

}
