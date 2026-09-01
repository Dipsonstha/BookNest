using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class SummaryUser
    {
        public IList<UserInfo> LstUser { get; set; }
        public PageListed<UserInfo> Page { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
    }
}
