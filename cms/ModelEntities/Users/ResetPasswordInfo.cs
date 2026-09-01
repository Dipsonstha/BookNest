using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class ResetPasswordInfo : CommonInfo
    {
        [Required]
        [StringLength(100, ErrorMessage = "Password Length must be 8 character long", MinimumLength = 8)]
        public string NewPassword { get; set; }
        [Required]
        [DataType(DataType.Password), Compare("NewPassword")]
        public string ConfirmPassword { get; set; }
        public string PasswordSalt { get; set; }
        public int PasswordFormat { get; set; }
    }
}
