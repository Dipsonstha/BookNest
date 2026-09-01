using CommonServices.DataHandling;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.CommonEntities;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMSEngineV2.Repos;

namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class UserController : BaseController
    {
        private readonly ICheckPermission checkPermission;
        public UserController(ICheckPermission checkPermission) : base(checkPermission)
        {
            this.checkPermission = checkPermission;
        }

        [HttpGet]
        public async Task<IActionResult> UserList(SummaryUser objSummaryUser)
        {
            objSummaryUser = await new AppUserController().GetUserList(objSummaryUser);
            return View(objSummaryUser);
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(Guid UserID)
        {
            if (UserID != Guid.Empty)
            {
                AfterUserLogin afterUserLogin = await new AppUserController().GetUserByUserID(UserID);
                AppJson appJson = new AppJson();
                string str = appJson.Serialize(afterUserLogin);
                EditProfileInfo objEditProfileInfo = await appJson.Deserialize<EditProfileInfo>(str);
                return View("edituser", objEditProfileInfo);
            }
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> AddUser(RegisterationInfo objRegisterationInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(objRegisterationInfo);
            }
            objRegisterationInfo.IsVerified = true;
            OutPutModel objOutPutModel = await new AppUserController().RegisterUser(objRegisterationInfo, GetUserData().UserID);
            if (objOutPutModel != null && objOutPutModel.UserID != Guid.Empty)
            {
                SetMessage("New user Added SuccessFully", true);
                return RedirectToAction("userlist");
            }
            if (objOutPutModel != null && objOutPutModel.OutValue == 1)
            {
                SetMessage("Email is already Exists", false);
                return View(objRegisterationInfo);
            }

            return View();
        }
        [HttpPost]
        public async Task<IActionResult> UpdateUser(EditProfileInfo objEditProfileInfo)
        {
            if (!ModelState.IsValid)
            {
                return View("edituser", objEditProfileInfo);
            }
            var profile = GetUserData();
            OutPutModel objOutPutModel = await new AppUserController().UpdateUserProfile(objEditProfileInfo, profile.UserID);
            if (objOutPutModel.Success)
            {
                SetMessage("Profile is successfully update", true);
                return RedirectToAction("userlist", "user");
            }
            ModelState.AddModelError("EmailID", objOutPutModel.Message);
            return View("edituser", objEditProfileInfo);
        }
        [HttpGet]
        public IActionResult DeleteUser()
        {
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteUser([FromBody] DeleteModelInfo objDeleteModel)
        {
            if (objDeleteModel == null || objDeleteModel.DeletedGuidID == Guid.Empty)
            {
                return PartialView("_deleteunsuccess");
            }
            await new AppUserController().DeleteAppUser(objDeleteModel, GetUserData().UserID);
            return PartialView("_deleteSuccess");
        }
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(PasswordManager objPasswordDetails)
        {
            AfterUserLogin objUserId = GetUserData();
            objPasswordDetails.UserID = objUserId.UserID;
            OutPutModel result = await new AppUserController().CheckPassword(objUserId.UserID, objPasswordDetails);
            SetMessage(result.Message, false);
            if(result.Success)
            {
                SetMessage(result.Message, true);
            }
            return View();
        }
    }
}
