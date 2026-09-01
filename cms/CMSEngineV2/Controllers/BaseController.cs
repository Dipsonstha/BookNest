using CommonServices.DataHandling;
using CMSEngineV2.Repos;
using CMSEngineV2.Supports;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using ModelEntities.AppPageSeoEntities;
using ModelEntities.CommonEntities;
using ModelEntities.MenuEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ModelInfos.CommonModelInfos;
using CommonServices.AppSettings;

namespace CMSEngineV2.Controllers
{
    public class BaseController : Controller
    {
        public readonly string MenuCacheName = "menucache";
        public readonly string ClientMenuCacheName = "clientmenucache";
        public readonly string Siteinfo = "Siteinfo";
        public readonly ICheckPermission checkPermission;
        public BaseController(ICheckPermission checkPermission)
        {
            this.checkPermission = checkPermission;
        }
        [NonAction]
        internal string GetDomain()
        {
            var httpcontext = HttpContext.Request;
            string domain = (httpcontext.Scheme + "://" + httpcontext.Host).ToString();
            return domain;
        }
        [NonAction]
        public void MetaTage(AppPageSeoInfo appPageSeoInfo)
        {
            ViewBag.Meta = appPageSeoInfo;
            ViewBag.Domain = GetDomain();
        }
        [NonAction]
        internal async Task SaveImagesAsync(string files)
        {
            var profile = GetUserData();
            Guid userid = profile?.UserID ?? Guid.Empty;
            await new AppFileUploaderController().UploadFiles(files, userid);
        }
        public void GetMetaData(string title, string description, string keyword, string seoimage, string pageurl)
        {
            MetadataInfo metadataInfo = new MetadataInfo()
            {
                Title = title,
                Description = description,
                Keyword = keyword.Replace(" ", ","),
                SeoImage = seoimage,
                PageUrl = pageurl
            };
            ViewBag.MetaData = metadataInfo;
        }
        public Captach GetCaptach()
        {
            GetAppSetting appSettingData = new GetAppSetting();
            var captach = appSettingData.GetCaptach();
            ViewData["captachSite"] = captach.SiteKey;
            return captach;
        }

        [NonAction]
        internal async Task GetMenuListAsync(string currenturl)
        {
            IList<ParentMenuManagement> lstmenu = new List<ParentMenuManagement>();
            lstmenu = checkPermission.GetMemoryCache<List<ParentMenuManagement>>(MenuCacheName);
            if (lstmenu == null || lstmenu.Count == 0)
            {
                lstmenu = await new BMenuController().GetAllMenu();
                checkPermission.SetCache(MenuCacheName, lstmenu);
            }
            lstmenu = await GetAllPermissionUrl(lstmenu.ToList());
            var user = GetUserData();
            if (user != null)
            {
                ViewBag.MenuList = new MenuManage(checkPermission).GetMenuSummary(lstmenu.ToList(), currenturl, GetUserData());
            }
        }
        [NonAction]
        protected void SetMessage(string msg, bool issucess, bool persist = true)
        {
            ViewBag.Message = msg;
            ViewBag.MC = issucess ? "alert-success toast-success" : "alert-danger toast-error";
            if (persist)
            {
                TempData["Message"] = msg;
                TempData["MC"] = ViewBag.MC;
                TempData["msgtitle"] = issucess ? "Success" : "Error";
            }
        }
        [NonAction]
        public async Task SetClaim(AfterUserLogin afterUserLogin)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name,afterUserLogin.FullName),
                new Claim("BranchGUID",afterUserLogin.BranchGUID.ToString()),
                new Claim("EmailID",afterUserLogin.EmailID.ToString()),
                new Claim("RoleID",afterUserLogin.RoleID.ToString()),
                new Claim("IsSystemRole",afterUserLogin.IsSystemRole.ToString()),
                new Claim("UserID",afterUserLogin.UserID.ToString()),
                new Claim("PasswordFormat",afterUserLogin.PasswordFormat.ToString()),
                new Claim("PasswordSalt",afterUserLogin.PasswordSalt),
                new Claim("SmallPhoto",afterUserLogin.SmallPhoto),
                new Claim("MediumPhoto",afterUserLogin.MediumPhoto),
                new Claim("RoleName",afterUserLogin.RoleName),
                new Claim("ConnectionID",afterUserLogin.ConnectionID.ToString()),
                new Claim("AccessLevel",afterUserLogin.AccessLevel.ToString()),
                new Claim("CompanyGUID",afterUserLogin.CompanyGUID.ToString()),
                new Claim("CompanyID",afterUserLogin.CompanyID.ToString()),
            };
            var userIdentity = new ClaimsIdentity(claims, "User Identity");
            var userPrincipal = new ClaimsPrincipal(new[] { userIdentity });
            await HttpContext.SignInAsync(userPrincipal);
        }

        [NonAction]
        protected void SetMessagePop(string msg, bool issucess, bool persist = true)
        {
            ViewBag.MessagePop = msg;
            ViewBag.MCPop = issucess ? "alert-success" : "alert-danger";
            if (persist)
            {
                TempData["MessagePop"] = msg;
                TempData["MCPop"] = ViewBag.MCPop;
            }
        }
        [NonAction]
        public AfterUserLogin GetUserData()
        {
            if (string.IsNullOrEmpty(User.Identity.Name))
            {
                return null;
            }
            AfterUserLogin objAfterUserLogin = new AfterUserLogin();
            try
            {
                objAfterUserLogin = new AfterUserLogin()
                {
                    FullName = User.Identity.Name,
                    UserID = Guid.Parse(User.Claims.FirstOrDefault(c => c.Type == "UserID").Value),
                    CompanyGUID = Guid.Parse(User.Claims.FirstOrDefault(c => c.Type == "CompanyGUID").Value),
                    BranchGUID = Guid.Parse(User.Claims.FirstOrDefault(c => c.Type == "BranchGUID").Value),
                    CompanyID = int.Parse(User.Claims.FirstOrDefault(c => c.Type == "CompanyID").Value),
                    RoleID = int.Parse(User.Claims.FirstOrDefault(c => c.Type == "RoleID").Value),
                    AccessLevel = int.Parse(User.Claims.FirstOrDefault(c => c.Type == "AccessLevel").Value),
                    IsSystemRole = bool.Parse(User.Claims.FirstOrDefault(c => c.Type == "IsSystemRole").Value),
                    PasswordFormat = int.Parse(User.Claims.FirstOrDefault(c => c.Type == "PasswordFormat").Value),
                    PasswordSalt = User.Claims.FirstOrDefault(c => c.Type == "PasswordSalt").Value,
                    SmallPhoto = User.Claims.FirstOrDefault(c => c.Type == "SmallPhoto").Value,
                    MediumPhoto = User.Claims.FirstOrDefault(c => c.Type == "MediumPhoto").Value,
                    RoleName = User.Claims.FirstOrDefault(c => c.Type == "RoleName").Value,
                    ConnectionID = Guid.Parse(User.Claims.FirstOrDefault(c => c.Type == "ConnectionID").Value),
                    EmailID = User.Claims.FirstOrDefault(c => c.Type == "EmailID").Value
                };

                ViewBag.Profile = objAfterUserLogin;
            }
            catch (Exception)
            {
                HttpContext.SignOutAsync();
                HttpContext.Session.Remove("UserInfo");
            }
            return objAfterUserLogin;
        }
        #region Menu
        [NonAction]
        public async Task<List<ParentMenuManagement>> GetAllPermissionUrl(List<ParentMenuManagement> lstMenu)
        {
            var user = GetUserData();
            if (user == null)
            {
                return null;
            }

            string[] lsturl = new string[] { "javascript:void(0)", "javascript:void(0);", "#" };
            List<ParentMenuManagement> lst = new List<ParentMenuManagement>();
            if (user.IsSystemRole)
            {
                return lstMenu;
            }
            foreach (var item in lstMenu)
            {
                if (!lsturl.Contains(item.MenuUrl))
                {
                    if (await checkPermission.HasPermission(item.MenuUrl, user))
                    {
                        lst.Add(item);
                    }
                }
                else
                {
                    lst.Add(item);
                }

            }
            return lst;
        }
        #endregion
        [NonAction]
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var objUserDetailsAndTokenInfo = GetUserData();
            if (objUserDetailsAndTokenInfo != null)
            {
                if (!await checkPermission.HasPermission(context.HttpContext.Request.Path, objUserDetailsAndTokenInfo))
                {
                    context.Result = new RedirectToRouteResult(new RouteValueDictionary(new
                    {
                        controller = "Apps",
                        action = "Unauthorize"
                    }));
                    return;
                }
            }
            else
            {
                await HttpContext.SignOutAsync();
            }
            if (TempData.ContainsKey("Message"))
            {
                ViewBag.Message = TempData["Message"];
                ViewBag.MC = TempData["MC"];
                ViewBag.MSGTitle = TempData["msgtitle"];
            }
            if (TempData.ContainsKey("MessagePop"))
            {
                ViewBag.MessagePop = TempData["MessagePop"];
                ViewBag.MCPop = TempData["MCPop"];
            }
            await GetMenuListAsync(context.HttpContext.Request.Path.ToString().ToLower());
            ViewBag.CurrentURl = context.HttpContext.Request.Path;
            await GetCompanyDetails();
            GetCaptach();
            await next();
        }
        [NonAction]
        internal async Task<SiteInfo> GetCompanyDetails()
        {
            string settingname = "site info";
            SiteInfo objSiteInfo = checkPermission.GetMemoryCache<SiteInfo>(Siteinfo);
            if (objSiteInfo == null)
            {
                AppSettingInfo objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsByName(settingname);
                objSiteInfo = await new AppJson().Deserialize<SiteInfo>(objAppSettingInfo.Settings);
                checkPermission.SetCache(Siteinfo, objSiteInfo);
            }
            ViewBag.SiteInfo = objSiteInfo;
            return objSiteInfo;
        }
        [NonAction]
        internal async Task<SMTPAuthProvider> GetSMTPAuthProvider()
        {
            AppJson objAppJson = new AppJson();
            SMTPAuthProvider objSMTPAuthProvider = new SMTPAuthProvider();
            var objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            foreach (var item in objAppSettingInfo)
            {
                if (item.SettingName.ToLower() == "smtp")
                {
                    Smtp objSmtp = await objAppJson.Deserialize<Smtp>(item.Settings);
                    objSMTPAuthProvider.SMTPServerAddress = objSmtp.SmtpServerAddress;
                    objSMTPAuthProvider.SMTPPort = int.Parse(objSmtp.SmtpPort);
                    objSMTPAuthProvider.SMTPUsesSSL = true;
                    objSMTPAuthProvider.SMTPPassword = objSmtp.Password;
                    objSMTPAuthProvider.SMTPUserName = objSmtp.Email;
                    objSMTPAuthProvider.CCEmail = objSmtp.CCEmail;
                    objSMTPAuthProvider.CCName = objSmtp.CCName;
                    objSMTPAuthProvider.Name = objSmtp.Name;
                }
            }
            return objSMTPAuthProvider;
        }
    }
}
