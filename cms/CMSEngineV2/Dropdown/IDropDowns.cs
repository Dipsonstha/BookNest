using Microsoft.AspNetCore.Mvc.Rendering;
using ModelEntities.BlogEntities;
using ModelEntities.Category;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Dropdown
{
    public interface IDropDowns
    {
        Task<IEnumerable<AppMessageInfo>> GetMessageList(string categoryId);
        Task<List<AppBlogInfo>> GetNewsBlog();
        List<SelectListItem> MenuType();
        List<SelectListItem> GetFetchDrop();
     
        Task<decimal> GetPriceCountryID(int countryid);
        Task<string> GetNamebyCountryID(int countryid);
        Task<List<SelectListItem>> GetCountryOnly(int countryid);
        Task<List<SelectListItem>> GetStateCity(int countryid);
        Task<List<SelectListItem>> CollectionDrop(string Name, bool iscode);
        Task<List<SelectListItem>> CategoryDrop();
        Task<IList<AppCategoryInfo>> GetCategory();
        Task<List<SelectListItem>> GetRoleAsync();
        Task<List<SelectListItem>> GetClientMenuListDrop();
        Task<List<SelectListItem>> GetClientParentMenuListDrop();
        Task<IEnumerable<AppMembersInfo>> GetTeamMember(string membertype);
        Task<IEnumerable<AppReviewInfo>> GetReviewLinks();

        Task<IEnumerable<OurClientsInfo>> GetOurClientList();
        Task<List<AppEventInfo>> GetEvent();
    }
}
