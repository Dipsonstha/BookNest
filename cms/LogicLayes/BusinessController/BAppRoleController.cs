using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class BAppRoleController
    {
        public async Task<AppRoleInfo> AddRole(AppRoleInfo objAppRoleInfo, Guid UserID)
        {
            objAppRoleInfo.AddedBy = UserID;
            return await new AppRoleDataProvider().AddRoleAsync(objAppRoleInfo);
        }
        public async Task<SummaryRole> GetRoleList(SummaryRole objRoleSummary)
        {
            var lst = await new AppRoleDataProvider().GetRoleList(objRoleSummary.Filter);
            objRoleSummary.Page = new PageListed<AppRoleInfo>(lst, objRoleSummary.Filter.Row, objRoleSummary.Filter.Fetch).CreateListForView();
            return objRoleSummary;
        }
        public async Task<AppRoleInfo> GetRoleByID(int roleID)
        {
            return await new AppRoleDataProvider().GetRoleByID(roleID);
        }
        public async Task DeleteRole(DeleteModelInfo objDeleteInfo, Guid UserID)
        {
            objDeleteInfo.DeletedBy = UserID;
            await new AppRoleDataProvider().DeleteRole(objDeleteInfo);
        }
    }
}
