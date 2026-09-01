using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class PasswordManager: CommonInfo
    {
        //public Guid UserID { get; set; }
        [Required]
        public string Password { get; set; }
        [Required]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[#$^+=!*()@%&]).{8,}$",
           ErrorMessage = "Should have at least one lower case,\n" +
           "Should have at least one upper case, \n" +
           "Should have at least one number, \n" +
           "Should have at least one special character,\n" +
           "Minimum 8 characters")]
        [StringLength(100, ErrorMessage = "Password Length must be 8 character long", MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; }
        [Required]
        [DataType(DataType.Password), Compare("NewPassword")]
        public string ConfirmPassword { get; set; }
        public string PasswordSalt { get; set; }
        public int PasswordFormat { get; set; }
    }
}
