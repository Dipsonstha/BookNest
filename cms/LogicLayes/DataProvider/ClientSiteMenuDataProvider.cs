using CommonServices.AppSettings;
using CommonServices.DataHandling;
using ModelEntities.BannerInfos;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.WebClientMenuInfo;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class ClientSiteMenuDataProvider : ConnectionDataProvider
    {
        //public ClientSiteMenuDataProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        #region Menu
        public async Task<ClientMenuInfo> AddNewsiteMenu(ClientMenuInfo objClientMenuInfo)
        {

            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID", objClientMenuInfo.MenuGUID),
                new SQLParam("@MenuName", objClientMenuInfo.MenuName),
                new SQLParam("@MenuIcon", objClientMenuInfo.MenuIcon),
                new SQLParam("@MenuUrl", objClientMenuInfo.MenuUrl),
                new SQLParam("@ParentID", objClientMenuInfo.ParentID),
                new SQLParam("@MenuType", objClientMenuInfo.MenuType),
                new SQLParam("@OrderID", objClientMenuInfo.OrderID),
                new SQLParam("@LanguageID", objClientMenuInfo.LanguageID),
                new SQLParam("@AddedOn", objClientMenuInfo.AddedOn),
                new SQLParam("@AddedBy", objClientMenuInfo.AddedBy)
            };
            ClientMenuInfo objClientMenu= await new SQLGetAsync().ExecuteAsObjectAsync<ClientMenuInfo>("[dbo].[usp_AppClientMenu_InsertUpdate]", param);
            return objClientMenu;
        }
        public async Task<ClientMenuInfo> GetsiteMenuByGUID(Guid MenuGUID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID",MenuGUID)
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<ClientMenuInfo>("[dbo].[usp_AppClientMenu_GetMenuByGUID]", param);
        }
        public async Task<IList<ClientMenuInfo>> AllParentClientsiteMenu()
        {
            return await new SQLGetListAsync().ExecuteAsListAsync<ClientMenuInfo>("[dbo].[usp_AppClientMenu_GetParentMenu]");
        }
        public async Task<IList<ClientMenuInfo>> ClientsiteMenuList()
        {

            return await new SQLGetListAsync().ExecuteAsListAsync<ClientMenuInfo>("[dbo].[usp_AppClientMenu_GetAllMenu]");
        }
        public async Task ClientsiteMenuUpdateOrder(ClientsiteMenuOrder objClientsiteMenuOrder)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID",objClientsiteMenuOrder.MenuGUID),
                new SQLParam("@OrderID",objClientsiteMenuOrder.NewOrderID),
                new SQLParam("@UpdatedOn", objClientsiteMenuOrder.UpdatedOn),
                new SQLParam("@UpdatedBy", objClientsiteMenuOrder.UpdatedBy)
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_ClientSiteMenuOrder_Update]", param);
        }
        public async Task DeleteClientsiteMainMenu(DeleteModelInfo objDeleteModelInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID",objDeleteModelInfo.DeletedGuidID)
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppClientMenu_Delete]", param);
        }
        public async Task<ClientPageSummary> SelectList(Guid MenuID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID",MenuID)

            };
            DataSet ds = await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_WebsiteHomepages_select]", param);
            ClientPageSummary objMyModels = new ClientPageSummary();
            objMyModels.Sections = ds.Tables[0].DataTableToList<HomePageSectionInfo>();
            objMyModels.menudetail = ds.Tables[1].DataTableToList<MenuInfo>();
            objMyModels.Category = ds.Tables[2].DataTableToList<HomePageSectionInfo>();
            objMyModels.Homelist = ds.Tables[2].DataTableToList<HomePageSectionInfo>();
            return objMyModels;
        }
        public async Task InsertUpdateHomePage(HomePageSectionList homePageSection)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add(new DataColumn("SectionID", typeof(Guid)));
            dt.Columns.Add(new DataColumn("OrderBy", typeof(decimal)));
            dt.Columns.Add(new DataColumn("MenuID", typeof(Guid)));
            dt.Columns.Add(new DataColumn("SectionName", typeof(string)));
            dt.Columns.Add(new DataColumn("Descriptions", typeof(string)));
            dt.Columns.Add(new DataColumn("AddedBy", typeof(Guid)));
            dt.Columns.Add(new DataColumn("AddedOn", typeof(DateTime)));
            for (int i = 0; i < homePageSection.SectionID.Length; i++)
            {
                dt.Rows.Add(homePageSection.SectionID[i], i, homePageSection.MenuID, homePageSection.SectionName[i], homePageSection.Descriptions[i], homePageSection.AddedBy, homePageSection.AddedOn);
            }
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@TableData",dt)
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_ClientSiteHomepages_InsertUpdate]", param);

        }
        public async Task ClientSiteChildMenuUpdateOrder(ClientsiteMenuOrder objClientsiteMenuOrder)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID",objClientsiteMenuOrder.MenuGUID),
                new SQLParam("@OrderID",objClientsiteMenuOrder.NewOrderID),
                new SQLParam("@UpdatedOn", objClientsiteMenuOrder.UpdatedOn),
                new SQLParam("@UpdatedBy", objClientsiteMenuOrder.UpdatedBy)
            };
            // after changing the table, nabin delete all the childmenu table and sp          
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_ClientSiteMenuOrder_Update]", param);
        }
        #endregion
        #region Banner
        internal async Task<OutPutModel> InsertUpdateBannerContent(BannerMakeInfo objBannerMake)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@BannerID", objBannerMake.BannerID),
                new SQLParam("@LinkGUID", objBannerMake.LinkGUID),
                new SQLParam("@BannerName", objBannerMake.BannerName),
                new SQLParam("@Type", objBannerMake.Type),
                new SQLParam("@BannerImageDetailsJson", objBannerMake.BannerImageDetailsJson),
                new SQLParam("@Bannerhtml", objBannerMake.Bannerhtml),
                new SQLParam("@AddedBy", objBannerMake.AddedBy),
                new SQLParam("@AddedOn", objBannerMake.AddedOn)

            };
            var outputvalue = await new SQLGetAsync().ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_BannerContent_update]", param);
            return outputvalue;
        }
        internal async Task<BannerSectionPage> BannerContentList()
        {
            BannerSectionPage objBannerSectionPage = new BannerSectionPage();
            objBannerSectionPage.Bannermakelist = await new SQLGetListAsync().ExecuteAsListAsync<BannerMakeInfo>("[dbo].[usp_AppBannerContent_List]");
            return objBannerSectionPage;
        }
        internal async Task AppBannerDelete(BannerMakeInfo objBannerMake)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@BannerID", objBannerMake.BannerID),
                new SQLParam("@DeletedOn", objBannerMake.DeletedOn),
                new SQLParam("@DeletedBy", objBannerMake.DeletedBy),

            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppBanner_Delete]", param);
        }
        internal async Task<BannerMakeInfo> GetBannerByID(Guid BannerID)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@BannerID", BannerID)
            };
            BannerMakeInfo objBannerMake = await new SQLGetAsync().ExecuteAsObjectAsync<BannerMakeInfo>("[dbo].[usp_BannerContent_Select]", param);
            return objBannerMake;
        }
        internal async Task<OutPutModel> SectionAdd(HomePageSectionInfo objHomePageSectionInfo)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@SectionGUID", objHomePageSectionInfo.SectionGUID),
                new SQLParam("@Category", objHomePageSectionInfo.Category),
                new SQLParam("@SectionName", objHomePageSectionInfo.SectionName),
                new SQLParam("@Description", objHomePageSectionInfo.Description),
                new SQLParam("@AddedOn", objHomePageSectionInfo.AddedOn),
                new SQLParam("@AddedBy", objHomePageSectionInfo.AddedBy)
            };
            var outputvalue = await new SQLGetAsync().ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_SectionAdd_update]", param);
            return outputvalue;
        }
        #endregion
        #region Section
        public async Task<HomePageSectionInfo> SectionGetByGUID(Guid SectionGUID)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@SectionGUID", SectionGUID)
            };
            HomePageSectionInfo objWebsiteSectionInfo = await new SQLGetAsync()
                .ExecuteAsObjectAsync<HomePageSectionInfo>("[dbo].[usp_Section_SelectByGUID]", param);
            return objWebsiteSectionInfo;
        }
        public async Task<SummaryWebsiteSection> SectionList(FilterInfo objFilterInfo)
        {
            SummaryWebsiteSection objSummaryWebsiteSection = new();
            List<SQLParam> param = new()
            {
                new SQLParam("@Search", objFilterInfo.Search),
                new SQLParam("@Row", objFilterInfo.DRow),
                new SQLParam("@Fetch", objFilterInfo.DFetch)
            };
            objSummaryWebsiteSection.WebsiteSectionList = await new SQLGetListAsync()
                .ExecuteAsListAsync<HomePageSectionInfo>("[dbo].[usp_Section_List]", param);
            return objSummaryWebsiteSection;
        }
        public async Task<ClientPageSummary> SelectPageList(Guid MenuID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuGUID",MenuID)

            };
            DataSet ds;
            try
            {
                ds = await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_WebsiteHomepages_select]", param);

            }
            catch (Exception e)
            {
                throw e;
            }
            ClientPageSummary objMyModels = new ClientPageSummary();

            objMyModels.Sections = ds.Tables[0].DataTableToList<HomePageSectionInfo>();
            objMyModels.menudetail = ds.Tables[1].DataTableToList<MenuInfo>();
            objMyModels.Homelist = ds.Tables[2].DataTableToList<HomePageSectionInfo>();
            return objMyModels;
        }

        public async Task<IList<SiteInfo>> GetPageUrl(string url)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@url", url),
            };
            IList<SiteInfo> lstSiteInfo = await new SQLGetListAsync().ExecuteAsListAsync<SiteInfo>("[dbo].[usp_GetPageByurl]", param);
            return lstSiteInfo;
        }

        #endregion
    }
}
