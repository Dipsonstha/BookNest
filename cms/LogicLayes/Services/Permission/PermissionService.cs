using DapperCrud.Data;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;

namespace LogicLayes.Services.Permission
{
    public sealed class PermissionService : IPermissionService
    {
        public CrudService<AppController> AppControllerCrudService { get; set; } = new CrudService<AppController>();
        public CrudService<AppControllerUrl> AppControllerUrlCrudService { get; set; } = new CrudService<AppControllerUrl>();

        public async Task<List<RolePermission>> ListRolePermissions(int RoleId)
        {
            List<RolePermission> lst = new List<RolePermission>();
            var dbFactory = DbFactoryProvider.GetFactory();
            using (var db = (DbConnection)dbFactory.GetConnection())
            {
                await db.OpenAsync();
                var lstemnu = await db.QueryAsync<RolePermission>("[dbo].[usp_RolePermission_List]",
                    new { RoleId = RoleId },
                    commandType: CommandType.StoredProcedure);
                lst = lstemnu.ToList();
            }
            return lst;
        }
        public async Task<List<RolePermission>> ListAllRolePermissions()
        {
            List<RolePermission> rolePermissions= new List<RolePermission>();
            var dbFactory = DbFactoryProvider.GetFactory();
            using (var db = (DbConnection)dbFactory.GetConnection())
            {
                await db.OpenAsync();
                var lst= await db.QueryAsync<RolePermission>("[dbo].[usp_RolePermission_AllList]", commandType: CommandType.StoredProcedure);
                rolePermissions = lst.ToList();
            }
            return rolePermissions;
        }
        //public async Task ListRolePermissionsUpdate(RolePermissionViewModel rolePermissions)
        //{

        //    var dbFactory = DbFactoryProvider.GetFactory();
        //    using (var db = (DbConnection)dbFactory.GetConnection())
        //    {
        //        await db.OpenAsync();
        //        foreach (var item in rolePermissions.RolePermission)
        //        {
        //            await db.QueryAsync<RolePermission>("[dbo].[usp_RolePermission_InsertUpdate]",
        //                new
        //                {
        //                    AppControllerUrlId = item.AppControllerUrlId,
        //                    RoleId = rolePermissions.RolePermission[0].RoleId,
        //                    HavePermission = item.HavePermission
        //                },
        //                commandType: CommandType.StoredProcedure);
        //        }

        //    }
        //}

        public async Task UpdateInsertAppControllerUrl(AppControllerUrl objAppControllerUrl)
        {

            var dbFactory = DbFactoryProvider.GetFactory();
            using (var db = (DbConnection)dbFactory.GetConnection())
            {
                await db.OpenAsync();
                await db.QueryAsync<RolePermission>("[dbo].[usp_AppControllerUrl_InsertUpdate]",
                    new
                    {
                        ControllerId = objAppControllerUrl.ControllerId,
                        ActionUrl = objAppControllerUrl.ActionUrl,
                        RouteUrl = objAppControllerUrl.RouteUrl,
                        FriendlyUrl = objAppControllerUrl.FriendlyUrl
                    },
                    commandType: CommandType.StoredProcedure);
            }
        }

    }
}
