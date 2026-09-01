using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class Sms : CommonInfo
    {
        public Guid AppId { get; set; }
        [Required]
        public string Url { get; set; }
        [Required]
        public string Token { get; set; }
        [Required]
        public string From { get; set; }
    }
}
