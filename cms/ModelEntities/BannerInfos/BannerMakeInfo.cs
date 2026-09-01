using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BannerInfos
{
    public class BannerMakeInfo : BannerModelInfo
    {
        public List<BannerImageDetails> BannerImageDetailsList { get; set; }
        public string BannerImageDetailsJson { get; set; }

        //public string[] Descriptions { get; set; }
        //public string[] Images { get; set; }
        //public string[] Titles { get; set; }
        //public string[] Links { get; set; }
    }
    public class BannerImageDetails
    {
        public string Descriptions { get; set; }
        public string Images { get; set; }
        public string ResponsiveImage { get; set; }
        public string Titles { get; set; }
        public string Links { get; set; }
    }

}
