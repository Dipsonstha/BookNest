using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public class AfterUserLogin
    {
        public Guid UserID { get; set; }
        public string EmailID { get; set; }
        public string SmallPhoto { get; set; }
        public string MediumPhoto { get; set; }
        public string Password { get; set; }
        public int PasswordFormat { get; set; }

        /// <summary>
        /// Set during sign-in when the stored credential verified under the legacy
        /// PBKDF2-HMACSHA1 algorithm rather than the current HMACSHA256 one (audit E-10).
        /// Not persisted; it exists so the account can be migrated on a future sign-in.
        /// </summary>
        public bool PasswordNeedsRehash { get; set; }
        public string PasswordSalt { get; set; }
        public string FullName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string MobileNumber { get; set; }
        public DateTime? DOB { get; set; }
        public Guid CompanyGUID { get; set; }
        public Guid BranchGUID { get; set; }
        public int CompanyID { get; set; }
        public int RoleID { get; set; }
        public int Gender { get; set; }
        public int AccessLevel { get; set; }
        public bool IsSystemRole { get; set; }
        public bool IsVerified { get; set; }
        public int UserStatusID { get; set; }
        public string RoleName { get; set; }
        public Guid ConnectionID { get; set; } // it use for subagent information id
        public string Message { get; set; }// only use when user is block or not verfiyed
    }
}
