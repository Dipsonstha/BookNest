using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
    public sealed class AppRoleInfo:CommonInfo
    {
        // public int RoleID { get; set; }
        //public int CompanyID { get; set; }
        [Required]
        public string RoleName { get; set; }
        public string CompanyName { get; set; }
        //public string CompanyGUID { get; set; }
        public bool IsSystemRole { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
    }
}
