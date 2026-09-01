using ModelEntities.CommonEntities;
using ModelEntities.CustomeValidation;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class RegisterationInfo: CommonInfo
    {
        [Required(ErrorMessage = "Email is Required.")]
        public string EmailID { get; set; }
        [Required]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[#$^+=!*()@%&]).{8,}$",
           ErrorMessage = "Should have at least one lower case," +
           "Should have at least one upper case," +
           "Should have at least one number," +
           "Should have at least one special character," +
           "Minimum 8 characters")]
        [StringLength(100, ErrorMessage = "Password Length must be 8 character long", MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string Password { get; set; }
        [Display(Name = "Conform Password")]
        [DataType(DataType.Password), Compare("Password")]
        public string ConfirmPassword { get; set; }
        [Required]
        public string FirstName { get; set; }
        [Required]
        public string LastName { get; set; }
        [Required]
        public string MobileNumber { get; set; }
        public DateTime? DOB { get; set; }
        public int PasswordFormat { get; set; }
        public bool IsVerified { get; set; }
        public string PasswordSalt { get; set; }
        public Guid ConnectionID { get; set; } = Guid.Empty; /// use for subagent login
        public string ContactMobile { get; set; } /// use for subagent login
        //public int RoleID { get; set; }
    }
    public class EditProfileInfo : CommonInfo
    {
        [Required(ErrorMessage = "Email is Required.")]
        public string EmailID { get; set; }
   
        [Required]
        public string FirstName { get; set; }
        [Required]
        public string LastName { get; set; }
        [Required]
        public string MobileNumber { get; set; }
        [DateLessThanOrEqualToToday]
        public DateTime? DOB { get; set; }
        public int Gender { get; set; }
    }
}
