using CommonServices.DataHandling;
using CommonServices.Password;
using CMSEngineV2.Repos;
using EmailHelper.Helper;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.CommonEntities;
using ModelEntities.Users;
using System;
using System.Threading.Tasks;
using UserAgent.UserAgentParse;
using ModelEntities.SystemManageModel;

namespace CMSEngineV2.Controllers
{
    public class AccountController : BaseController
    {
        private readonly IHttpContextAccessor accessor;
        private readonly IEmailHelper emailHelper;
        public AccountController(
            IHttpContextAccessor accessor,
            IEmailHelper emailHelper,
            ICheckPermission checkPermission
            ) : base(checkPermission)
        {
            this.accessor = accessor;
            this.emailHelper = emailHelper;
        }

        [HttpGet]
        public async Task<IActionResult> Login(string returnurl = "")
        {
            ViewBag.ReturnUrl = returnurl;
            var userinfo = GetUserData();
            if (userinfo == null)
            {
                return View();
            }
            if (string.IsNullOrEmpty(returnurl))
            {
                return Redirect("/admin/dashboard");
            }
            return Redirect(returnurl);

        }
        [HttpGet]
        public IActionResult Verifieduser(ResetPasswordLinkInfo objResetPasswordLink)
        {
            SetMessage("Link is expired", false);
            try
            {
                Guid userid = new PasswordService().GetForgotID(objResetPasswordLink);
                if (userid != Guid.Empty)
                {
                    _ = new AppUserController().VerifiedUser(userid);
                    SetMessage("Account is verified", true);
                }
            }
            catch (Exception ex)
            {
                SetMessage("Link is expired." + ex.Message, false);
            }
            if (string.IsNullOrEmpty(objResetPasswordLink.Redirect))
            {
                objResetPasswordLink.Redirect = "/account/login";
            }
            return Redirect(objResetPasswordLink.Redirect);
        }


        [HttpPost]
        public async Task<IActionResult> Login(LoginInfo objLogin)
        {
            objLogin.LoginIP = accessor.HttpContext.Connection.RemoteIpAddress.ToString();
            objLogin.LoginDevice = new UserAgents(Request.Headers["User-Agent"].ToString()).Devices;
            objLogin.Browser = new UserAgents(objLogin.LoginDevice).Browser.Name;
            AfterUserLogin objAfterUserLogin = await new BAccountController().Login(objLogin);
            if (objAfterUserLogin != null)
            {
                if (objAfterUserLogin.UserStatusID == 2 || objAfterUserLogin.UserStatusID == 3)
                {
                    SetMessage(objAfterUserLogin.Message, false);

                }
                else if (objAfterUserLogin.UserStatusID == 1)
                {
                    await SetClaim(objAfterUserLogin);
                    if (!string.IsNullOrEmpty(objLogin.ReturnUrl) && objLogin.ReturnUrl!="/")
                    {
                        return Redirect(objLogin.ReturnUrl);
                    }
                    return RedirectToAction("dashboard", "admin");
                }
            }
            if (objAfterUserLogin == null)
            {
                SetMessage("Email or Password doesnot Match", false);
            }
            return View(objLogin);
        }


        #region ChangePassword
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            return View();
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ChangePassword(PasswordManager objPasswordDetails)
        {
            AfterUserLogin objUserId = GetUserData();
            objPasswordDetails.UserID = objUserId.UserID;
            OutPutModel result = await new AppUserController().CheckPassword(objUserId.UserID, objPasswordDetails);
            SetMessage(result.Message, false);
            if (result.Success)
            {
                SetMessage(result.Message, true);
                return RedirectToAction("dashboard", "admin");
            }

            return View();
        }
        #endregion
        #region ForgotPassword
        [HttpGet]
        public async Task<IActionResult> ForgotPassword()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgetPasswordInfo objForgetPasswordInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(objForgetPasswordInfo);
            }
            string emailid = objForgetPasswordInfo.EmailID;
            objForgetPasswordInfo = await new AppUserController().SetForForgotPassword(objForgetPasswordInfo);
            if (objForgetPasswordInfo != null)
            {
                var objEmailTemplate = await checkPermission.EmailServices.EmailCrudService.GetAsync("Where TemplateName=@templatename", new { templatename = "forgotpassword" });
                string domain = GetDomain();
                var smtp = await GetSMTPAuthProvider();
                string param = objForgetPasswordInfo.Param;
                domain = $"{domain}/account/passwordrequest{param}";
                string newtemplate = objEmailTemplate.Template.Replace("{{link}}", domain);
                newtemplate = newtemplate.Replace("{{FullName}}", emailid);
                var company = await GetCompanyDetails();
                objEmailTemplate.EmailSubject = objEmailTemplate.EmailSubject.Replace("[company]", company.WebsiteName);
                await emailHelper.ForgetEmail(emailid, smtp, newtemplate, objEmailTemplate.EmailSubject);
                //objForgetPassword.EmailID,objsMTPAuthProvider, newtemplate, objEmailTemplatesInfo.EmailSubject);
                SetMessage("A password reset link has been sent to " + emailid, true);
                return RedirectToAction("forgotpassword");
            }
            else
            {
                SetMessage("Cannot Find the email ID", false);
                ModelState.AddModelError("EmailID", "Cannot Find the email ID");
            }
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> PasswordRequest(ResetPasswordLinkInfo objResetPasswordLink)
        {
            if (!ModelState.IsValid)
            {
                SetMessage("Linked is broken", false);
                return RedirectToAction("Login");
            }
            ResetPasswordInfo objResetPassword = await new BAccountController().ForgotPasswordAsync(objResetPasswordLink);
            if (objResetPassword != null)
            {
                return View(objResetPassword);
            }
            SetMessage("Linked is broken", false);
            return RedirectToAction("Login");
        }
        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordInfo objResetPassword)
        {
            if (!ModelState.IsValid)
            {
                return View("PasswordRequest", objResetPassword);
            }
            if (!string.Equals(objResetPassword.NewPassword, objResetPassword.ConfirmPassword))
            {
                ModelState.AddModelError("NewPassword", "Confirm Password is not match");
                return BadRequest(ModelState);
            }
            SetMessage("Failed to reset. ", false);
            try
            {
                await new BAccountController().ResetUserPasswordAsync(objResetPassword);
                SetMessage("Password reset successfully", true);
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                SetMessage("Failed to reset. " + ex.Message, false);

            }
            return View("PasswordRequest", objResetPassword);
        }

        #endregion
        #region Logout
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            //HttpContext.Session.Remove("UserInfo");
            return Redirect("/");
        }
        #endregion
    }
}
