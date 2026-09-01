using DapperCrud.Data;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using ModelEntities.SystemManageModel;
using DapperCrud.Extension;
using CommonServices.DataHandling;
using ModelEntities.BlogEntities;

namespace ServicesLayers.AppPageServices
{
    public sealed class AppPageService : IAppPageService
    {
        public CrudService<AppPagesInfo> AppPagesInfoServices { get; set; } = new CrudService<AppPagesInfo>();
        public CrudService<OurClientsInfo> OurClientsCrudService { get; set; } = new();
        public CrudService<AppMembersInfo> AppMembersCrudService { get; set; } = new();

        public CrudService<AppEventInfo> AppEventInfoCrudService { get; set; } = new();
        public CrudService<AppReviewInfo> AppReviewInfoCrudService { get; set; } = new();

        public async Task AddUpdateMember(AppMembersInfo objAppMembersInfo)
        {

            objAppMembersInfo.SocialMedia = new AppJson().Serialize(objAppMembersInfo.SocialMediaList);
            objAppMembersInfo.AutoFill();
            if (objAppMembersInfo.AppMemberID == Guid.Empty)
            {
                await AppMembersCrudService.InsertGuidAsync(objAppMembersInfo);
            }
            else
            {
                await AppMembersCrudService.UpdateAsync(objAppMembersInfo);
            }
        }


        //public PageSummary GetPageList(PageSummary objPageSummary)
        //{

        //    objPageSummary.ListPage = AppPagesInfoServices.GetListPaged(
        //        objPageSummary.Filter.Row, objPageSummary.Filter.Fetch, objPageSummary.Filter.Fetch,
        //        "Where Title like @Query and IsDeleted=@IsDeleted",
        //        "Addedon desc");
        //    /// please get the paginate feature from kachuwa framework.



        //}
        //public async Task<IEnumerable<BuildingRequirement>> GetBuildingRequirementsList(int page, int limit, string query)
        //{
        //    var dbFactory = DbFactoryProvider.GetFactory();
        //    using (var db = (DbConnection)dbFactory.GetConnection())
        //    {
        //        await db.OpenAsync();
        //        return await db.QueryAsync<BuildingRequirement>("[dbo].[usp_BuildingRequirement_List]",
        //            new { Page = page, Limit = limit, Query = query }, commandType: CommandType.StoredProcedure);
        //    }
        //}



    }
}
