using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CommonServices.DataHandling
{
    public class EncryptionConfig
    {
        public string PassPhrase { get; set; }
        public string SaltValue { get; set; }
        public string HashAlgorithm { get; set; }
        public string PasswordIterations { get; set; }
        public string InitVector { get; set; }
        public string KeySize { get; set; }
        public string SecretKey { get; set; }
    }
}
