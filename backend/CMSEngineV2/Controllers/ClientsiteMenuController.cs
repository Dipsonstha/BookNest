using CMSEngineV2.Repos;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ModelEntities.BannerInfos;
using ModelEntities.CommonEntities;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class ClientsiteMenuController : BaseController
    {
        private readonly ICheckPermission checkPermission;
        public ClientsiteMenuController(ICheckPermission checkPermission) : base(checkPermission)
        {
            this.checkPermission = checkPermission;
        }
        #region Client Menu
        [NonAction]
        private static List<SelectListItem> ListingData(IList<ClientMenuInfo> listMenu)
        {
            string text = string.Empty;
            List<SelectListItem> listOptions = new List<SelectListItem>();
            listMenu = listMenu.Where(x => x.MenuType != 4 || x.MenuType!=6).ToList();
            for (int i = 0; i < listMenu.Count; i++)
            {
                listOptions.Add(new SelectListItem()
                {
                    Value = listMenu[i].MenuGUID.ToString(),
                    Text = listMenu[i].MenuName
                });
            }
            return listOptions;
        }
        [NonAction]
        public async Task GetWebsiteMenuList()
        {
            IList<ClientMenuInfo> listParentMenu = await new AppClientSiteMenuController().GetParentWebsiteMenu();
            List<SelectListItem> listOptions = ListingData(listParentMenu.OrderBy(x => x.MenuName).ToList());
            ViewBag.MenuName = listOptions;
            ViewBag.MenuNameOnlyParent = ListingData(
                listParentMenu
                .Where(x => x.MenuType!=4 && x.MenuType!=6)
                .OrderBy(x => x.MenuName)
                .ToList()
                );
        }
        [HttpGet]
        public async Task<IActionResult> AddClientsiteMenu()
        {
            //await SetLanguageAsync<MenuLanguageinfo>("AddMenu");
            IList<ClientMenuInfo> listMenu = await new AppClientSiteMenuController().GetWebsiteMenuList();
            await GetWebsiteMenuList();
            return View(listMenu);

        }
        [HttpPost]
        public async Task<IActionResult> AddClientsiteMenu([FromForm] ClientMenuInfo objClientMenuInfo)
        {
            if (!ModelState.IsValid)
            {
                SetMessage("unable to process", false);
            }
            await new AppClientSiteMenuController().AddsiteMenu(objClientMenuInfo);
            SetMessage("Client Menu Updated", true);
            if (objClientMenuInfo.MenuGUID == Guid.Empty)
            {
                SetMessage("Client Menu Added", true);
            }
            checkPermission.RemoveMemoryCache(ClientMenuCacheName);
            return RedirectToAction("AddClientsiteMenu", "ClientsiteMenu");
        }
        [HttpGet]
        public async Task<IActionResult> GetSiteMenuID(Guid MenuGUID)
        {
            ClientMenuInfo objClientMenuInfo = await new AppClientSiteMenuController().GetsiteMenuByGUID(MenuGUID);
            await GetWebsiteMenuList();
            return PartialView("_editclientsitemenu",objClientMenuInfo);
        }
        [HttpPost]
        public async Task<IActionResult> UpdatesiteMenuOrder([FromBody] ClientsiteMenuOrder objClientsiteMenuOrder)
        {
            if (objClientsiteMenuOrder.Update == 1)
            {
                ClientsiteMenuOrder newClientsiteMenuOrder = new ClientsiteMenuOrder();
                foreach (var orderid in objClientsiteMenuOrder.Position)
                {
                    newClientsiteMenuOrder.MenuGUID = orderid.MenuGUID;
                    newClientsiteMenuOrder.NewOrderID = orderid.NewOrderID;
                    await new AppClientSiteMenuController().ClientsiteMenuUpdateOrder(newClientsiteMenuOrder);

                    //return RedirectToAction("index", "admin");
                }
                SetMessage("Update Menu Order", true);
                checkPermission.RemoveMemoryCache(ClientMenuCacheName);
                return RedirectToAction("index", "admin");
            }
            return Ok(1);
        }
        [HttpPost]
        public async Task<IActionResult> UpdateChildsiteMenuOrder([FromBody] ClientsiteMenuOrder objClientsiteMenuOrder)
        {
            if (objClientsiteMenuOrder.Update == 1)
            {
                ClientsiteMenuOrder newClientsiteMenuOrder = new ClientsiteMenuOrder();
                foreach (var orderid in objClientsiteMenuOrder.Position)
                {
                    newClientsiteMenuOrder.MenuGUID = orderid.MenuGUID;
                    newClientsiteMenuOrder.NewOrderID = orderid.NewOrderID;
                    await new AppClientSiteMenuController().ClientSiteChildMenuUpdateOrder(newClientsiteMenuOrder);
                }
                checkPermission.RemoveMemoryCache(ClientMenuCacheName);
                SetMessage("Update Menu Order", true);
                return RedirectToAction("index", "admin");
            }
            return Ok(1);
        }
        [HttpGet]
        public IActionResult DeleteWebsiteParentMenu()
        {
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteWebsiteParentMenu([FromBody] DeleteModelInfo objDeleteModel)
        {
            if (objDeleteModel == null || objDeleteModel.DeletedGuidID == Guid.Empty)
            {
                return PartialView("_deleteunsuccess");
            }
            await new AppClientSiteMenuController().DeleteWebsiteParentMenu(objDeleteModel);
            checkPermission.RemoveMemoryCache(ClientMenuCacheName);
            return PartialView("_deleteSuccess");
        }
        #endregion
        public async Task<IActionResult> PageDetail(Guid MenuID)
        {
            List<SelectListItem> items = new List<SelectListItem>();
            AppClientSiteMenuController objAppClientSiteMenuController = new AppClientSiteMenuController();
            ClientPageSummary objClientPageSummary = await new AppClientSiteMenuController().SelectList(MenuID);
            List<SelectListItem> selectListItems = new List<SelectListItem>();
            IList<ClientMenuInfo> listMenu = await objAppClientSiteMenuController.GetWebsiteMenuList();
            foreach (var item in listMenu)
            {
                if (item.MenuType == 1)
                {
                    item.MenuName = item.MenuName + " (H)";
                }
                selectListItems.Add(new SelectListItem { Text = item.MenuName, Value = item.MenuGUID.ToString() });
            }
            selectListItems.Add(new SelectListItem
            {
                Text = "Select Menu",
                Value = Guid.Empty.ToString(),
                Selected = true
            });
            ViewBag.DropDownData = selectListItems;

            //ViewBag.DD = dropdown.MenuType();

            return View(objClientPageSummary);
        }
        #region Banner Management
        [HttpGet]
        public async Task<IActionResult> MakeBanner(Guid BannerID)
        {
            if (BannerID == Guid.Empty)
            {
                return View();
            }
            var objBannerMake = await new AppClientSiteMenuController().GetBannerByIDAsync(BannerID);
            return View(objBannerMake);
        }

        [HttpPost]
        public async Task<IActionResult> MakeBanner([FromBody] BannerMakeInfo objBannermake)
        {
            var profile = GetUserData();
            if (!ModelState.IsValid) { return View(objBannermake); }
            Guid CurrentGUID = objBannermake.BannerID;
            var outputvalue = await new AppClientSiteMenuController().InsertBannerContent(objBannermake, profile.UserID);
            if (outputvalue.OutValue == 1)
            {
                return Ok(0);
                //ModelState.AddModelError("Title", "Title is Already exists.");
                //return View(objBannermake);
            }
            if (objBannermake.BannerID != CurrentGUID)
            {
                SetMessage("Banner is ready", true);
                return Ok(1);
            }
            else
            {
                SetMessage("Banner is ready", true);
                return Ok(2);
            }
        }
        public IActionResult _banner([FromBody] BannerMakeInfo objBannermake)
        {
            //BannerMake bannermaker = objBannermake;  
            return PartialView("_banner", objBannermake);
        }
        [HttpGet]
        public async Task<IActionResult> BannerSection()
        {
            var bannermakelist = await new AppClientSiteMenuController().BannerContentList();
            return View(bannermakelist);
        }
        [HttpPost]
        public IActionResult BannerSection(HomePageSectionInfo objHomePageSectionInfo)
        {
            //AppBannerContent objAppBannerContent = new AppBannerContent();
            //var list = objAppBannerContent.BannerContentList();

            return View();
        }
        [HttpGet]
        public async Task<IActionResult> BannerList()
        {
            var bannermakelist = await new AppClientSiteMenuController().BannerContentList();
            return View(bannermakelist);
        }
        [HttpGet]
        public IActionResult DeleteBanner()
        {
            ViewBag.Title = "Delete Banner";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteBanner([FromBody] BannerMakeInfo objBannerMake)
        {
            ViewBag.Title = "Delete Banner";
            await new AppClientSiteMenuController().DeleteBanner(objBannerMake, GetUserData().UserID);
            SetMessage("Banner is Deleted successfully", true);
            return PartialView("_deleteSuccess");
        }
        //public IActionResult NewBannerSection([FromBody] HomePageSectionInfo ObjHomePageSectionInfo)
        //{
        //    var profile = GetUserData();
        //    if (!ModelState.IsValid) { return View(ObjHomePageSectionInfo); }
        //    new AppPagesController().AppSectionAdd(ObjHomePageSectionInfo, profile.UserID);
        //    return Ok(1);
        //}
        #endregion

    }
}
