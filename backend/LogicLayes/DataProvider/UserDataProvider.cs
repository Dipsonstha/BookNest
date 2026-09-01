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
    public class UserDataProvider : ConnectionDataProvider
    {
        public async Task<OutPutModel> RegisterUser(RegisterationInfo objRegisterationInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@EmailID", objRegisterationInfo.EmailID),
                new SQLParam("@FirstName", objRegisterationInfo.FirstName),
                new SQLParam("@LastName", objRegisterationInfo.LastName),
                new SQLParam("@DOB", objRegisterationInfo.DOB),
                new SQLParam("@MobileNumber", objRegisterationInfo.MobileNumber),
                new SQLParam("@IsVerified", objRegisterationInfo.IsVerified),
                new SQLParam("@Password", objRegisterationInfo.Password),
                new SQLParam("@PasswordFormat", objRegisterationInfo.PasswordFormat),
                new SQLParam("@PasswordSalt", objRegisterationInfo.PasswordSalt),
                new SQLParam("@RoleID", objRegisterationInfo.RoleID),
                new SQLParam("@ConnectionID", objRegisterationInfo.ConnectionID),
                new SQLParam("@AddedOn", objRegisterationInfo.AddedOn),
                new SQLParam("@AddedBy", objRegisterationInfo.AddedBy)
            };
            OutPutModel objOutPutModel = await new SQLGetAsync()
                .ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_RegisterUser]", param);
            return objOutPutModel;
        }
        public async Task<OutPutModel> UpdateUserProfile(EditProfileInfo editProfileInfo)
        {
            List<SQLParam> param = new ()
            {
                new SQLParam("@UserID", editProfileInfo.UserID),
                new SQLParam("@EmailID", editProfileInfo.EmailID),
                new SQLParam("@FirstName", editProfileInfo.FirstName),
                new SQLParam("@LastName", editProfileInfo.LastName),
                new SQLParam("@DOB", editProfileInfo.DOB),
                new SQLParam("@Gender", editProfileInfo.Gender),
                new SQLParam("@MobileNumber", editProfileInfo.MobileNumber),
                new SQLParam("@RoleID", editProfileInfo.RoleID),
                new SQLParam("@AddedOn", editProfileInfo.AddedOn),
                new SQLParam("@AddedBy", editProfileInfo.AddedBy)
            };
            OutPutModel objOutPutModel = await new SQLGetAsync()
                .ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_AppUser_Update]", param);
            return objOutPutModel;
        }
        public async Task VerifiedUser(Guid UserID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID", UserID),
            };
             await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppUser_Verified]", param);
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
        public async Task<IList<UserInfo>> GetUserList(FilterInfo filterInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@Search", filterInfo.Search),
                new SQLParam("@RoleID", filterInfo.FilterIntID),
                new SQLParam("@Row", filterInfo.Row),
                new SQLParam("@Fetch", filterInfo.Fetch),
            };
            var lst = await new SQLGetListAsync().ExecuteAsListAsync<UserInfo>("[dbo].[usp_AppUser_List]", param);
            return lst;
            //usp_AppUser_List
        }
        public async Task<AfterUserLogin> GetUserByUserID(Guid UserID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID", UserID),
            };
            AfterUserLogin objAfterUserLogin= await new SQLGetAsync()
                .ExecuteAsObjectAsync<AfterUserLogin>("[dbo].[usp_AppUser_SelectByUserID]", param);
            return objAfterUserLogin;
        }
        public async Task<OutPutModel> CheckEmailID(string EmailID)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@EmailID", EmailID),
            };
            OutPutModel objOutPutModel = await new SQLGetAsync()
                .ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_AppUser_CheckEmaildublicate]", param);
            return objOutPutModel;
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
            OutPutModel objOutPutModel = await sQLGetAsync.ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_AppUser_UpdatePassword]", param);
            if (objOutPutModel == null || !objOutPutModel.Success)
            {
                return false;
            }
            return true;

        }
        public async Task<PasswordManager> GetoldPasswordById(Guid objUserId)
        {
            SQLGetAsync SQLH = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@UserID",objUserId)
            };
            PasswordManager objPasswordData = await SQLH.ExecuteAsObjectAsync<PasswordManager>
                ("[dbo].[usp_AppUser_GetPasswordbyId]", param);
            return objPasswordData;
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
        }

    }
}
