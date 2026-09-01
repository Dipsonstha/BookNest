using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class SummaryPermission
    {
        public IList<PermissionGroupInfo> LstPermissionGroup { get; set; }
        public IList<RoleManageModel> RolePermission { get; set; }
        public int RoleID { get; set; }
        public Guid CompanyGUIID { get; set; }
    }
}
