using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ModelEntities.SystemManageModel
{
    public static class PermissionServices
    {
        public static bool IsThisGroup(IList<RoleManageModel> RolePermission, int[] UrlIds, string permissionname)
        {
            //int[] UrlIds = StringManuplation.StringToArrayInt(UrlID);
            int urlidlen = UrlIds.Length;
            int i = 0;

            foreach (var item in UrlIds)
            {
                var obj = RolePermission.Where(x => x.ACLKeyID == item && x.Type).FirstOrDefault();
                if (obj != null)
                {
                    i++;
                }
                if (i == urlidlen)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
