using CommonServices.DataHandling;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    // Inherits ConnectionDataProvider so the static SQLHandlerAsync.Connectionconfig is
    // primed on construction. Without it this provider only worked once some other
    // provider had already run in the process - which broke cold-start requests that
    // reach branding/app-settings first (e.g. the public page renderer).
    public class AppSettingsDataProvider : ConnectionDataProvider
    {
        public async Task<IList<AppSettingInfo>> GetAppSettingsNameListAsync()
        {

            return await new SQLGetListAsync()
                .ExecuteAsListAsync<AppSettingInfo>("[dbo].[usp_AppSettings_Get]");
        }
        public async Task<AppSettingInfo> GetAppSettingsByName(string SettingName)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@SettingName", SettingName),
            };
            return await new SQLGetAsync()
                .ExecuteAsObjectAsync<AppSettingInfo>("[dbo].[usp_AppSettings_GetByName]", param);
        }

        public async Task<Smtp> UpdateSmtpAsync(Smtp objsmtp)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@AppId", objsmtp.AppId),
                new SQLParam("@Settings",new AppJson().Serialize(objsmtp)),
                new SQLParam("@UpdatedBy",objsmtp.UpdatedBy),
                new SQLParam("@UpdatedOn", objsmtp.UpdatedOn)
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<Smtp>("[dbo].[usp_UpdateAppSettings]", param);
        }
        public async Task UpdateSetting(AppSettingInfo objAppSettingInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@AppId", objAppSettingInfo.AppId),
                new SQLParam("@Settings",objAppSettingInfo.Settings),
                new SQLParam("@UpdatedBy",objAppSettingInfo.UpdatedBy ),
                new SQLParam("@UpdatedOn", objAppSettingInfo.UpdatedOn)
            };
            await new SQLGetAsync().ExecuteAsObjectAsync<Smtp>("[dbo].[usp_UpdateAppSettings]", param);
        }
        public async Task<Sms> UpdateSmsAsync(Sms objSms)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@AppId", objSms.AppId),
                new SQLParam("@Settings",new AppJson().Serialize(objSms)),
                new SQLParam("AddedBy",objSms.AddedBy),
                new SQLParam("AddedOn",objSms.AddedOn),
                new SQLParam("UpdatedBy",objSms.UpdatedBy ),
                new SQLParam("UpdatedOn", objSms.UpdatedOn)
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<Sms>("[dbo].[usp_UpdateAppSettings]", param);
        }

        public async Task<SiteInfo> UpdateSiteInfoAsync(SiteInfo objSiteInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@AppId", objSiteInfo.AppId),
                new SQLParam("@Settings",new AppJson().Serialize(objSiteInfo)),
                new SQLParam("AddedBy",objSiteInfo.AddedBy),
                new SQLParam("AddedOn",objSiteInfo.AddedOn),
                new SQLParam("UpdatedBy",objSiteInfo.UpdatedBy ),
                new SQLParam("UpdatedOn", objSiteInfo.UpdatedOn)
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<SiteInfo>("[dbo].[usp_UpdateAppSettings]", param);
        }
        public async Task<Smtp> GetAppSettingSmtpInfoAsync()
        {
            return await new SQLGetAsync().ExecuteAsObjectAsync<Smtp>("[dbo].[usp_AppSettings_Get]");
        }
        #region Message
        internal async Task AppMessageAddAsync(AppMessageInfo objAppMessage)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@MessageID", objAppMessage.MessageID),
                new SQLParam("@FullName", objAppMessage.FullName),
                new SQLParam("@CategoryID", objAppMessage.CategoryID),
                new SQLParam("@MessageTitle", objAppMessage.MessageTitle),
                new SQLParam("@ShortMessage", objAppMessage.ShortMessage),
                new SQLParam("@Position", objAppMessage.Position),
                new SQLParam("@Rating", objAppMessage.Rating),
                new SQLParam("@IsActive", objAppMessage.IsActive),
                new SQLParam("@PersonImage", objAppMessage.PersonImage),
                new SQLParam("@VideoUrl", objAppMessage.VideoUrl),
                new SQLParam("@AddedOn", objAppMessage.AddedOn),
                new SQLParam("@AddedBy", objAppMessage.AddedBy)
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppMessage_update]", param);
        }
        internal async Task<List<AppMessageInfo>> AppMessageGetList(FilterInfo objFilter)
        {
            //Your implementation logic
            List<SQLParam> param = new()
            {
                new SQLParam("@Row", objFilter.Row),
                new SQLParam("@Fetch", objFilter.Fetch),
                new SQLParam("@From", objFilter.From),
                new SQLParam("@To", objFilter.To),
                new SQLParam("@Search", objFilter.Search),
                new SQLParam("@CategoryID", objFilter.Alies),
            };
            IList<AppMessageInfo> lstAppMessageInfo = await new SQLGetListAsync().ExecuteAsListAsync<AppMessageInfo>("[dbo].[usp_AppMessage_listAll]", param);
            return lstAppMessageInfo.ToList();
        }
      
        internal async Task<List<AppMessageInfo>> AppMessageActiveAsync(string CategoryID)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@CategoryID", CategoryID)
            };
            IList<AppMessageInfo> lstAppMessageInfo = await new SQLGetListAsync().ExecuteAsListAsync<AppMessageInfo>("[dbo].[usp_AppMessage_ActiveList]", param);
            return lstAppMessageInfo.ToList();
        }
        internal async Task<AppMessageInfo> AppMessageGetByIDAsync(Guid MessageID)
        {
            //Your implementation logic Guid MessageID [dbo].[usp_AppMessage_select]

            List<SQLParam> param = new()
            {
                new SQLParam("@MessageID", MessageID),
            };
            AppMessageInfo objAppMessageInfo = await new SQLGetAsync().ExecuteAsObjectAsync<AppMessageInfo>("[dbo].[usp_AppMessage_select]", param);
            return objAppMessageInfo;
        }
        internal void AppMessageDeleteByID(DeleteModelInfo deleteModelInfo)
        {
            //Your implementation logic
            List<SQLParam> param = new()
            {
                new SQLParam("@DeletedBy", deleteModelInfo.DeletedBy),
                new SQLParam("@DeletedOn", deleteModelInfo.DeletedOn),
                new SQLParam("@MessageID", deleteModelInfo.DeletedGuidID),
            };
            _ = new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppMessage_delete]", param);
        }
        #endregion

    }
}
