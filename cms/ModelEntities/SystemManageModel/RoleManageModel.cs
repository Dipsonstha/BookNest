using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class RoleManageModel:CommonInfo
    {
        public string ControllerName { get; set; }
        public int ControllerID { get; set; }
        public bool IsActive { get; set; }
        //public bool IsDeleted { get; set; }
        /// public int RoleID { get; set; }
        public bool Type { get; set; }
        public int ACLKeyID { get; set; }
        public string DisplayName { get; set; }
        public string URl { get; set; }
        public bool Status { get; set; }
        public long RoleACLID { get; set; }
        public int GeneralID { get; set; }
        //public int RoleID { get; set; }
        public string GeneralRoleName { get; set; }
    }
}
