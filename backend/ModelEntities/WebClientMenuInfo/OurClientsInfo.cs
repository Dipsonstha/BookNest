using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    [Table("OurClients")]
    public class OurClientsInfo : CrudCommonInfo
    {
        [Key]
        public Guid ClientsId { get; set; }
        [Required]
        public string CLientName { get; set; }
        public string ClientImg { get; set; }
    }
    public sealed class SummaryOurClients
    {
        public IEnumerable<OurClientsInfo> ListClients { get; set; }
        public FilterInfo Filter { get; set; } = new();
    }
}
