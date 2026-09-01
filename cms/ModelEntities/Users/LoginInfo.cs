using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
   public class LoginInfo
    {
        [Required(ErrorMessage = "Email is required.")]
        [DataType(DataType.EmailAddress)]
        public string EmailID { get; set; }
        //[RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[#$^+=!*()@%&]).{8,}$",
        //   ErrorMessage = "Should have at least one lower case," +
        //   "Should have at least one upper case," +
        //   "Should have at least one number," +
        //   "Should have at least one special character," +
        //   "Minimum 8 characters")]
        [Required]
        [StringLength(100, ErrorMessage = "Password Length must be 8 character long", MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        [Display(Name = "Remember Me")]
        public bool Remember { get; set; }
        public string LoginIP { get; set; }
        public string Location { get; set; }
        public string LoginDevice { get; set; }
        public string Browser { get; set; }
        public string CompanyCode { get; set; }
        public bool IsExtranalLogin { get; set; }
        public string ReturnUrl { get; set; } = "/";
    }
}
