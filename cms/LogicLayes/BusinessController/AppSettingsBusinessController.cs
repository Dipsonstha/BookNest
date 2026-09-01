using CommonServices.DataHandling;
using LogicLayes.DataProvider;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class AppSettingsBusinessController
    {
        public async Task<IList<AppSettingInfo>> GetAppSettingsNameListAsync()
        {
            return await new AppSettingsDataProvider().GetAppSettingsNameListAsync();
        }
        public async Task<AppSettingInfo> GetAppSettingsByName(string settingname)
        {
            return await new AppSettingsDataProvider().GetAppSettingsByName(settingname);
        }

        public async Task<Smtp> UpdateSmtpAsync(Smtp objSmtp, AfterUserLogin objAfterUserLogin)
        {
            objSmtp.AddedBy = objAfterUserLogin.UserID;
            objSmtp.UpdatedBy = objAfterUserLogin.UserID;
            return await new AppSettingsDataProvider().UpdateSmtpAsync(objSmtp);
        }
        public async Task Khalti(KhaltiInfo khalti, AfterUserLogin objAfterUserLogin)
        {
            AppSettingInfo objAppSettingInfo = new AppSettingInfo();
            objAppSettingInfo.AppId = khalti.AppId;
            objAppSettingInfo.Settings = new AppJson().Serialize(khalti);
            objAppSettingInfo.UpdatedBy = objAfterUserLogin.UserID;
            await new AppSettingsDataProvider().UpdateSetting(objAppSettingInfo);
        }
        public async Task<Sms> UpdateSmsAsync(Sms objSms, AfterUserLogin objAfterUserLogin)
        {
            objSms.AddedBy = objAfterUserLogin.UserID;
            objSms.UpdatedBy = objAfterUserLogin.UserID;
            return await new AppSettingsDataProvider().UpdateSmsAsync(objSms);
        }
        public async Task UpdateSiteInfoAsync(SiteInfo objSiteInfo, AfterUserLogin objAfterUserLogin)
        {
            AppSettingInfo objAppSettingInfo = new AppSettingInfo();
            objAppSettingInfo.AppId = objSiteInfo.AppId;
            objAppSettingInfo.Settings = new AppJson().Serialize(objSiteInfo);
            objAppSettingInfo.UpdatedBy = objAfterUserLogin.UserID;
            await new AppSettingsDataProvider().UpdateSetting(objAppSettingInfo);
        }

        public async Task<Smtp> GetAppSettingSmtpInfoAsync()
        {
            return await new AppSettingsDataProvider().GetAppSettingSmtpInfoAsync();
        }
    }
}
