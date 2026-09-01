using CommonServices.Password;
using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class AppUserController
    {
        public async Task<OutPutModel> RegisterUser(RegisterationInfo objRegisterationInfo, Guid AddedBy)
        {
            PasswordService objPasswordService = new PasswordService();
            objRegisterationInfo.PasswordFormat = objPasswordService.NewPasswordFormat();
            objRegisterationInfo.PasswordSalt = objPasswordService.PasswordSalt();
            objRegisterationInfo.Password = objPasswordService.PasswordHash(objRegisterationInfo.Password, objRegisterationInfo.PasswordFormat, objRegisterationInfo.PasswordSalt);
            objRegisterationInfo.AddedBy = AddedBy;
            if (objRegisterationInfo.CompanyGUID == Guid.Empty)
            {
                objRegisterationInfo.CompanyGUID = Guid.Empty;
            }
            return await new UserDataProvider().RegisterUser(objRegisterationInfo);
        }
        public async Task VerifiedUser(Guid UserID)
        {
            await new UserDataProvider().VerifiedUser(UserID);
        }
        public async Task DeleteAppUser(DeleteModelInfo deleteModelInfo, Guid UserID)
        {
            deleteModelInfo.DeletedBy = UserID;
            await new UserDataProvider().DeleteAppUser(deleteModelInfo);
        }
        public async Task<SummaryUser> GetUserList(SummaryUser objSummaryUser)
        {
            objSummaryUser.LstUser = await new UserDataProvider().GetUserList(objSummaryUser.Filter);
            objSummaryUser.Page = new PageListed<UserInfo>
                (objSummaryUser.LstUser.ToList(), objSummaryUser.Filter.Row, objSummaryUser.Filter.Fetch).CreateListForView();

            objSummaryUser.Paging.HasNextPage = objSummaryUser.Page.HasNextPage;
            objSummaryUser.Paging.HasPreviousPage = objSummaryUser.Page.HasPreviousPage;
            objSummaryUser.Paging.Next = objSummaryUser.Page.Next;
            objSummaryUser.Paging.Prev = objSummaryUser.Page.Prev;
            return objSummaryUser;
        }
        public async Task<AfterUserLogin> GetUserByUserID(Guid UserId)
        {
            return await new UserDataProvider().GetUserByUserID(UserId);
        }
        public async Task<OutPutModel> CheckEmailID(string EmailID)
        {
           return  await new UserDataProvider().CheckEmailID(EmailID);
        }
        public async Task<OutPutModel> CheckPassword(Guid objUserId, PasswordManager objUserPassword)
        {
            OutPutModel objOutPutModel = new OutPutModel();
            PasswordManager passwordDetails = await new UserDataProvider().GetoldPasswordById(objUserId);
            objUserPassword.UpdatedBy = objUserId;
            objOutPutModel.Message = "Your entered current password dosenot match!!";

            // Constant-time, and reads legacy credentials too (audit E-10). Changing the
            // password re-hashes with the current algorithm regardless, via SaveNewPassword.
            bool verified = new PasswordService().VerifyPassword(
                objUserPassword.Password,
                passwordDetails.PasswordFormat,
                passwordDetails.PasswordSalt,
                passwordDetails.Password,
                out _);

            if (verified)
            {
                bool result = await SaveNewPassword(objUserPassword);
                objOutPutModel.Message = "Cannot change the password now!!";
                if (result)
                {
                    objOutPutModel.Message = "Successfully change the password";
                    objOutPutModel.Success = true;
                }
               
            }
            return objOutPutModel; // 
        }
        public async Task<bool> SaveNewPassword(PasswordManager objPasswordDetails)
        {
            PasswordService objPasswordService = new PasswordService();
            objPasswordDetails.PasswordFormat = objPasswordService.NewPasswordFormat();
            objPasswordDetails.PasswordSalt = objPasswordService.PasswordSalt();
            objPasswordDetails.NewPassword = objPasswordService.PasswordHash
                (objPasswordDetails.NewPassword,
                objPasswordDetails.PasswordFormat,
                objPasswordDetails.PasswordSalt);

            return await new UserDataProvider().UpdatePassword(objPasswordDetails);
        }
        public async Task<OutPutModel> UpdateUserProfile(EditProfileInfo editProfileInfo,Guid  UserID)
        {
            OutPutModel objOutPutModel = await CheckEmailID(editProfileInfo.EmailID);
            if (objOutPutModel == null)
            {
                objOutPutModel = new OutPutModel();
            }
            if(objOutPutModel.UserID!= editProfileInfo.UserID)
            {
                objOutPutModel.Message = "EmailID is already exists.";

            }
            else
            {
                editProfileInfo.AddedBy = UserID;
                objOutPutModel = await new UserDataProvider().UpdateUserProfile(editProfileInfo);
            }
            return objOutPutModel;

        }
        public async Task<ForgetPasswordInfo> SetForForgotPassword(ForgetPasswordInfo objForgetPassword)
        {
            objForgetPassword= await new UserDataProvider().SetForForgotPassword(objForgetPassword);
            if (objForgetPassword != null)
            {
                string param = new PasswordService().GetLinkForgotPassword(objForgetPassword);
                if (!string.IsNullOrEmpty(param))
                {
                    objForgetPassword = new ForgetPasswordInfo();
                    objForgetPassword.Param = param;
                }
            }
            return objForgetPassword;
        }
    }
}
