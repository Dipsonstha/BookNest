using LogicLayes.Services.Email;
using Microsoft.AspNetCore.Hosting;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMSEngineV2.Repos
{
    public interface ICheckPermission
    {
        IEmailServices EmailServices { get; }
        string Returnurl();
        IWebHostEnvironment GetHostEnvironment();
        T GetMemoryCache<T>(string cachename);
        void RemoveMemoryCache(string cachename);
        void RemovePermission();
        void SetCache(string cachename, object lstobject);
        public Task<List<RolePermission>> GetPermissionListAsync();
        public Task<bool> HasPermission(string permissionName, AfterUserLogin userData);
        void SetSessionString(string session, string val);
        string GetSession(string session);
        void RemoveSession(string session);
        Task<List<ClientMenuInfo>> WebsiteMenu();
    }
}
