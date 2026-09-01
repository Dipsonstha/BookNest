using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.NotificationSummary
{
    public class NotificationInfo:CommonInfo
    {
        public Guid NotificationID { get; set; }
        public int NotificationTypeID { get; set; }
        public string NotificationtypeName { get; set; }
        public string NotifyUrl { get; set; }
        public Guid SenderID { get; set; }
        public string NotificationText { get; set; }
    }
}
