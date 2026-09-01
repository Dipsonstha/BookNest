using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class KhaltiInfo
    {
        public Guid AppId { get; set; }
        public string KhaltiVerifyURL { get; set; }
        public string InitiatePaymentURL { get; set; }
        public string ConfirmTransactionURL { get; set; }
        public string LiveSecretkey { get; set; }
        public string LivePublicKey { get; set; }
        public string TestSecretkey { get; set; }
        public string TestPublicKey { get; set; }
        public bool UseLive { get; set; }
    }
}
