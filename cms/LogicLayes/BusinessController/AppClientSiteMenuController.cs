using LogicLayes.DataProvider;
using System;
using ModelEntities.WebClientMenuInfo;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ModelEntities.CommonEntities;
using ModelEntities.BannerInfos;
using CommonServices.DataHandling;
using ModelEntities.PageListing;
using ModelEntities.SystemManageModel;

namespace LogicLayes.BusinessController
{
    public class AppClientSiteMenuController
    {
        #region Menu
        public async Task<ClientMenuInfo> AddsiteMenu(ClientMenuInfo objClientMenuInfo)
        {
            if (objClientMenuInfo.MenuGUID == Guid.Empty)
            {
                objClientMenuInfo.OrderID = 0;
            }
            objClientMenuInfo= await new ClientSiteMenuDataProvider().AddNewsiteMenu(objClientMenuInfo);
            return objClientMenuInfo;
        }
        public async Task<ClientMenuInfo> GetsiteMenuByGUID(Guid MenuGID)
        {
            return await new ClientSiteMenuDataProvider().GetsiteMenuByGUID(MenuGID);
        }
        public async Task<IList<ClientMenuInfo>> GetParentWebsiteMenu()
        {
            IList<ClientMenuInfo> objWebsiteMenulist = await new ClientSiteMenuDataProvider().AllParentClientsiteMenu();
            return objWebsiteMenulist;
        }
        public async Task<IList<ClientMenuInfo>> GetWebsiteMenuList()
        {
            IList<ClientMenuInfo> listWebsiteMenuInfo = await new ClientSiteMenuDataProvider().ClientsiteMenuList();
            return listWebsiteMenuInfo;
        }
        public async Task ClientsiteMenuUpdateOrder(ClientsiteMenuOrder objWebsiteMenuOrder)
        {
            await new ClientSiteMenuDataProvider().ClientsiteMenuUpdateOrder(objWebsiteMenuOrder);
        }
        public async Task ClientSiteChildMenuUpdateOrder(ClientsiteMenuOrder objWebsiteMenuOrder)
        {
            await new ClientSiteMenuDataProvider().ClientSiteChildMenuUpdateOrder(objWebsiteMenuOrder);
        }
        public async Task DeleteWebsiteParentMenu(DeleteModelInfo objMenuDetails)
        {
            await new ClientSiteMenuDataProvider().DeleteClientsiteMainMenu(objMenuDetails);
        }
        public async Task<ClientPageSummary> SelectList(Guid MenuId)
        {
            return await new ClientSiteMenuDataProvider().SelectList(MenuId);
        }
        public async Task InsertUpdateWebsite(HomePageSectionList homePageSection)
        {
            await new ClientSiteMenuDataProvider().InsertUpdateHomePage(homePageSection);
        }
        #endregion
        #region Banner
        public async Task<OutPutModel> InsertBannerContent(BannerMakeInfo objBannerMake, Guid UserID)
        {
            if (objBannerMake.BannerID == Guid.Empty)
            {
                objBannerMake.BannerID = Guid.NewGuid();
            }
            objBannerMake.AddedBy = UserID;

            objBannerMake.BannerImageDetailsJson = new AppJson().Serialize(objBannerMake.BannerImageDetailsList);
            //objBannerMake.Image = string.Join(",", objBannerMake.Images);
            //objBannerMake.Title = string.Join(",", objBannerMake.Titles);
            //objBannerMake.Description = string.Join(",", objBannerMake.Descriptions);
            //objBannerMake.Link = string.Join(",", objBannerMake.Links);
            OutPutModel objOutPutModelInfo = await new ClientSiteMenuDataProvider().InsertUpdateBannerContent(objBannerMake);
            objOutPutModelInfo.UserID = objBannerMake.BannerID;
            return objOutPutModelInfo;
        }
        public async Task<BannerSectionPage> BannerContentList()
        {
            BannerSectionPage objBannerSectionPage = await new ClientSiteMenuDataProvider().BannerContentList();
            objBannerSectionPage.Page = new PageListed<BannerMakeInfo>(objBannerSectionPage.Bannermakelist,
                objBannerSectionPage.Filter.Row, objBannerSectionPage.Filter.Fetch).CreateListForView();
            return objBannerSectionPage;
        }
        public async Task<BannerMakeInfo> GetBannerByIDAsync(Guid BannerID)
        {
            var objBannermake = await new ClientSiteMenuDataProvider().GetBannerByID(BannerID);
            if (objBannermake == null)
            {
                objBannermake = new BannerMakeInfo();
                objBannermake.LinkGUID = BannerID;
            }
            if (!string.IsNullOrEmpty(objBannermake.BannerImageDetailsJson))
            {
                objBannermake.BannerImageDetailsList = await new AppJson().Deserialize<List<BannerImageDetails>>(objBannermake.BannerImageDetailsJson);
            }
            return objBannermake;
        }
        public async Task DeleteBanner(BannerMakeInfo objBannerMake, Guid UserID)
        {
            objBannerMake.DeletedBy = UserID;
            await new ClientSiteMenuDataProvider().AppBannerDelete(objBannerMake);
        }
        public async Task<OutPutModel> AppSectionAdd(HomePageSectionInfo objHomePageSectionInfo, Guid UserID)
        {
            if (objHomePageSectionInfo.SectionGUID == Guid.Empty)
            {
                objHomePageSectionInfo.SectionGUID = Guid.NewGuid();
            }
            objHomePageSectionInfo.AddedBy = UserID;
            OutPutModel objoutPutModel = await new ClientSiteMenuDataProvider().SectionAdd(objHomePageSectionInfo);
            objoutPutModel.UserID = objHomePageSectionInfo.SectionGUID;
            return objoutPutModel;
        }
        #endregion
        #region Section

        public async Task<HomePageSectionInfo> SectionGetByGUID(Guid SectionGUID)
        {
            HomePageSectionInfo objWebsiteSectionInfo = await new ClientSiteMenuDataProvider().SectionGetByGUID(SectionGUID);
            return objWebsiteSectionInfo;
        }


        public async Task<SummaryWebsiteSection> GetSectionList(SummaryWebsiteSection objSummaryWebsiteSection)
        {
           
            if (objSummaryWebsiteSection.Filter == null)
            {
                objSummaryWebsiteSection.Filter = new();
            }
            var summaryWebsiteSection = await new ClientSiteMenuDataProvider()
                .SectionList(objSummaryWebsiteSection.Filter);
            summaryWebsiteSection.Filter = objSummaryWebsiteSection.Filter;
            return summaryWebsiteSection;
        }

        public async Task<ClientPageSummary> SelectPageList(Guid MenuId)
        {
            return await new ClientSiteMenuDataProvider().SelectPageList(MenuId);
        }
        public async Task<IList<SiteInfo>> GetPageUrl(string url)
        {
            return await new ClientSiteMenuDataProvider().GetPageUrl(url);
        }
        #endregion
    }
}
