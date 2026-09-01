using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class FileModelInfo
    {
        public Guid MediaId { get; set; }
        public string MediaFile { get; set; }
        public string MediaType { get; set; }
        public DateTime AddedOn { get; set; } = DateTime.UtcNow;
        public Guid AddedBy { get; set; }
    }
}
