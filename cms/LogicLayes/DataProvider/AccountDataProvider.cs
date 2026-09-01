using CommonServices.AppSettings;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
   public class AccountDataProvider: ConnectionDataProvider
    {
        //public AccountDataProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        public async Task<OutPutModel> RegisterUser(RegisterationInfo objRegisterationInfo)
        {
            SQLGetAsync sQLGetAsync = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@EmailID", objRegisterationInfo.EmailID),
                new SQLParam("@CompanyGUID", objRegisterationInfo.CompanyGUID),
                new SQLParam("@BranchGUID", objRegisterationInfo.BranchGUID),
                //new SQLParam("@CompanyCode", objRegisterationInfo.CompanyCode),
                new SQLParam("@FullName", objRegisterationInfo.FullName),
                new SQLParam("@Password", objRegisterationInfo.Password),
                new SQLParam("@PasswordFormat", objRegisterationInfo.PasswordFormat),
                new SQLParam("@PasswordSalt", objRegisterationInfo.PasswordSalt),
                new SQLParam("@RoleID", objRegisterationInfo.RoleID),
                new SQLParam("@ConnectionID", objRegisterationInfo.ConnectionID),
                new SQLParam("@AddedOn", objRegisterationInfo.AddedOn),
                new SQLParam("@AddedBy", objRegisterationInfo.AddedBy)
            };
            OutPutModel objOutPutModel = await sQLGetAsync
                .ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_RegisterUser]", param);
            return objOutPutModel;
        }
        public async Task<OutPutModel> UpdateUser(UpdateUserRole objRegisterationInfo)
        {
            SQLGetAsync sQLGetAsync = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@EmailID", objRegisterationInfo.EmailID),
                new SQLParam("@UserID", objRegisterationInfo.UserID),
                new SQLParam("@CompanyGUID", objRegisterationInfo.CompanyGUID),
                new SQLParam("@BranchGUID", objRegisterationInfo.BranchGUID),
                new SQLParam("@CompanyCode", objRegisterationInfo.CompanyCode),
                new SQLParam("@FullName", objRegisterationInfo.FullName),
                new SQLParam("@RoleID", objRegisterationInfo.RoleID),
                new SQLParam("@AddedOn", objRegisterationInfo.AddedOn),
                new SQLParam("@AddedBy", objRegisterationInfo.AddedBy)
            };
            OutPutModel objOutPutModel = await sQLGetAsync
                .ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_AppUser_Update]", param);
            return objOutPutModel;
        }
        //public async Task SaveUserToken(UserTokenInfo objUserToken)
        //{
        //    List<SQLParam> param = new List<SQLParam>
        //    {
        //        new SQLParam("@UserID", objUserToken.UserID),
        //        new SQLParam("@Token", objUserToken.Token),
        //        new SQLParam("@TokenCreateOn", objUserToken.TokenCreateOn),
        //        new SQLParam("@RefreshTokenID", objUserToken.RefreshTokenID),
        //        new SQLParam("@ExpiredOn", objUserToken.ExpiredOn),
        //        new SQLParam("@DeviceID", objUserToken.DeviceID),
        //    };
        //    await new SQLExecuteNonQueryAsync()
        //        .ExecuteNonQueryAsync("[dbo].[usp_AppUserTokenList_Insert]", param);
        //}
        public async Task<AfterUserLogin> GetUserInfo(LoginInfo ObjLoginInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@EmailID", ObjLoginInfo.EmailID),
                new SQLParam("@LoginIP", ObjLoginInfo.LoginIP),
                //new SQLParam("@CompanyCode", ObjLoginInfo.CompanyCode),
                new SQLParam("@LoginDevice", ObjLoginInfo.LoginDevice),
                new SQLParam("@location", ObjLoginInfo.Location),
                new SQLParam("@Browser", ObjLoginInfo.Browser)

            };
            AfterUserLogin objAfterUserLogin = await new SQLGetAsync().ExecuteAsObjectAsync<AfterUserLogin>
                ("[dbo].[usp_AppUser_Login]", param);
            return objAfterUserLogin;
        }
        public async Task<PasswordManager> GetoldPasswordById(Guid objUserId)
        {
            SQLGetAsync SQLH = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",objUserId)
            };
            PasswordManager objPasswordData = await SQLH.ExecuteAsObjectAsync<PasswordManager>
                ("usp_AppUser_GetPasswordbyId", param);
            return objPasswordData;
        }
        public async Task<CommonInfo> GetUserIDByForgotIDAsync(Guid forgotID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@forgotID",forgotID),
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<CommonInfo>("[dbo].[usp_AppForgotPassword_Select]", param);
        }

        public async Task<bool> UpdatePassword(PasswordManager objPasswordDetails)
        {
            SQLGetAsync sQLGetAsync = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",objPasswordDetails.UserID),
                new SQLParam("@Password", objPasswordDetails.NewPassword),
                new SQLParam("@PasswordFormat", objPasswordDetails.PasswordFormat),
                new SQLParam("@UpdatedBy",objPasswordDetails.UpdatedBy),
                new SQLParam("@UpdatedOn",objPasswordDetails.UpdatedOn),
                new SQLParam("@PasswordSalt", objPasswordDetails.PasswordSalt)
            };
            OutPutModel objOutPutModel = await sQLGetAsync.ExecuteAsObjectAsync<OutPutModel>("usp_AppUser_UpdatePassword", param);
            if (objOutPutModel == null || !objOutPutModel.Success)
            {
                return false;
            }
            return true;

        }
        //public async Task DeleteUserToken(UserDetailsAndTokenInfo objUserDetailsAndToken)
        //{
        //    List<SQLParam> param = new List<SQLParam>
        //    {
        //        new SQLParam("@UserID",objUserDetailsAndToken.UserDetails.UserID),
        //        new SQLParam("@RefreshTokenID",objUserDetailsAndToken.TokenDetails.RefreshTokenID),
        //        new SQLParam("@LoggedOn",DateTime.UtcNow),
        //    };
        //    await new SQLExecuteNonQueryAsync()
        //        .ExecuteNonQueryAsync("[dbo].[usp_AppUserTokenList_Delete]", param);
        //}
        //public async Task<OutPutModel> TokenChecked(UserTokenInfo objUserToken)
        //{
        //    List<SQLParam> param = new List<SQLParam>
        //    {
        //        new SQLParam("@UserID",objUserToken.UserID),
        //        new SQLParam("@RefreshTokenID",objUserToken.RefreshTokenID),
        //        new SQLParam("@LoggedOn",DateTime.UtcNow),
        //    };
        //    return await new SQLGetAsync()
        //        .ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_AppUserTokenList_Checked]", param);
        //    //usp_AppUserTokenList_
        //}
        public async Task<AfterUserLogin> GetUserInfoByID(Guid UserID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",UserID),
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<AfterUserLogin>("[dbo].[Usp_AppUser_SelectByUserID]", param);
            //
        }
        public async Task<ForgetPasswordInfo> SetForForgotPassword(ForgetPasswordInfo objForgetPassword)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@EmailID",objForgetPassword.EmailID),
                new SQLParam("@AddedOn",objForgetPassword.AddedOn),
                new SQLParam("@ExpireTime",objForgetPassword.ExpireTime)
            };
            return await new SQLGetAsync()
                .ExecuteAsObjectAsync<ForgetPasswordInfo>("[dbo].[usp_AppForgotPassword_Insert]", param);
            //
        }
        public async Task ResetUserPasswordAsync(ResetPasswordInfo objResetPasswordInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",objResetPasswordInfo.UserID),
                new SQLParam("@Password",objResetPasswordInfo.NewPassword),
                new SQLParam("@PasswordFormat",objResetPasswordInfo.PasswordFormat),
                new SQLParam("@PasswordSalt",objResetPasswordInfo.PasswordSalt),
                new SQLParam("@UpdatedOn",objResetPasswordInfo.UpdatedOn),
                new SQLParam("@UpdatedBy",objResetPasswordInfo.UpdatedBy),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppUser_ResetPassword]", param);
        }
        public async Task DeleteUserDetails(DeleteModelInfo objDeleteModelInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",objDeleteModelInfo.DeletedGuidID),
                new SQLParam("@DeletedOn",objDeleteModelInfo.DeletedOn),
                new SQLParam("@DeletedBy",objDeleteModelInfo.DeletedBy),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_UserDetails_delete]", param);
        }
        public async Task DeleteAppUser(DeleteModelInfo objDeleteModelInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",objDeleteModelInfo.DeletedGuidID),
                new SQLParam("@DeletedOn",objDeleteModelInfo.DeletedOn),
                new SQLParam("@DeletedBy",objDeleteModelInfo.DeletedBy),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppUser_Delete]", param);
        }
    }
}
