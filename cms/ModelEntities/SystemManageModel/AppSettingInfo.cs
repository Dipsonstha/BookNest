using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class Captach
    {
        public string SiteKey { get; set; }
        public string Secrect { get; set; }

    }
    public class AppSettingInfo : CommonInfo
    {
        public Guid AppId { get; set; }
        public string SettingName { get; set; }
        public string Settings { get; set; }
    }
}
