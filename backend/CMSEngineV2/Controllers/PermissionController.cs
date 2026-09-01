using CommonServices.DataHandling;
using CMSEngineV2.Repos;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using LogicLayes.Services.Permission;
using DapperCrud.Attribute;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;

namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class PermissionController : BaseController
    {

        private readonly IActionDescriptorCollectionProvider provider;
        private readonly ICheckPermission checkPermission;
        private readonly IPermissionService permissionService;
        public PermissionController(
            IActionDescriptorCollectionProvider provider,
            IPermissionService permissionService,
            ICheckPermission checkPermission) : base(checkPermission)
        {
            this.provider = provider;
            this.checkPermission = checkPermission;
            this.permissionService = permissionService;
        }
        public IActionResult ShowList()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> ListRoute(int RoleID)
        {
            CommonInfo objCommonInfo = new CommonInfo();
            objCommonInfo.RoleID = RoleID;
            RolePermissionViewModel objRolePermissionViewModel = new RolePermissionViewModel();
            objRolePermissionViewModel.ListRoleManageModel = await new BPermissionController().ShowPermission(RoleID);
            return PartialView("_listroute", objRolePermissionViewModel);

        }
        [HttpGet]
        public async Task<IActionResult> GivePermission(int RoleID)
        {
            SummaryPermission summaryPermission = await new BPermissionController().RolePermissionGroupList(RoleID);
            return View(summaryPermission);
        }
        [HttpGet]
        public async Task<IActionResult> UpdateGroup(int permissionid)
        {

            PermissionGroupInfo objPermissionGroupInfo = await new BPermissionController().GetPermissionInfoByID(permissionid);


            return View(objPermissionGroupInfo);
        }
        [HttpPost]
        public async Task<IActionResult> UpdateGroup(PermissionGroupInfo objPermissionGroupInfo)
        {
            if (!ModelState.IsValid)
            {
                SetMessage("Permission Name is required.", false);
                return RedirectToAction("UpdateGroup");
            }
            var profile = GetUserData();
            await new BPermissionController().PermissionGroupUpdate(objPermissionGroupInfo, profile.UserID);
            checkPermission.RemovePermission();
            SetMessage("Permission group update", true);
            return RedirectToAction("grouplist");

        }
        [HttpGet]
        public async Task<IActionResult> GroupList(SummaryPermissionGroup objSummaryPermissionGroup)
        {
            objSummaryPermissionGroup = await new BPermissionController().PermissionGroupList(objSummaryPermissionGroup.Filter);
            return View(objSummaryPermissionGroup);
        }
        [HttpPost]
        public async Task<IActionResult> SavePermisson(RoleManageModel[] RoleManageArray)
        {
            var profile = GetUserData();
            await new BPermissionController().SavePermission(RoleManageArray, profile.UserID);
            checkPermission.RemovePermission();
            return RedirectToAction("givepermission");
        }
        [HttpGet]
        public async Task<IActionResult> DeletePermission()
        {
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeletePermission([FromBody] DeleteModelInfo objDeleteModel)
        {
            if (objDeleteModel == null || objDeleteModel.DeletedID == 0)
            {
                return PartialView("_deleteunsuccess");
            }
            var profile = GetUserData();
            await new BPermissionController().PermissionGroupDelete(objDeleteModel, profile.UserID);
            checkPermission.RemovePermission();
            return PartialView("_deleteSuccess");

        }

        //[HttpPost]
        //public async Task<IActionResult> UpdatePermissionPage(RolePermissionViewModel rolePermissions)
        //{
        //    await permissionService.ListRolePermissionsUpdate(rolePermissions);
        //    return RedirectToAction("PermissionPage", new { id = rolePermissions.RolePermission[0].RoleId });
        //}
        [HttpGet]
        //[FriendlyName("Permission Page")]
        public async Task<IActionResult> PermissionPage(int id)
        {
            var lstRolePermission = new List<RolePermission>();
            if (id != 0)
            {
                lstRolePermission = await permissionService.ListRolePermissions(id);
            }
            else
            {
                lstRolePermission = await permissionService.ListAllRolePermissions();
            }
            return View(lstRolePermission);
        }
        
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Index(bool yes)
        {
            var routes = provider.ActionDescriptors.Items.
                Where(p => p.DisplayName.Contains("CMSEngineV2.Controllers")).Select(x => new
                {
                    Action = x.RouteValues["Action"],
                    Controller = x.RouteValues["Controller"]
                }).ToList();
            string con = string.Empty;
            ViewBag.Clear = 1;
            var profile = GetUserData();
            RoleManageModel objRoleManageModel = new RoleManageModel();
            List<string> list = new List<string>();
            AppJson objAppJson = new AppJson();
            string json = objAppJson.Serialize(routes);
            List<ControllerActionInfo> lstControllerActions = await objAppJson.Deserialize<List<ControllerActionInfo>>(json);
            await new BPermissionController().ActionNameSave(lstControllerActions, profile.UserID);

            SetMessage("Routes are Updated", true);
            return View();

        }

        //[HttpGet]
        ////[FriendlyName("Do Not Touch it")]
        //public async Task<IActionResult> PageMonitor()
        //{
        //    //z => z.AttributeRouteInfo != null if you need Route value
        //    var routes = provider.ActionDescriptors.Items.
        //        Where(p => p.DisplayName.Contains("CMSEngineV2.Controllers")).Select(x =>
        //        {
        //            var cc = ((Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor)x).MethodInfo.GetCustomAttribute<FriendlyNameAttribute>();
        //            string fn = cc == null ? "" : cc.Template;
        //            return new
        //            {
        //                FriendlyName = fn,
        //                RouteUrl = x.AttributeRouteInfo,
        //                Action = x.RouteValues["Action"],
        //                Controller = x.RouteValues["Controller"]
        //            };
        //        }).ToList();
        //    List<AppController> lstAppCountroller = new List<AppController>();
        //    string[] listcont = new string[] { "Account", "Home", "Apps", "BaseController" };
        //    foreach (var item in routes.GroupBy(x => x.Controller))
        //    {
        //        AppController controller = await permissionService.AppControllerCrudService.GetAsync("Where Name=@name", new { name = item.Key });
        //        if (!listcont.Contains(item.Key))
        //        {
        //            if (controller == null)
        //            {
        //                controller = new AppController()
        //                {
        //                    Name = item.Key,
        //                };

        //                controller.Id = await permissionService.AppControllerCrudService.InsertAsync<int>(controller);
        //            }
        //            lstAppCountroller.Add(controller);
        //        }

        //    }
        //    string[] igonerroute = new string[] { "RedirectToAnother", "GetCompanyId", "GetBranchId" };
        //    foreach (var item in lstAppCountroller)
        //    {
        //        foreach (var r in routes.Where(x => x.Controller == item.Name))
        //        {
        //            if (!igonerroute.Contains(r.Action))
        //            {
        //                AppControllerUrl objAppControllerUrl = new()
        //                {
        //                    ControllerId = item.Id,
        //                    ActionUrl = $"/{r.Controller}/{r.Action}",

        //                };
        //                if (r.FriendlyName != null)
        //                {
        //                    objAppControllerUrl.FriendlyUrl = $"{r.FriendlyName}";
        //                }
        //                if (r.RouteUrl != null)
        //                {
        //                    objAppControllerUrl.RouteUrl = $"/{r.RouteUrl.Template}";
        //                    if (objAppControllerUrl.RouteUrl.Contains("{"))
        //                    {
        //                        objAppControllerUrl.RouteUrl = objAppControllerUrl.RouteUrl.Split("{")[0];
        //                    }
        //                }

        //                AppControllerUrl urlname = await permissionService.AppControllerUrlCrudService.GetAsync("Where ActionUrl=@name", new { name = objAppControllerUrl.ActionUrl });
        //                //if (!r.RouteUrl.Template.Contains(" "))
        //                //{
        //                if (urlname == null)
        //                {
        //                    await permissionService.UpdateInsertAppControllerUrl(objAppControllerUrl);

        //                }
        //                //}
        //            }
        //        }
        //    }
        //    return Ok(routes);
        //}

    }
}
