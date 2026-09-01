using CommonServices.AppSettings;
using Microsoft.SqlServer.Server;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class AppPermissionProvider: ConnectionDataProvider
    {
        //public AppPermissionProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        public async Task<RoleManageModel> ActionNameSave(RoleManageModel objRoleManageModel)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                 new SQLParam("@AddedBy", objRoleManageModel.AddedBy),
                 new SQLParam("@AddedOn", objRoleManageModel.AddedOn),
                 new SQLParam("@ControllerID", objRoleManageModel.ControllerID),
                 new SQLParam("@ControllerName", objRoleManageModel.ControllerName),
                 new SQLParam("@IsActive", objRoleManageModel.IsActive),
                 new SQLParam("@IsDeleted", objRoleManageModel.IsDeleted)
            };
            objRoleManageModel = await new SQLGetAsync().ExecuteAsObjectAsync<RoleManageModel>("[dbo].[usp_ActionNameSave]", param);
            return objRoleManageModel;
        }
        public async Task<bool> SavePath(RoleManageModel objRoleManageModel)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                 new SQLParam("@AddedBy", objRoleManageModel.AddedBy),
                 new SQLParam("@AddedOn", objRoleManageModel.AddedOn),
                 new SQLParam("@AclKeyID", objRoleManageModel.ACLKeyID),
                 new SQLParam("@ControllerID", objRoleManageModel.ControllerID),
                 new SQLParam("@Url", objRoleManageModel.URl),
                 new SQLParam("@DisplayName", objRoleManageModel.DisplayName)
            };
            SQLGetAsync SQLH = new SQLGetAsync();
            var data = await SQLH.ExecuteAsObjectAsync<RoleManageModel>("[dbo].[usp_PathSave]", param);
            return data.Status;
        }
        public async Task PermissionGroupUpdate(PermissionGroupInfo objPermissionGroupInfo)
        {

            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@PermissionID",objPermissionGroupInfo.PermissionID),
                new SQLParam("@PermissionName",objPermissionGroupInfo.PermissionName),
                new SQLParam("@UrlID",objPermissionGroupInfo.UrlID),
                new SQLParam("@AddedOn",objPermissionGroupInfo.AddedOn),
                new SQLParam("@AddedBy",objPermissionGroupInfo.AddedBy),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppPermissionGroup_Update]", param);
        }
        public async Task<PermissionGroupInfo> GetPermissionInfoByID(int PermissionID)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@PermissionID",PermissionID)
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<PermissionGroupInfo>("[dbo].[usp_AppPermissionGroup_Select]", param);
        }
        public async Task PermissionGroupDelete(DeleteModelInfo objDeleteModelInfo)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@PermissionID",objDeleteModelInfo.DeletedID),
                new SQLParam("@DeletedOn",objDeleteModelInfo.DeletedOn),
                new SQLParam("@DeletedBy",objDeleteModelInfo.DeletedBy),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppPermissionGroup_Delete]", param);
        }
        public async Task<IList<PermissionGroupInfo>> PermissionGroupList(FilterInfo objFilter)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@Search",objFilter.Search),
                new SQLParam("@Row",objFilter.Row),
                new SQLParam("@Fetch",objFilter.Fetch),
            };
            return await new SQLGetListAsync().ExecuteAsListAsync<PermissionGroupInfo>("[dbo].[usp_PermissionGroup_List]", param);
        }
        public async Task<IList<RoleManageModel>> ShowPermission(int RoleID)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@RoleID",RoleID),
            };
            SQLGetListAsync SQLH = new SQLGetListAsync();
            IList<RoleManageModel> lstdata = await SQLH.ExecuteAsListAsync<RoleManageModel>("[dbo].[usp_ShowPermission]", param);
            return lstdata;
        }
        public async Task SavePermission(RoleManageModel[] RoleManageArray, Guid UserID, DateTime dateTime)
        {
            string procudername = "usp_TY_SaveRoleInAcl";
            var data = PermissionDataTable(RoleManageArray, UserID, dateTime);
            SQLExecuteNonQueryAsync SQLH = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@listaclkeyidforrole",data),
            };
            await SQLH.ExecuteAsTableAsync(procudername, param, true);
        }
        private List<SqlDataRecord> PermissionDataTable(RoleManageModel[] RoleManageArray, Guid UserID, DateTime dateTime)
        {
            List<SqlDataRecord> datatable = new List<SqlDataRecord>();
            SqlMetaData[] sqlMetaData = new SqlMetaData[6];
            sqlMetaData[0] = new SqlMetaData("RoleACLID", SqlDbType.BigInt);
            sqlMetaData[1] = new SqlMetaData("AclkeyID", SqlDbType.Int);
            sqlMetaData[2] = new SqlMetaData("RoleID", SqlDbType.Int);
            sqlMetaData[3] = new SqlMetaData("Type", SqlDbType.Bit);
            sqlMetaData[4] = new SqlMetaData("AddedBy", SqlDbType.UniqueIdentifier);
            sqlMetaData[5] = new SqlMetaData("AddedOn", SqlDbType.DateTime);
            SqlDataRecord row = new SqlDataRecord(sqlMetaData);
            var dates = dateTime;
            for (int i = 0; i < RoleManageArray.Length; i++)
            {
                row.SetValues(new object[] {
                        RoleManageArray[i].RoleACLID,
                        RoleManageArray[i].ACLKeyID,
                        RoleManageArray[i].RoleID,
                        RoleManageArray[i].Type,
                        UserID,
                        dates
                    });
                datatable.Add(row);
                row = new SqlDataRecord(sqlMetaData);
            }
            return datatable;
        }
      
        //public async Task<IList<AppCredentialsInfo>> GetAllAppCredentialsList()
        //{
        //    IList<AppCredentialsInfo> lstAppCredentials = await new SQLGetListAsync()
        //        .ExecuteAsListAsync<AppCredentialsInfo>("[dbo].[usp_AppCredentials_List]");
        //    return lstAppCredentials;
        //}
    }
}
