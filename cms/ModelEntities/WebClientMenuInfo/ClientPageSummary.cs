using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class ClientPageSummary
    {
        public List<HomePageSectionInfo> Homelist { get; set; }
        public List<HomePageSectionInfo> Sections { get; set; }
        public List<HomePageSectionInfo> Category { get; set; }
        public List<MenuInfo> menudetail { get; set; }
    }
}
