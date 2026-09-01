using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class DeleteModelInfo:CommonInfo
    {
        public Guid DeletedGuidID { get; set; }
        public int DeletedID { get; set; }
    }
}
