using CommonServices.DataHandling;
using CMSEngineV2.Repos;
using DapperCrud.Data;
using LogicLayes.BusinessController;
using LogicLayes.CmsBuilder;
using ModelEntities.CmsBuilder;
using ModelEntities.WebClientMenuInfo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ModelEntities.BlogEntities;
using ModelEntities.CommonEntities;
using ModelEntities.MenuEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ModelEntities.EmailTemplateEntities;
using LogicLayes.Services.ContactUs;
using LogicLayers.BusinessController;
using LogicLayers.Common;
using ModelEntities.PageListing;
using LogicLayes.Services.Facebook;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using EmailHelper.Helper;


namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class AdminController : BaseController
    {
        private readonly ICheckPermission checkPermission;
        private readonly IWebHostEnvironment environment;
        private readonly IEmailHelper emailHelper;
        private readonly Lazy<IContactusservices> contactusservices;
        private readonly GalleryController _galleryController;
        private readonly Lazy<IFacebookService> _facebookService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AdminController> _logger;
        private readonly ICmsDocumentService documentService;


        public AdminController(ICheckPermission checkPermission,
            Lazy<IContactusservices> contactusservices,
            Lazy<IFacebookService> facebookService,
            IWebHostEnvironment environment,
            IConfiguration configuration,
            IEmailHelper emailHelper,
            ILogger<AdminController> logger,
            ICmsDocumentService documentService) : base(checkPermission)
        {
            this.emailHelper = emailHelper;
            this.checkPermission = checkPermission;
            this.environment = environment;
            this.contactusservices = contactusservices;
            this._galleryController = new GalleryController();
            this._facebookService = facebookService;
            this._configuration = configuration;
            this._logger = logger;
            this.documentService = documentService;
        }

        #region Menu
        [HttpGet]
        public async Task<IActionResult> GetMenuByID(Guid MenuID)
        {
            if (MenuID == Guid.Empty)
            {
                return PartialView("_AddMenu", new ParentMenuManagement());
            }
            await GetMenuListAsync();
            ParentMenuManagement objParentMenuManagement = await new BMenuController().GetMenuByID(MenuID);
            return PartialView("_AddMenu", objParentMenuManagement);
        }
        [HttpGet]
        public IActionResult DeleteParentMenu()
        {
            return PartialView("_delete");
        }
        [HttpPost]
        public IActionResult DeleteParentMenu([FromBody] DeleteModelInfo objDeleteModel)
        {

            if (objDeleteModel == null || objDeleteModel.DeletedGuidID == Guid.Empty)
            {
                return PartialView("_deleteunsuccess");
            }
            new BMenuController().RemoveParentMenu(objDeleteModel);
            checkPermission.RemoveMemoryCache(MenuCacheName);
            return PartialView("_deleteSuccess");

        }
        [HttpPost]
        public IActionResult DeleteChildMenu([FromBody] DeleteModelInfo objDeleteModel)
        {
            var objAfterUserLogin = GetUserData();
            objDeleteModel.UserID = objAfterUserLogin.UserID;
            new BMenuController().RemoveChildMenu(objDeleteModel);
            checkPermission.RemoveMemoryCache(MenuCacheName);
            return Ok();
        }
        [HttpGet]
        public async Task<IActionResult> RefreshReload()
        {
            // await new DashboardDataProvider().RefreshDashboard();
            return RedirectToAction("DashBoard");
        }

        [HttpGet]
        public async Task<IActionResult> DashBoard()
        {
            var stats = new GenericDashboardStats
            {
                TotalPages = await new CrudService<CmsPageInfo>().RecordCountAsync("Where IsDeleted=0"),
                TotalSections = await documentService.CountRootSectionsAsync(),
                TotalReviews = await new CrudService<AppReviewInfo>().RecordCountAsync("Where IsDeleted=0"),
                TotalGalleryItems = await new CrudService<GalleryInfo>().RecordCountAsync("Where IsDeleted=0"),
                TotalMembers = await new CrudService<AppMembersInfo>().RecordCountAsync("Where IsDeleted=0"),
                TotalEvents = await new CrudService<AppEventInfo>().RecordCountAsync("Where IsDeleted=0"),
            };
            return View(stats);
        }
        [NonAction]
        private static List<SelectListItem> ListingData(IList<ParentMenuManagement> listMenu)
        {
            List<SelectListItem> listOptions = new List<SelectListItem>();
            listMenu = listMenu.Where(x => x.MenuType != 4).ToList();
            for (int i = 0; i < listMenu.Count; i++)
            {

                listOptions.Add(new SelectListItem()
                {
                    Value = listMenu[i].MenuID.ToString(),
                    Text = listMenu[i].MenuName
                });
            }
            return listOptions;
        }
        [NonAction]
        public async Task GetMenuListAsync()
        {
            CommonParameter commonParameter = new CommonParameter();
            IList<ParentMenuManagement> listParentMenu = await new BMenuController().GetAllMenu();
            List<SelectListItem> listOptions = ListingData(listParentMenu.OrderBy(x => x.MenuName).ToList());
            ViewBag.MenuName = listOptions;
        }
        [HttpGet]
        public async Task<IActionResult> AddNewMenu()
        {
            IList<ParentMenuManagement> listMenu = await new BMenuController().GetAllMenu();
            await GetMenuListAsync();
            return View(listMenu);
        }
        [HttpPost]
        public async Task<IActionResult> UpdateMenuOrder([FromBody] NewMenuOrderModel objMenuInfo)
        {
            if (objMenuInfo.Update == 1)
            {
                NewMenuOrderModel newPosition = new NewMenuOrderModel();
                foreach (var orderid in objMenuInfo.Position)
                {
                    newPosition.MenuID = orderid.MenuID;
                    newPosition.NewOrderID = orderid.NewOrderID;
                    await new BMenuController().UpdateOrder(newPosition);
                    SetMessage("Update successfully", true);
                }
                checkPermission.RemoveMemoryCache(MenuCacheName);
                SetMessage("Update successfully", true);
                return RedirectToAction("index", "admin");
            }
            return Ok(1);
        }
        [HttpPost]
        public async Task<IActionResult> AddNewMenu([FromForm] ParentMenuManagement objMenuInfo)
        {
            SetMessage("Cannot operate your operation", true);
            if (ModelState.IsValid)
            {
                await new BMenuController().AddNewMenu(objMenuInfo, GetUserData().UserID);
                SetMessage("Menu updated SuccessFully", true);
                if (objMenuInfo.MenuID == Guid.Empty)
                {
                    SetMessage("Menu Added SuccessFully", true);
                }
                checkPermission.RemoveMemoryCache(MenuCacheName);
                return RedirectToAction("addnewmenu", "admin");
            }
            return View(objMenuInfo);
        }
        [HttpPost]
        public async Task<IActionResult> UpdateChildMenuOrder([FromBody] NewMenuOrderModel objMenuInfo)
        {
            if (objMenuInfo.Update == 1)
            {
                MenuPosition newPosition = new MenuPosition();
                foreach (var orderid in objMenuInfo.Position)
                {
                    objMenuInfo.MenuID = orderid.MenuID;
                    objMenuInfo.NewOrderID = orderid.NewOrderID;
                    await new BMenuController().UpdateChildOrder(objMenuInfo);
                }
                checkPermission.RemoveMemoryCache(MenuCacheName);
                SetMessage("update successfully", true);
            }
            return Ok(1);
        }
        #endregion
        #region Role
        [HttpGet]
        public async Task<IActionResult> AddRole(int RoleID)
        {
            AppRoleInfo objAppRoleInfo = new AppRoleInfo();
            if (RoleID != 0)
            {
                objAppRoleInfo = await new BAppRoleController().GetRoleByID(RoleID);
            }
            return View(objAppRoleInfo);
        }
        [HttpPost]
        public async Task<IActionResult> AddRoleAsync(AppRoleInfo objAppRoleInfo)
        {
            if (!ModelState.IsValid)
                return View(objAppRoleInfo);
            try
            {
                await new BAppRoleController().AddRole(objAppRoleInfo, GetUserData().UserID);
                SetMessage("Role Added Successfully", true);
            }
            catch (Exception ex)
            {
                SetMessage(ex.Message, false);
            }
            return RedirectToAction("RoleList");
        }
        [HttpGet]
        public async Task<IActionResult> RoleList(SummaryRole objRoleSummary)
        {
            objRoleSummary = await new BAppRoleController().GetRoleList(objRoleSummary);
            return View(objRoleSummary);
        }
        [HttpGet]
        public IActionResult DeleteRole()
        {
            ViewBag.Title = "Delete Role";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteRole([FromBody] DeleteModelInfo objDeleteInfo)
        {
            if (objDeleteInfo == null || objDeleteInfo.DeletedID == 0)
            {
                ViewBag.Title = "Unable to Delete Role";
                return PartialView("_deleteunsuccess");
            }
            await new BAppRoleController().DeleteRole(objDeleteInfo, GetUserData().UserID);
            ViewBag.Title = "Delete Role";
            return PartialView("_deletesuccess");
        }

        #endregion
        #region Appsetting
        [HttpGet]
        public async Task<IActionResult> AppSettingsList()
        {
            IList<AppSettingInfo> objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            ViewBag.SettingInfo = objAppSettingInfo;
            return View(objAppSettingInfo);
        }

        [HttpGet]
        public IActionResult SmsDetails(Sms objSmsDetails)
        {

            return PartialView(objSmsDetails);
        }
        [HttpGet]
        public IActionResult SmtpDetails(Sms objSmtpDetails)
        {

            return PartialView(objSmtpDetails);
        }
        [HttpGet]
        public IActionResult SiteDetails(SiteInfo objSiteInfoDetails)
        {

            return PartialView(objSiteInfoDetails);
        }
        [HttpGet]
        public async Task<IActionResult> Smtp()
        {
            Smtp objSmtp = new Smtp();
            IList<AppSettingInfo> objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            foreach (var item in objAppSettingInfo)
            {
                if (item.SettingName.ToLower() == "smtp")
                {
                    objSmtp = await new AppJson().Deserialize<Smtp>(item.Settings);
                    ViewBag.smtpAppId = item.AppId;
                }
            }
            return PartialView(objSmtp);
        }
        [HttpGet]
        public async Task<IActionResult> Sms()
        {
            Sms objSms = new Sms();
            IList<AppSettingInfo> objAppSettingInfo = new List<AppSettingInfo>();
            objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            foreach (var item in objAppSettingInfo)
            {
                if (item.SettingName.ToLower() == "sms")
                {
                    objSms = await new AppJson().Deserialize<Sms>(item.Settings);
                    ViewBag.smsAppId = item.AppId;
                }
            }
            return PartialView(objSms);
        }
        [HttpGet]
        public async Task<IActionResult> SiteInfo()
        {
            SiteInfo objSiteInfo = new SiteInfo();
            IList<AppSettingInfo> objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            foreach (var item in objAppSettingInfo)
            {
                if (item.SettingName.ToLower() == "site info")
                {
                    objSiteInfo = await new AppJson().Deserialize<SiteInfo>(item.Settings);
                    ViewBag.siteinfoAppId = item.AppId;
                }
            }
            return PartialView(objSiteInfo);
        }
        [HttpGet]
        public async Task<IActionResult> KhaltiDetails()
        {
            KhaltiInfo objSiteInfo = new KhaltiInfo();
            CommonParameter commonParameter = new CommonParameter();
            IList<AppSettingInfo> objAppSettingInfo = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            foreach (var item in objAppSettingInfo)
            {
                if (item.SettingName.ToLower() == "khalti")
                {
                    objSiteInfo = await new AppJson().Deserialize<KhaltiInfo>(item.Settings);
                    ViewBag.siteinfoAppId = item.AppId;
                }
            }
            return PartialView(objSiteInfo);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSmtp(Smtp objSmtp)
        {
            try
            {
                SetMessage("Unable to update", false);
                if (ModelState.IsValid)
                {
                    SetMessage("Update Smtp successfully", true);
                    await new AppSettingsBusinessController().UpdateSmtpAsync(objSmtp, GetUserData());
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }
            return RedirectToAction("AppSettingsList");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSms(Sms objSms)
        {
            try
            {
                SetMessage("Unable to update", false);
                if (ModelState.IsValid)
                {
                    SetMessage("Update Smtp successfully", true);
                    await new AppSettingsBusinessController().UpdateSmsAsync(objSms, GetUserData());
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }
            return RedirectToAction("AppSettingsList");
        }
        [HttpPost]
        public async Task<IActionResult> UpdateKhalti(KhaltiInfo objKhaltiInfo)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    SetMessage("Update khalti successfully", true);
                    await new AppSettingsBusinessController().Khalti(objKhaltiInfo, GetUserData());
                }
                else
                {
                    SetMessage("Unable to update", false);
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }
            return RedirectToAction("AppSettingsList");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSiteInfo(SiteInfo objSiteInfo, IFormFile file, IFormFile signatureFile, IFormFile universityLogoFile)
        {
            if (ModelState.IsValid)
            {
                if (file != null)
                {
                    try
                    {
                        var rootPath = Path.Combine(environment.WebRootPath, "d/");

                        if (!Directory.Exists(rootPath))
                        {
                            Directory.CreateDirectory(rootPath);
                        }
                        var filename = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                        var filePath = Path.Combine(rootPath, filename);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            file.CopyTo(stream);
                        }
                        objSiteInfo.Logo = "/d/" + filename;
                    }
                    catch (Exception)
                    {

                        throw;
                    }
                }
                if (signatureFile != null)
                {
                    var rootPath = Path.Combine(environment.WebRootPath, "d/");
                    if (!Directory.Exists(rootPath))
                    {
                        Directory.CreateDirectory(rootPath);
                    }
                    var filename = $"{Guid.NewGuid()}{Path.GetExtension(signatureFile.FileName)}";
                    var filePath = Path.Combine(rootPath, filename);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        signatureFile.CopyTo(stream);
                    }
                    objSiteInfo.SignatureImage = "/d/" + filename;
                }
                if (universityLogoFile != null)
                {
                    var rootPath = Path.Combine(environment.WebRootPath, "d/");
                    if (!Directory.Exists(rootPath))
                    {
                        Directory.CreateDirectory(rootPath);
                    }
                    var filename = $"{Guid.NewGuid()}{Path.GetExtension(universityLogoFile.FileName)}";
                    var filePath = Path.Combine(rootPath, filename);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        universityLogoFile.CopyTo(stream);
                    }
                    objSiteInfo.UniversityLogo = "/d/" + filename;
                }
                await new AppSettingsBusinessController().UpdateSiteInfoAsync(objSiteInfo, GetUserData());
                checkPermission.RemoveMemoryCache(Siteinfo);
                SetMessage("Update site data Successfully", true);
                return RedirectToAction("AppSettingsList");
            }
            else
            {
                SetMessage("Unable to update", false);
            }
            return RedirectToAction("AppSettingsList");
        }
        #endregion

        #region AppMessage
        [HttpGet]
        public async Task<IActionResult> MessageListAsync(MessageSummary objMessageSummary)
        {
            MessageSummary objMessage = await new AppMessageController().AppMessageGetListAsync(objMessageSummary);
            return View(objMessage);
        }
        [HttpGet]
        public async Task<IActionResult> AddMessage(Guid MessageID)
        {
            if (MessageID == Guid.Empty)
            {
                return View();
            }
            var objAppMessage = await new AppMessageController().AppMessageGetByIDAsync(MessageID);
            return View(objAppMessage);
        }
        [HttpPost]
        public async Task<IActionResult> AddMessage(AppMessageInfo ObjAppMessage)
        {
            if (!ModelState.IsValid)
            {
                return View(ObjAppMessage);
            }
            var files = Request.Form.Files;
            if (string.IsNullOrEmpty(ObjAppMessage.PersonImage) && files.Count == 0)
            {
                ModelState.AddModelError("PersonImage", "Please Upload the Image");
                return View(ObjAppMessage);
            }
            string[] filepath = new FileUploadController(checkPermission).Uploadimage("\\media\\message", "Message", files);
            if (filepath.Length != 0)
            {
                ObjAppMessage.PersonImage = filepath[0];
            }
            await new AppMessageController().AppMessageAddAsync(ObjAppMessage, GetUserData().UserID);
            string msg = "Message added SuccessFully";
            if (ObjAppMessage.MessageID != Guid.Empty)
            {
                msg = "Message Updated SuccessFully";
            }
            SetMessage(msg, true);
            return RedirectToAction("MessageList");
        }
        [HttpGet]
        public IActionResult DeleteMessage()
        {
            ViewBag.Title = "Delete Message";
            return PartialView("_delete");
        }
        [HttpPost]
        public IActionResult DeleteMessage([FromBody] DeleteModelInfo deleteModelInfo)
        {
            ViewBag.Title = "Delete Message";
            new AppMessageController().AppMessageDeleteByID(deleteModelInfo, GetUserData().UserID);
            return PartialView("_deleteSuccess");
        }


        #endregion


        #region Contact us

        [HttpGet]
        public async Task<IActionResult> GetContactUsById(Guid id)
        {
            if (id == Guid.Empty) return NotFound();
            var data = await contactusservices.Value.ContactusCrudService.GetByIdAsync(id);
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> SendReplyEmail(Guid ContactId, string Email, string FullName, string ReplyMessage)
        {
            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(ReplyMessage))
            {
                TempData["Error"] = "Email or message cannot be empty.";
                return RedirectToAction("GetContactUsById", new { id = ContactId });
            }

            // Load your email template for Contact Us 
            var emailTemplate = await checkPermission.EmailServices.EmailCrudService.GetAsync("Where TemplateName=@templatename", new { templatename = "Contact Us" });

            if (emailTemplate == null)
            {
                TempData["Error"] = "Email template not found.";
                return RedirectToAction("GetContactUsById", new { id = ContactId });
            }

            // Replace placeholders
            string body = emailTemplate.Template
                .Replace("{{FullName}}", FullName)
                .Replace("{{MessageBody}}", ReplyMessage);

            var smtp = await GetSMTPAuthProvider();

            // Optional: Set subject from template or hardcode
            string subject = emailTemplate.EmailSubject ?? "Response from Radiant College";

            // Send email
            //await emailHelper.ForgetEmail(Email, smtp, body, subject);
            await emailHelper.SendEmailAsync(subject, smtp.Name, smtp.SMTPUserName, FullName, Email, body, smtp);

            // --- UPDATE ContactUs record with reply message and set IsActive or Replied flag ---
            var contactRecord = await contactusservices.Value.ContactusCrudService.GetByIdAsync(ContactId);
            if (contactRecord != null)
            {
                contactRecord.Reply = ReplyMessage;  // Save the reply text
                contactRecord.IsActive = true;       // Mark as replied (adjust as per your logic)
                contactRecord.UpdatedOn = DateTime.UtcNow;
                // Optionally set UpdatedBy if you have user context here
                await contactusservices.Value.ContactusCrudService.UpdateAsync(contactRecord);
            }
            TempData["Success"] = "Reply sent successfully.";
            return RedirectToAction("ContactUsList");
        }

        [HttpGet]
        public async Task<IActionResult> ContactUsList(SummaryContactUs summaryContactUs)
        {
            summaryContactUs.ListContactUs = await contactusservices.Value.ContactusCrudService.GetListPagedAsync(
     summaryContactUs.Filter.Row,
     summaryContactUs.Filter.Fetch,
     "WHERE concat(FullName,' ', Email,' ', PhoneNumber) like @search AND IsDeleted=0",
     "AddedOn desc",
     new
     {
         Search = "%" + summaryContactUs.Filter.Search + "%",
         IsActive = summaryContactUs.Filter.IsActive
     }
 );

            return View(summaryContactUs);
        }
        [HttpGet]
        public IActionResult DeleteContactUs()
        {
            ViewBag.Title = "Delete Contact Us";
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteContactUs([FromBody] DeleteModelInfo objDeleteInfo)
        {
            if (objDeleteInfo == null || objDeleteInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to Contact Us";
                return PartialView("_deleteunsuccess");
            }
            var profile = GetUserData();
            await contactusservices.Value.ContactusCrudService.UpdateAsDeleted("Where id=@id",
                new { id = objDeleteInfo.DeletedGuidID, DeletedBy = profile.UserID });
            ViewBag.Title = "Delete Contact Us";
            return PartialView("_deletesuccess");
        }
        [HttpGet]
        public async Task<IActionResult> GalleryList(GallerySummary gallerySummary)
        {
            try
            {



                gallerySummary = await _galleryController.GalleryGetListAsync(gallerySummary);


                return View(gallerySummary);
            }
            catch (Exception ex)
            {

                SetMessage("Failed to load gallery list", false);
                return View(new GallerySummary());
            }
        }





        [HttpGet]
        public async Task<IActionResult> AddAlbum()
        {
            var objGalleryInfo = new GalleryInfo();
            return View(objGalleryInfo);
        }

        [HttpPost]
        public async Task<IActionResult> AddAlbum(GalleryInfo objGalleryInfo)
        {
            try
            {
                if (objGalleryInfo.IsVideo)
                {
                    objGalleryInfo.CoverImage = objGalleryInfo.VideoLink;
                }
                else
                {
                    var files = Request.Form.Files;
                    var fileUpload = new FileUploadController(checkPermission);

                    if (files.Count != 0)
                    {
                        var coverImg = files.FirstOrDefault(x => x.Name == "CoverImage");
                        if (coverImg != null)
                        {
                            string coverImgPath = fileUpload.SingleUploadimage("\\media\\Gallery", "CoverImage", coverImg);
                            objGalleryInfo.DeleteImg = objGalleryInfo.DeleteImg + "," + objGalleryInfo.CoverImage;
                            objGalleryInfo.CoverImage = coverImgPath;
                        }

                        if (string.IsNullOrEmpty(objGalleryInfo.CoverImage))
                        {
                            ModelState.AddModelError("CoverImage", "Please Upload the Cover Image");
                            return View(objGalleryInfo);
                        }

                        string[] filePaths = fileUpload.Uploadimage("\\media\\Gallery", "Gallery", files);
                        if (filePaths.Length == 0)
                        {
                            ModelState.AddModelError("Image", "Please Upload the Image");
                            return View(objGalleryInfo);
                        }

                        objGalleryInfo.Image = objGalleryInfo.Image + "," + string.Join(",", filePaths);
                    }

                    objGalleryInfo.Image = ArrayToString.GetString(ArrayToString.GetArray(objGalleryInfo.Image));

                }

                objGalleryInfo.IsActive = Request.Form.ContainsKey("IsActive");
                await _galleryController.GalleryAddAsync(objGalleryInfo, GetUserData().UserID);
            }
            catch (Exception ex)
            {
                SetMessage("Image size is too large", false);
                return View(objGalleryInfo);
            }

            return RedirectToAction("GalleryList");
        }

        [HttpGet]
        public async Task<IActionResult> UpdateAlbum(Guid galleryID)
        {
            if (galleryID == Guid.Empty)
            {
                return NotFound();
            }

            var objGalleryInfo = await _galleryController.GalleryGetByIDAsync(galleryID);

            if (objGalleryInfo == null)
            {
                return NotFound();
            }
            if (objGalleryInfo.IsVideo)
            {
                objGalleryInfo.VideoLink = objGalleryInfo.CoverImage;
                objGalleryInfo.CoverImage = string.Empty;
            }

            return View("UpdateAlbum", objGalleryInfo);
        }


        [HttpPost]
        public async Task<IActionResult> UpdateAlbum(GalleryInfo objGalleryInfo)
        {
            try
            {
                if (objGalleryInfo.IsVideo)
                {
                    objGalleryInfo.CoverImage = objGalleryInfo.VideoLink;
                }
                else
                {
                    var files = Request.Form.Files;
                    var fileUpload = new FileUploadController(checkPermission);
                    var coverImg = files.FirstOrDefault(x => x.Name == "CoverImage");
                    if (coverImg != null)
                    {
                        string coverImgPath = fileUpload.SingleUploadimage("\\media\\Gallery", "CoverImage", coverImg);
                        objGalleryInfo.DeleteImg += "," + objGalleryInfo.CoverImage;
                        objGalleryInfo.CoverImage = coverImgPath;
                    }
                    if (string.IsNullOrEmpty(objGalleryInfo.CoverImage))
                    {
                        ModelState.AddModelError("CoverImage", "Please Upload the Cover Image");
                        return View("UpdateAlbum", objGalleryInfo);
                    }
                    if (files.Count > 0)
                    {
                        string[] filePaths = fileUpload.Uploadimage("\\media\\Gallery", "Gallery", files);
                        if (filePaths.Length == 0)
                        {
                            ModelState.AddModelError("Image", "Please Upload the Image");
                            return View("UpdateAlbum", objGalleryInfo);
                        }
                        objGalleryInfo.Image += "," + string.Join(",", filePaths);
                    }
                    objGalleryInfo.Image = ArrayToString.GetString(ArrayToString.GetArray(objGalleryInfo.Image));
                }
                await _galleryController.GalleryUpdateAsync(objGalleryInfo, GetUserData().UserID);
            }
            catch (Exception ex)
            {
                SetMessage("Image size is too large", false);
                return View("UpdateAlbum", objGalleryInfo);
            }

            return RedirectToAction("GalleryList");
        }





        [HttpGet]
        public IActionResult DeleteGallery()
        {
            ViewBag.Title = "Delete Gallery";
            return PartialView("_delete");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGallery([FromBody] GalleryInfo objGalleryInfo)
        {
            if (objGalleryInfo == null || objGalleryInfo.GalleryID == Guid.Empty)
            {
                return BadRequest("Invalid gallery ID.");
            }

            try
            {
                var gallery = await _galleryController.GalleryGetByIDAsync(objGalleryInfo.GalleryID);

                if (gallery == null)
                {
                    return NotFound("Gallery not found.");
                }

                await _galleryController.GalleryDeleteByIDAsync(objGalleryInfo.GalleryID);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Internal server error");
            }
        }


        [HttpGet]
        public IActionResult Login()
        {
            var redirectUrl = _configuration["Facebook:RedirectUri"];
            var facebookUrl = $"https://www.facebook.com/v21.0/dialog/oauth?client_id={_configuration["Facebook:AppId"]}&redirect_uri={Uri.EscapeDataString(redirectUrl)}&response_type=code&scope={_configuration["Facebook:Scopes"]}";
            return Redirect(facebookUrl);
        }

        [HttpGet]
        public async Task<IActionResult> FacebookResponse(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return BadRequest("Error: No code received from Facebook.");
            }

            var accessToken = await _facebookService.Value.GetAccessTokenAsync(code);
            if (string.IsNullOrEmpty(accessToken))
            {
                return BadRequest("Error: Unable to retrieve access token.");
            }

            var longLivedToken = await _facebookService.Value.GetLongLivedTokenAsync(accessToken);
            var facebookUserId = await _facebookService.Value.GetFacebookUserIdAsync(accessToken);

            var user = await _facebookService.Value.GetUserAsync(facebookUserId);
            if (user == null)
            {
                user = new User
                {
                    FacebookUserId = facebookUserId,
                    AccessToken = accessToken,
                    LongLivedToken = longLivedToken,
                    TokenExpiryDate = DateTime.Now.AddDays(60)
                };
                await _facebookService.Value.SaveUserAsync(user);
            }
            else
            {
                user.AccessToken = accessToken;
                user.LongLivedToken = longLivedToken;
                user.TokenExpiryDate = DateTime.Now.AddDays(60);
                await _facebookService.Value.SaveUserAsync(user);
            }

            HttpContext.Session.SetString("FacebookAccessToken", longLivedToken); // Store in session

            await _facebookService.Value.SaveUserAsync(user);

            return RedirectToAction("UserPages", new { facebookUserId = facebookUserId });
        }




        [HttpGet]
        public async Task<IActionResult> UserPages(string facebookUserId)
        {
            var user = await _facebookService.Value.GetUserAsync(facebookUserId);
            if (user == null)
            {
                return RedirectToAction("Login");
            }


            if (user.TokenExpiryDate <= DateTime.Now)
            {
                var newLongLivedToken = await _facebookService.Value.GetLongLivedTokenAsync(user.AccessToken);
                user.LongLivedToken = newLongLivedToken;
                user.TokenExpiryDate = DateTime.Now.AddDays(60);
                await _facebookService.Value.SaveUserAsync(user);
            }


            var pages = await _facebookService.Value.GetUserPagesAsync(user.LongLivedToken);


            _logger.LogInformation($"Fetched {pages.Count} pages from Facebook for user {facebookUserId}.");


            if (pages != null && pages.Any())
            {
                await _facebookService.Value.SaveUserPagesAsync(user.Id, pages);
            }

            if (pages == null || !pages.Any())
            {
                return NotFound("No pages found for this user.");
            }

            return View(pages);
        }


        [HttpGet]
        public async Task<IActionResult> PageFeed(string pageId)
        {
            var facebookUserId = HttpContext.Session.GetString("FacebookUserId");

            if (string.IsNullOrEmpty(facebookUserId))
            {
                _logger.LogWarning("FacebookUserId is missing in session.");
                return RedirectToAction("Login");
            }

            var user = await _facebookService.Value.GetUserAsync(facebookUserId);

            if (user == null)
            {
                _logger.LogWarning("No user found for FacebookUserId: {FacebookUserId}", facebookUserId);
                return RedirectToAction("Login");
            }

            if (user.UserPages == null || !user.UserPages.Any())
            {
                _logger.LogInformation("UserPages is null. Fetching pages from Facebook API for user: {FacebookUserId}", facebookUserId);

                var pages = await _facebookService.Value.GetUserPagesAsync(user.AccessToken);

                if (pages == null || !pages.Any())
                {
                    _logger.LogWarning("No pages found for user: {FacebookUserId}", facebookUserId);
                    return NotFound("No pages found for this user.");
                }

                user.UserPages = pages;

                await _facebookService.Value.SaveUserPagesAsync(user.Id, pages);
            }

            var selectedPage = user.UserPages.FirstOrDefault(p => p.PageId == pageId);

            if (selectedPage == null)
            {
                _logger.LogWarning("Page with ID {PageId} not found for user: {FacebookUserId}", pageId, facebookUserId);
                return NotFound("Page not found.");
            }

            _logger.LogInformation("Fetching feed for page: {PageName}, Page ID: {PageId}, for user: {FacebookUserId}", selectedPage.PageName, pageId, facebookUserId);


            var feed = await _facebookService.Value.GetPageFeedAsync(selectedPage.PageAccessToken, selectedPage.PageId);

            if (feed == null || !feed.Any())
            {
                _logger.LogWarning("No feed data returned for page: {PageName}, Page ID: {PageId}", selectedPage.PageName, pageId);
                return NotFound("No posts found for this page.");
            }

            return View(feed);
        }











        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }






        #endregion







    }
}
