using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.AppPageSeoEntities
{
    public class AppPageSeoInfo : CommonInfo
    {
        public Guid AppPageSeoGUID { get; set; }

        public Guid LinkGUID { get; set; }

        public string Title { get; set; }

        public string MetaDescription { get; set; }
        public string Metakeywords { get; set; }
        [Required]
        //[RegularExpression(@"^[0-9a-zA-Z''-'\s]{1,40}$", ErrorMessage = "special characters are not  allowed.")]
        public string URLAlias { get; set; }
        public string Image { get; set; }

    }
    public class SummaryAppPageSeoInfo
    {
        public PageListed<AppPageSeoInfo> Page { get; set; }
        public List<AppPageSeoInfo> ListPage { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
    }
}
