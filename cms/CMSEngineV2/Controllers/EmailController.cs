using LogicLayes.BusinessController;
using CMSEngineV2.Repos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.CommonEntities;
using ModelEntities.EmailTemplateEntities;
using System;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class EmailController : BaseController
    {
        private readonly ICheckPermission checkPermission;
        private readonly IWebHostEnvironment environment;
        public EmailController(ICheckPermission checkPermission, IWebHostEnvironment environment) : base(checkPermission)
        {
            this.checkPermission = checkPermission;
            this.environment = environment;
        }
        #region EmailTemplate

        [HttpGet]
        public async Task<IActionResult> NewTemplate(int templateId)
        {
            EmailTemplateInfo emailTemplate = new();
            if (templateId != 0)
            {
                emailTemplate = await new AppEmailTemplateController().GetEmailTemplateByID(templateId);
            }
            return View(emailTemplate);
        }
        [HttpPost]
        public async Task<IActionResult> NewTemplate([FromBody]EmailTemplateInfo emailTemplateInfo)
        {
            try
            {
                var profile = GetUserData();
                await new AppEmailTemplateController().AddEmailTemplate(emailTemplateInfo, profile.UserID);
                SetMessage("Data Added SuccessFully", true);
                return Ok(true);

            }
            catch (Exception ex)
            {
                return Ok(ex.Message);
            }
           

        }
        [HttpGet]
        public IActionResult PieceContent(string sectionName)
        {
            return PartialView(sectionName);
        }

        [HttpGet]
        public async Task<IActionResult> EmailTemplateList(SummaryEmailTemplate summaryEmailTemplate)
        {
            summaryEmailTemplate = await new AppEmailTemplateController().GetEmailTemplateList(summaryEmailTemplate);
            return View(summaryEmailTemplate);
        }
        [HttpPost]
        public async Task<IActionResult> DeleteEmailteTemplate([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedID == 0)
            {
                return PartialView("_deleteunsuccess");
            }
            await new AppEmailTemplateController().DeleteEmailTemplate(deleteModelInfo, GetUserData().UserID);
            return PartialView("_deletesuccess");
        }
        [HttpGet]
        public IActionResult DeleteEmailteTemplate()
        {
            return PartialView("_delete");
        }

        #endregion

    }
}
