using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class AllDropDownInfo
    {
        public string TableName { get; set; }
        public string DisplayName { get; set; }
        public string IDColumnName { get; set; }
        public string ValueColumnName { get; set; }
        public string ValueName { get; set; }
        public string ExtraColumName { get; set; }
        public string ExtraDisplayName { get; set; }
        public string Condition { get; set; }
    }
}
