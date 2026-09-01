using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BannerInfos
{
    public class BannerSectionPage
    {
        public PageListed<BannerMakeInfo> Page { get; set; }
        public IList<BannerMakeInfo> Bannermakelist { get; set; }
        public BannerMakeInfo Bannermakemodel { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
    }
}
