using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class ClientsiteMenuOrder: CommonInfo
    {
        public ClientsiteMenuPosition[] Position { get; set; }
        public int Update { get; set; }
        public int NewOrderID { get; set; }
        public Guid MenuGUID { get; set; }
    }
}
