using CommonServices.AppSettings;
using ModelEntities.CommonEntities;
using ModelEntities.Users;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class AppRoleDataProvider: ConnectionDataProvider
    {
        //public AppRoleDataProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        public async Task<AppRoleInfo> AddRoleAsync(AppRoleInfo objAppRoleInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@RoleID", objAppRoleInfo.RoleID),
                new SQLParam("@CompanyID", objAppRoleInfo.CompanyID),
                new SQLParam("@RoleName", objAppRoleInfo.RoleName),
                new SQLParam("@IsSystemRole", objAppRoleInfo.IsSystemRole),
                new SQLParam("@IsActive", objAppRoleInfo.IsActive),
                new SQLParam("@AccessLevel", objAppRoleInfo.AccessLevel),
                new SQLParam("@AddedOn", objAppRoleInfo.AddedOn),
                new SQLParam("@AddedBy", objAppRoleInfo.AddedBy),
            };
            objAppRoleInfo = await new SQLGetAsync()
                .ExecuteAsObjectAsync<AppRoleInfo>("[dbo].[usp_AppRole_Update]", param);
            return objAppRoleInfo;
        }
        public async Task<IList<AppRoleInfo>> GetRoleList(FilterInfo Filter)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@Search", Filter.Search),
            };
            return await new SQLGetListAsync().ExecuteAsListAsync<AppRoleInfo>("[dbo].[usp_AppRole_List]", param);
        }
        public async Task<AppRoleInfo> GetRoleByID(int RoleID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@RoleID", RoleID),
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<AppRoleInfo>("[dbo].[usp_AppRole_SelectByID]", param);
        }
        public async Task DeleteRole(DeleteModelInfo objDeleteInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@RoleID", objDeleteInfo.DeletedID),
                new SQLParam("@DeletedBy", objDeleteInfo.DeletedBy),
                new SQLParam("@DeletedOn", objDeleteInfo.DeletedOn),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppRole_Deleted]", param);
        }
    }
}
