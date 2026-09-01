using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class Smtp : CommonInfo
    {
        public Guid AppId { get; set; }
        [Required]
        public string SmtpServerAddress { get; set; }
        [Required]
        public string SmtpPort { get; set; }
        [Required]
        public string Email { get; set; }
        [Required]
        public string Password { get; set; } = string.Empty;
        
        public string CCEmail { get; set; }
        
        public string CCName { get; set; }
        public string Name { get; set; }
    }
}
