using CommonServices.DataHandling;
using LogicLayes.BusinessController;
using LogicLayes.Services.Email;
using LogicLayes.Services.Permission;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using ModelEntities.CommonEntities;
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
    internal class CheckPermission : ICheckPermission
    {
        private readonly IMemoryCache memoryCache;
        private string cachename = "permissionlst";
        private readonly IWebHostEnvironment environment;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly IEmailServices emailServices;
        private readonly IPermissionService permissionService;
        public CheckPermission(IMemoryCache memoryCache, IWebHostEnvironment environment,
            IEmailServices emailServices,
            IPermissionService permissionService,
            IHttpContextAccessor httpContextAccessor)
        {
            this.memoryCache = memoryCache;
            this.environment = environment;
            this.httpContextAccessor = httpContextAccessor;
            this.emailServices = emailServices;
            this.permissionService = permissionService;
        }
        public IEmailServices EmailServices
        {
            get
            {
                return emailServices;
            }
        }
        public IWebHostEnvironment GetHostEnvironment()
        {
            return environment;
        }
        public void SetCache(string cachename, object lstobject)
        {
            MemoryCacheEntryOptions cacheOption = new MemoryCacheEntryOptions()
            {
                AbsoluteExpirationRelativeToNow = (DateTime.Now.AddDays(1) - DateTime.Now)
            };
            memoryCache.Set(cachename, lstobject, cacheOption);
        }
        public void SetSessionString(string session, string val)
        {
            httpContextAccessor.HttpContext.Session.SetString(session, val);
        }
        public string GetSession(string session)
        {
            string val = httpContextAccessor.HttpContext.Session.GetString(session);
            return val;
        }
        public void RemoveSession(string session)
        {
            httpContextAccessor.HttpContext.Session.Remove(session);
        }
        public string Returnurl()
        {
            return httpContextAccessor.HttpContext.Request.Headers["Referer"].ToString();
        }
        public void RemoveMemoryCache(string cachename)
        {
            memoryCache.Remove(cachename);
        }
        public void RemovePermission()
        {
            memoryCache.Remove(cachename);
        }
        public T GetMemoryCache<T>(string cachename)
        {
            if (memoryCache.Get(cachename) != null)
            {
                T obj = (T)memoryCache.Get(cachename);
                if (obj == null)
                {
                    return default(T);
                }
                return obj;
            }

            return default(T);
        }
        internal List<RolePermission> GetCache(string cachename)
        {
            List<RolePermission> lst = new List<RolePermission>();
            if (memoryCache.Get(cachename) != null)
            {
                lst = (List<RolePermission>)memoryCache.Get(cachename);
            }
            return lst;
        }
        public async Task<List<ClientMenuInfo>> WebsiteMenu()
        {
            List<ClientMenuInfo> lst = GetMemoryCache<List<ClientMenuInfo>>(StaticKeys.ClientMenuCacheName);
            if (lst == null || lst.Count == 0)
            {
                var lsts = await new AppClientSiteMenuController().GetWebsiteMenuList();
                SetCache(StaticKeys.ClientMenuCacheName, lsts);
                lst = lsts.ToList();
            }
            return lst;
        }

        public async Task<List<RolePermission>> GetPermissionListAsync()
        {

            List<RolePermission> lstPermission = new List<RolePermission>();
            lstPermission = GetCache(cachename);
            if (lstPermission.Count == 0)
            {
                IList<RolePermission> IlstPermission = await permissionService.ListAllRolePermissions();
                if (IlstPermission != null && IlstPermission.Count != 0)
                {
                    SetCache(cachename, IlstPermission);
                }
                lstPermission = IlstPermission.ToList();
            }
            return lstPermission;
        }
        public async Task<bool> HasPermission(string permissionName, AfterUserLogin userData)
        {
            permissionName = permissionName.ToLower();
            if (permissionName == "/" || permissionName == "/account/login" || permissionName == "/account/logout" || permissionName == "/home/index")
            {
                return true;
            }
            string[] controllername = StringManuplation.GetArray(permissionName, "/");
            if (controllername.Count() > 1 && (controllername[0] == "home" || controllername[0] == "category" || controllername[0] == "product" || controllername[0] == "account" || controllername[0] == "admissions" || controllername[0] == "programs"))
            {
                return true;
            }
            if (userData == null) { return false; }
            int roleid = userData.RoleID;
            if (userData.IsSystemRole) { return true; }
            else
            {
                List<RolePermission> lstPermission = await permissionService.ListAllRolePermissions();
                foreach (var item in lstPermission)
                {
                    // var t = ListofPermission.PermissionList.ToList().Find(x => x.URl.ToLower() == permissionName.ToLower());
                    if (item.ActionUrl.ToLower() == permissionName.ToLower() && item.RoleId.Equals(roleid) && item.HavePermission)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

    }
}