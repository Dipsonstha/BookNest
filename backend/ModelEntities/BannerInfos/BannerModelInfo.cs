using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BannerInfos
{
    public class BannerModelInfo:CommonInfo
    {
        public Guid BannerID { get; set; }
        public Guid LinkGUID { get; set; }
        public string BannerName { get; set; }
        public string RecommendSize { get; set; }
        public string Type { get; set; }
        public string Bannerhtml { get; set; }
        public bool IsSystem { get; set; }
    }
}
