using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.MenuEntities
{
    public class MenuPosition : CommonInfo
    {
        public int NewOrderID { get; set; }
        public Guid MenuID { get; set; }
    }
    public class NewMenuOrderModel: CommonInfo
    {
        public MenuPosition[] Position { get; set; }
        public int Update { get; set; }
        public int NewOrderID { get; set; }
        public Guid MenuID { get; set; }
    }
}
