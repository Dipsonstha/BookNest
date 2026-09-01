using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class SMTPAuthProvider
    {
        public Guid SMTPID { get; set; }
        public string SMTPServerAddress { get; set; }
        public int SMTPPort { get; set; }
        public bool SMTPUsesSSL { get; set; }
        public string SMTPUserName { get; set; }
        public string SMTPPassword { get; set; }
        public string CCEmail { get; set; }
        public string CCName { get; set; }
        public string Name { get; set; }
    }
}
