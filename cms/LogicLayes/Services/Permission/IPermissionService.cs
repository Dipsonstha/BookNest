using DapperCrud.Data;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.Permission
{
    public interface IPermissionService
    {
        public CrudService<AppController> AppControllerCrudService { get; set; } 
        public CrudService<AppControllerUrl> AppControllerUrlCrudService { get; set; }
        //Task ListRolePermissionsUpdate(RolePermissionViewModel rolePermissions);
        Task<List<RolePermission>> ListAllRolePermissions();
        Task UpdateInsertAppControllerUrl(AppControllerUrl objAppControllerUrl);
        Task<List<RolePermission>> ListRolePermissions(int RoleId);
    }
}
