using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class SummaryPermissionGroup
    {
        public FilterInfo Filter { get; set; }
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public PageListed<PermissionGroupInfo> Page { get; set; }
    }
}
