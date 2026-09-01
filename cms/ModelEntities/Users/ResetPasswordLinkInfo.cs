using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class ResetPasswordLinkInfo
    {
        [Required]
        public string Fid { get; set; }
        [Required]
        public string Exp { get; set; }

        public string Redirect { get; set; }
    }
}
