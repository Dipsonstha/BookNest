using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class ClientsiteMenuPosition : CommonInfo
    {
        public int NewOrderID { get; set; }
        public Guid MenuGUID { get; set; }
    }
}
