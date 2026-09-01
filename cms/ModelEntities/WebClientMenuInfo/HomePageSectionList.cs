using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class HomePageSectionList : CommonInfo
    {
        public Guid[] SectionID { get; set; }
        public Guid MenuID { get; set; }
        public Guid MenuGUID { get; set; }

        public string[] SectionName { get; set; }
        public string[] Descriptions { get; set; }
    }
}
