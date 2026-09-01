using CommonServices.DataHandling;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ModelEntities.BannerInfos;
using ModelEntities.BlogEntities;
using ModelEntities.CommonEntities;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DapperCrud.Extension;
using System.IO;
using System.Text;
using CMSEngineV2.Repos;
using ServicesLayers.AppPageServices;
using ModelEntities.AppPageSeoEntities;
using ModelEntities.SystemManageModel;
using System.Security.Cryptography.X509Certificates;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class WebsitePageController : BaseController
    {
        private readonly ICheckPermission checkPermission;
        private readonly IAppPageService appPageService;
        public WebsitePageController(
            ICheckPermission checkPermission,
            IAppPageService appPageService) : base(checkPermission)
        {
            this.checkPermission = checkPermission;
            this.appPageService = appPageService;
        }
        #region Banner Management
        [HttpGet]
        public async Task<IActionResult> MakeBanner(Guid bannerGUID)
        {
            BannerMakeInfo objBannerMakeInfo = new();
            if (bannerGUID == Guid.Empty)
            {
                return View(objBannerMakeInfo);
            }
            objBannerMakeInfo = await new AppClientSiteMenuController().GetBannerByIDAsync(bannerGUID);
            return View(objBannerMakeInfo);
        }
        [HttpGet]
        public async Task<IActionResult> MakeBannerForOther(Guid LinkGUID, string bannername)
        {
            BannerMakeInfo objBannerMakeInfo = new();
            if (LinkGUID == Guid.Empty)
            {
                return View(objBannerMakeInfo);
            }
            objBannerMakeInfo = await new AppClientSiteMenuController().GetBannerByIDAsync(LinkGUID);

            if (objBannerMakeInfo == null || objBannerMakeInfo.LinkGUID == Guid.Empty)
            {
                objBannerMakeInfo = new BannerMakeInfo()
                {
                    LinkGUID = LinkGUID
                };
            }
            if (string.IsNullOrEmpty(objBannerMakeInfo.BannerName))
            {
                objBannerMakeInfo.BannerName = bannername;
            }
            return View("MakeBanner", objBannerMakeInfo);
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
        public async Task<IActionResult> DeleteBanner([FromBody] DeleteModelInfo deleteModelInfo)
        {
            ViewBag.Title = "Delete Banner";
            BannerMakeInfo objBannerMake = new BannerMakeInfo();
            objBannerMake.BannerID = deleteModelInfo.DeletedGuidID;
            await new AppClientSiteMenuController().DeleteBanner(objBannerMake, GetUserData().UserID);
            SetMessage("Banner is Deleted successfully", true);
            return PartialView("_deleteSuccess");
        }
        [HttpPost]
        public async Task<IActionResult> NewBannerSection([FromBody] HomePageSectionInfo ObjHomePageSectionInfo)
        {
            var profile = GetUserData();
            if (!ModelState.IsValid) { return View(ObjHomePageSectionInfo); }
            await new AppClientSiteMenuController().AppSectionAdd(ObjHomePageSectionInfo, profile.UserID);
            return Ok(1);
        }
        #endregion
        #region Section
        // Superseded by CmsBuilderController/PageRenderService (see LogicLayes/Rendering,
        // LogicLayes/ContentSources). Do not extend - kept only for any pages still
        // referencing it; PageMaker's static-file publish path is a dead end.
        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpGet]
        public async Task<IActionResult> Sectionlist(SummaryWebsiteSection objSummaryWebsiteSection)
        {
            objSummaryWebsiteSection = await new AppClientSiteMenuController().GetSectionList(objSummaryWebsiteSection);
            return View(objSummaryWebsiteSection);
        }
        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpGet]
        public async Task<IActionResult> AddSection(Guid SectionGUID)
        {
            HomePageSectionInfo objWebsiteSectionInfo = await new AppClientSiteMenuController().SectionGetByGUID(SectionGUID);
            return View(objWebsiteSectionInfo);
        }
        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpPost]
        public async Task<IActionResult> AddSection([FromForm] HomePageSectionInfo objWebsiteSectionInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(objWebsiteSectionInfo);
            }
            var profile = GetUserData();
            await new AppClientSiteMenuController().AppSectionAdd(objWebsiteSectionInfo, profile.UserID);
            if (objWebsiteSectionInfo.SectionGUID == Guid.Empty)
            {
                SetMessage("Added section successFull", true);
            }
            else
            {
                SetMessage("Update section successFull", true);
            }
            return RedirectToAction("Sectionlist");
        }
        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpGet]
        public async Task<IActionResult> Copysection(Guid SectionGUID)
        {
            var profile = GetUserData();
            HomePageSectionInfo objWebsiteSectionInfo = await new AppClientSiteMenuController().SectionGetByGUID(SectionGUID);
            objWebsiteSectionInfo.SectionGUID = Guid.Empty;
            objWebsiteSectionInfo.SectionName += " COPY";
            await new AppClientSiteMenuController().AppSectionAdd(objWebsiteSectionInfo, profile.UserID);
            SetMessage("Secion Dublicate Successfull", true);
            return RedirectToAction("Sectionlist");
        }


        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpGet]
        public async Task<IActionResult> PageDetail(Guid MenuID)
        {
            ClientPageSummary objClientPageSummary = await new AppClientSiteMenuController().SelectPageList(MenuID);

            List<SelectListItem> selectListItems = new List<SelectListItem>();
            IList<ClientMenuInfo> listMenu = await new AppClientSiteMenuController().GetWebsiteMenuList();

            string text = string.Empty;
            foreach (var item in listMenu)
            {
                if (item.MenuType == 1)
                {
                    text = item.MenuName + " (H)";
                }
                else
                {
                    text = item.MenuName;
                }
                selectListItems.Add(new SelectListItem { Text = text, Value = item.MenuGUID.ToString() });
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





        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpPost]
        public async Task<IActionResult> PageDetail([FromBody] HomePageSectionList homePageSection)
        {
            await new AppClientSiteMenuController().InsertUpdateWebsite(homePageSection);
            await PageMaker(homePageSection);

            return Ok(1);
        }
        // Writes a static .cshtml file to Views/Home/ at request time - a dead end nothing
        // serves, since HomeController no longer hosts a generic frontend. Superseded by
        // LogicLayes.Rendering.PageRenderService, which renders CmsPage/CmsSection at
        // request time with no filesystem writes. Do not extend.
        [Obsolete("Superseded by LogicLayes.Rendering.PageRenderService - do not extend.")]
        [NonAction]
        private async Task<bool> PageMaker(HomePageSectionList homePageSection)
        {

            IList<ClientMenuInfo> listMenu = await new AppClientSiteMenuController().GetWebsiteMenuList();
            string url = listMenu.Where(x => x.MenuGUID == homePageSection.MenuID).FirstOrDefault().MenuName.Replace(" ", "-");
            string filename = Path.GetFileName(url + ".cshtml");

            if (System.IO.File.Exists(filename))
            {

            }

            StringBuilder objcontent = new StringBuilder();
            for (int i = 0; i < homePageSection.SectionName.Length; i++)
            {
                objcontent.AppendLine(homePageSection.Descriptions[i].ToString());
            }
            string rootdir = checkPermission.GetHostEnvironment().WebRootPath.Replace("wwwroot", string.Empty);
            StreamWriter sw = new StreamWriter($"{rootdir}/Views/Home/{filename}");
            sw.WriteLine(objcontent);
            await sw.FlushAsync();
            sw.Close();

            return true;
        }

        #endregion

        #region Blog
        [HttpGet]
        public async Task<IActionResult> BlogList(SummaryAppBlog objSummaryApp)
        {
            SummaryAppBlog objSummaryAppBlog = await new AppPageSeoController().AppBlogsGetListAsync(objSummaryApp.Filter);
            return View(objSummaryAppBlog);
        }
        [HttpGet]
        public async Task<IActionResult> MakeBlog(Guid blogid)
        {
            var objAppBlog = new AppBlogInfo();
            if (blogid == Guid.Empty)
            {
                return View(objAppBlog);
            }
            objAppBlog = await new AppPageSeoController().AppBlogsGetByIDAsync(blogid);
            return View(objAppBlog);
        }
        [HttpPost]
        public async Task<IActionResult> MakeBlog(AppBlogInfo ObjAppBlog)
        {
            var profile = GetUserData();
            if (!ModelState.IsValid) { return View(ObjAppBlog); }
            if (ObjAppBlog.BlogID == Guid.Empty && ObjAppBlog.PostedOn < DateTime.Now.AddDays(-1))
            {
                ObjAppBlog.PostedOn = DateTime.Now;
            }
            var files = Request.Form.Files;
            string[] filepath = new FileUploadController(checkPermission).Uploadimage("\\media\\blog", "blog", files);
            if (filepath.Length != 0) { ObjAppBlog.SeoImage = filepath[0]; }
            else if (filepath.Length == 0 && string.IsNullOrEmpty(ObjAppBlog.SeoImage))
            {
                ModelState.AddModelError("SeoImage", "Seo Image Is Required.");
                return View(ObjAppBlog);
            }
            SetMessage("Update SuccessFully.", true);
            if (ObjAppBlog.PageID != Guid.Empty)
            {
                SetMessage("Added SuccessFully.", true);
            }
            var list = await new AppPageSeoController().AppPagesBlogAddAsync(ObjAppBlog, profile.UserID);
            if (list.OutValue == 1)
            {
                ModelState.AddModelError("Title", "Title is Already exists.");
                return View(ObjAppBlog);
            }
            return RedirectToAction("BlogList");
        }
        [HttpGet]
        public IActionResult DeleteBlog()
        {
            ViewBag.Title = "Delete Blog";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteBlog([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to Delete Blog";
                return PartialView("_deleteunsuccess");
            }
            ViewBag.Title = "Delete Blog";
            await new AppPageSeoController().DeleteBlogAsync(deleteModelInfo, GetUserData().UserID);
            return PartialView("_deleteSuccess");
        }


        #endregion


        #region AppPages
        // Superseded by CmsBuilderController/CmsPageInfo (see LogicLayes/CmsBuilder,
        // ModelEntities/CmsBuilder). Do not extend.

        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpGet]
        public async Task<IActionResult> AddPage(Guid PageGUID)
        {
            AppPagesInfo appPagesInfo = new AppPagesInfo();
            if (PageGUID != Guid.Empty)
            {
                appPagesInfo = await appPageService.AppPagesInfoServices.GetAsync(PageGUID);
            }
            return View(appPagesInfo);
        }
        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpPost]
        public async Task<IActionResult> AddPage(AppPagesInfo appPagesInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(appPagesInfo);
            }
            appPagesInfo.AutoFill();
            var imagePath = Request.Form.Files.Where(x => x.Name == "seoimagepath").FirstOrDefault();
            if (imagePath != null)
            {
                string filepathImage = new FileUploadController(checkPermission).SingleUploadimage("\\media\\seoimagepath", "page", imagePath);
                appPagesInfo.SeoImage = filepathImage;
            }
            if (appPagesInfo.PageID == Guid.Empty)
            {
                await appPageService.AppPagesInfoServices.InsertGuidAsync(appPagesInfo);
                SetMessage("Page Added SuccessFully", true);
            }
            else
            {
                await appPageService.AppPagesInfoServices.UpdateAsync(appPagesInfo);
                SetMessage("Page updated SuccessFully", true);
            }
            return RedirectToAction("WebsitePageList");
        }

        [Obsolete("Superseded by CmsBuilderController - do not extend.")]
        [HttpGet]
        public async Task<IActionResult> WebsitePageList(PageSummary objPageSummary)
        {
            var list = await appPageService.AppPagesInfoServices.GetListPagedAsync(objPageSummary.Filter.Row, objPageSummary.Filter.Fetch - 1, "Where IsDeleted=@isDeleted", "Addedon desc", new { IsDeleted = false });
            objPageSummary.ListPage = list;
            return View(objPageSummary);
        }
        [HttpGet]
        public IActionResult Deletewebsitepage()
        {
            ViewBag.Title = "Delete Blog";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> Deletewebsitepage([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to Delete Page";
                return PartialView("_deleteunsuccess");

            }
            ViewBag.Title = "Delete Page";
            deleteModelInfo.AutoFill();
            await appPageService.AppPagesInfoServices.UpdateAsDeleted(deleteModelInfo.DeletedGuidID, deleteModelInfo.DeletedBy);
            SetMessage("Page deleted SuccessFully", true);
            return PartialView("_deleteSuccess");
        }

        #endregion

        #region Client
        [HttpGet]
        public async Task<IActionResult> AddOurClients(Guid clientsId)
        {
            OurClientsInfo ourClientsInfo = new OurClientsInfo();
            if (clientsId != Guid.Empty)
            {
                ourClientsInfo = await appPageService.OurClientsCrudService.GetAsync(clientsId);
            }
            return View(ourClientsInfo);
        }
        [HttpPost]
        public async Task<IActionResult> AddOurClients(OurClientsInfo ourClientsInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(ourClientsInfo);
            }
            ourClientsInfo.AutoFill();
            var imagePath = Request.Form.Files.Where(x => x.Name == "seoimagepath").FirstOrDefault();
            if (imagePath != null)
            {
                string filepathImage = new FileUploadController(checkPermission)
                    .SingleUploadimage("\\media\\ourclient", ourClientsInfo.CLientName, imagePath);
                ourClientsInfo.ClientImg = filepathImage;
            }
            if (ourClientsInfo.ClientsId == Guid.Empty)
            {
                SetMessage("Added successfully", true);
                await appPageService.OurClientsCrudService.InsertGuidAsync(ourClientsInfo);
            }
            else
            {
                SetMessage("Update successfully", true);
                await appPageService.OurClientsCrudService.UpdateAsync(ourClientsInfo);
            }

            return RedirectToAction("OurClientslist");
        }
        [HttpGet]
        public async Task<IActionResult> OurClientsList(SummaryOurClients summaryOurClients)
        {
            summaryOurClients.ListClients = await appPageService.OurClientsCrudService.GetListPagedAsync
                (summaryOurClients.Filter.DRow, summaryOurClients.Filter.DFetch,
                "Where IsDeleted=0 AND (@search is null OR  ClientName like @search)", "AddedOn",
                new { search = summaryOurClients.Filter.Search });
            return View(summaryOurClients);
        }
        [HttpGet]
        public IActionResult DeleteClient()
        {
            ViewBag.Title = "Delete Client";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteClient([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to delete Client";
                return PartialView("_deleteunsuccess");

            }
            ViewBag.Title = "Delete Client";
            deleteModelInfo.AutoFill();
            await appPageService.OurClientsCrudService.UpdateAsDeleted(deleteModelInfo.DeletedGuidID, deleteModelInfo.DeletedBy);
            SetMessage("Client deleted SuccessFully", true);
            return PartialView("_deleteSuccess");
        }

        #endregion


        #region AppMember
        [HttpGet]
        public async Task<IActionResult> AddMember(Guid appMemberID)
        {
            AppMembersInfo appMembersInfo = new AppMembersInfo();
            if (appMemberID != Guid.Empty)
            {
                appMembersInfo = await appPageService.AppMembersCrudService.GetAsync(appMemberID);
                if (!string.IsNullOrEmpty(appMembersInfo.SocialMedia))
                {
                    appMembersInfo.SocialMediaList = await new AppJson().Deserialize<Social>(appMembersInfo.SocialMedia);
                }
            }
            return View(appMembersInfo);
        }
        [HttpPost]
        public async Task<IActionResult> AddMember(AppMembersInfo objAppMembersInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(objAppMembersInfo);
            }
            var imagePath = Request.Form.Files.Where(x => x.Name == "seoimagepath").FirstOrDefault();
            if (imagePath != null)
            {
                string filepathImage = new FileUploadController(checkPermission)
                    .SingleUploadimage("\\media\\member", "member_photo", imagePath);
                objAppMembersInfo.Photo = filepathImage;
            }
            SetMessage("Member updated SuccessFully", true);
            await appPageService.AddUpdateMember(objAppMembersInfo);
            if (objAppMembersInfo.AppMemberID == Guid.Empty)
            {
                SetMessage("Member Added SuccessFully", true);
            }
            return RedirectToAction("memberlist");
        }

        [HttpGet]
        public async Task<IActionResult> MemberList(SummaryMember summaryMember)
        {
            summaryMember.ListAppMembers = await appPageService.AppMembersCrudService.GetListPagedAsync
                (summaryMember.Filter.DRow, summaryMember.Filter.DFetch,
                "Where IsDeleted=0 AND (@search is null OR  FullName like @search)", "AddedOn", new { search = "%" + summaryMember.Filter.Search + "%" });
            return View(summaryMember);
        }


        [HttpGet]
        public IActionResult DeleteMember()
        {
            ViewBag.Title = "Delete Member";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteMember([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to delete Member";
                return PartialView("_deleteunsuccess");

            }
            ViewBag.Title = "Delete Member";
            deleteModelInfo.AutoFill();
            await appPageService.AppMembersCrudService.UpdateAsDeleted(deleteModelInfo.DeletedGuidID, deleteModelInfo.DeletedBy);
            SetMessage("Member deleted SuccessFully", true);
            return PartialView("_deleteSuccess");
        }
        #endregion

        #region AppEvent
        [HttpGet]
        public async Task<IActionResult> AddEvent(Guid id)
        {
            AppEventInfo appEvent = new();
            if (id != Guid.Empty)
            {
                appEvent = await appPageService.AppEventInfoCrudService.GetAsync(id);
            }
            return View(appEvent);
        }
        [HttpPost]
        public async Task<IActionResult> AddEvent(AppEventInfo appEventInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(appEventInfo);
            }
            //var imagePath = Request.Form.Files.Where(x => x.Name == "seoimagepath").FirstOrDefault();
            //if (imagePath != null)
            //{
            //    string filepathImage = new FileUploadController(checkPermission)
            //        .SingleUploadimage("\\media\\event", "event_photo", imagePath);
            //    appEventInfo.Photo = filepathImage;
            //}
            SetMessage("Event updated SuccessFully", true);
            appEventInfo.AutoFill();
            if (appEventInfo.Id == Guid.Empty)
            {
                await appPageService.AppEventInfoCrudService.InsertGuidAsync(appEventInfo);
                SetMessage("Event Added SuccessFully", true);
            }
            else
            {
                await appPageService.AppEventInfoCrudService.UpdateAsync(appEventInfo);
            }
            return RedirectToAction("eventlist");
        }

        [HttpGet]
        public async Task<IActionResult> EventList(AppEventSummary summary)
        {
            summary.AppEvents = await appPageService.AppEventInfoCrudService.GetListPagedAsync
                (summary.Filter.DRow, summary.Filter.DFetch,
                "Where IsDeleted=0 AND (@search is null OR  eventName like @search)", "OrderNo", new { search = "%" + summary.Filter.Search + "%" });
            return View(summary);
        }


        [HttpGet]
        public IActionResult DeleteEvent()
        {
            ViewBag.Title = "Delete Event";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteEvent([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to delete Event";
                return PartialView("_deleteunsuccess");

            }
            ViewBag.Title = "Delete Event";
            deleteModelInfo.AutoFill();
            await appPageService.AppEventInfoCrudService.UpdateAsDeleted(deleteModelInfo.DeletedGuidID, deleteModelInfo.DeletedBy);
            SetMessage("Event deleted SuccessFully", true);
            return PartialView("_deleteSuccess");
        }
        #endregion



        #region Review
        [HttpGet]
        public async Task<IActionResult> AddReview(Guid Id)
        {
            AppReviewInfo appReviewInfo = new AppReviewInfo();
            if (Id != Guid.Empty)
            {
                appReviewInfo = await appPageService.AppReviewInfoCrudService.GetAsync(Id);
                
            }
            return View(appReviewInfo);
        }
        [HttpPost]
        public async Task<IActionResult> AddReview(AppReviewInfo appReviewInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(appReviewInfo);
            }
            var imagePath = Request.Form.Files.Where(x => x.Name == "seoimagepath").FirstOrDefault();
            if (imagePath != null)
            {
                string filepathImage = new FileUploadController(checkPermission)
                    .SingleUploadimage("\\media\\review", "review_logo_photo", imagePath);
                appReviewInfo.Image = filepathImage;
            }
            if (appReviewInfo.Id == Guid.Empty)
            {
                await appPageService.AppReviewInfoCrudService.InsertGuidAsync(appReviewInfo);

                SetMessage("Review Added SuccessFully", true);
            }
            else
            {
                await appPageService.AppReviewInfoCrudService.UpdateAsync(appReviewInfo);
                SetMessage("Member updated SuccessFully", true);

            }
            return RedirectToAction("reviewlist");
        }

        [HttpGet]
        public async Task<IActionResult> ReviewList(SummaryAppReview summaryAppReview)
        {
            summaryAppReview.ListAppReviews = await appPageService.AppReviewInfoCrudService.GetListPagedAsync
                (summaryAppReview.Filter.DRow, summaryAppReview.Filter.DFetch,
                "Where IsDeleted=0 AND (@search is null OR  Title like @search)", "OrderNo", new { search = "%" + summaryAppReview.Filter.Search + "%" });
            return View(summaryAppReview);
        }


        [HttpGet]
        public IActionResult DeleteReview()
        {
            ViewBag.Title = "Delete Review ";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteReview([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to delete Review";
                return PartialView("_deleteunsuccess");

            }
            ViewBag.Title = "Delete Review";
            deleteModelInfo.AutoFill();
            await appPageService.AppMembersCrudService.UpdateAsDeleted(deleteModelInfo.DeletedGuidID, deleteModelInfo.DeletedBy);
            SetMessage("Review deleted SuccessFully", true);
            return PartialView("_deleteSuccess");
        }
        #endregion
    }
}
