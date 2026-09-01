using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class SummaryWebsiteSection
    {
        public IList<HomePageSectionInfo> WebsiteSectionList { get; set; }
        public IList<HomePageSectionInfo> Homelist { get; set; }
        public IList<HomePageSectionInfo> Sections { get; set; }
        public IList<HomePageSectionInfo> Category { get; set; }
        public IList<ClientMenuInfo> WebsiteMenuInfo { get; set; }
        public FilterInfo Filter { get; set; }=new FilterInfo();
        public PageListed<HomePageSectionInfo> PageWebsiteSectionList { get; set; }
        public PagingInfo Paging { get; set; } = new PagingInfo();
    }
}
