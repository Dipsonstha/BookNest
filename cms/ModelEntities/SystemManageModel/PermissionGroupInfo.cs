using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class PermissionGroupInfo:CommonInfo
    {
        public IEnumerable<RoleManageModel> ListRoleManageModel { get; set; }
        //public int PermissionID { get; set; }
        [Required]
        public string PermissionName { get; set; }
        public int[] UrlIDs { get; set; }
        public string UrlID { get; set; }
    }
}
