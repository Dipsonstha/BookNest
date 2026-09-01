using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class MessageSummary
    {
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public PageListed<AppMessageInfo> Page { get; set; }
    }
}
