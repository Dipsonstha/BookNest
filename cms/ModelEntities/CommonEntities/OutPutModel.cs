using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
   public class OutPutModel
    {
        public bool isPercentage { get; set; }
        public decimal Amount { get; set; }
        public int OutValue { get; set; }
        public Guid UserID { get; set; }
        public string Message { get; set; }
        public Guid OutPutGUID { get; set; }
        public bool Success { get; set; }
        public Guid BlogID { get; set; }
    }
}
