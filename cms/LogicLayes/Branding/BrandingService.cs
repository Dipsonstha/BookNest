using CommonServices.DataHandling;
using LogicLayes.BusinessController;
using ModelEntities.SystemManageModel;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.Branding
{
    // Reads the "site info" AppSettings record - the same branding fields already
    // editable at /admin/appsettingslist (colors, logo, socials) via AdminController.SiteInfo().
    // This is the only reader; the write path stays AdminController.UpdateSiteInfo unchanged.
    public sealed class BrandingService : IBrandingService
    {
        public async Task<SiteInfo> GetSiteInfoAsync()
        {
            var settings = await new AppSettingsBusinessController().GetAppSettingsNameListAsync();
            var siteInfoSetting = settings.FirstOrDefault(x => x.SettingName != null && x.SettingName.ToLower() == "site info");
            if (siteInfoSetting == null)
            {
                return new SiteInfo();
            }
            return await new AppJson().Deserialize<SiteInfo>(siteInfoSetting.Settings) ?? new SiteInfo();
        }
    }
}
