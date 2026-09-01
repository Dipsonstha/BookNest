using ModelEntities.SystemManageModel;
using System.Threading.Tasks;

namespace LogicLayes.Branding
{
    public interface IBrandingService
    {
        Task<SiteInfo> GetSiteInfoAsync();
    }
}
