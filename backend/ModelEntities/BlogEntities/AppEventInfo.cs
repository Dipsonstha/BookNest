using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BlogEntities
{
    [Table("AppEvent")]
    public sealed class AppEventInfo : CrudCommonInfo
    {

        [Key]
        public Guid Id { get; set; }
        public string EventName { get; set; }
        public DateTime EventDate { get; set; }
        public string EventStart { get; set; }
        public string EventEnd { get; set; }
        public string Location { get; set; }
        public int EventType { get; set; }
        public int? OrderNo { get; set; }

        public string Details { get; set; }


    }
    public sealed class AppEventSummary
    {
        public IEnumerable<AppEventInfo> AppEvents { get; set; }
        public FilterInfo Filter { get; set; } = new();
    }
}
