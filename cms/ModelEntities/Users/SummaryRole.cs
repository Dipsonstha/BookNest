using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class SummaryRole
    {
        public PageListed<AppRoleInfo> Page { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
    }
}
