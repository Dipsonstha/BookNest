using DapperCrud.Data;
using ModelEntities.BlogEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Text;

namespace ServicesLayers.AppPageServices
{
    public interface IAppPageService
    {
        CrudService<AppPagesInfo> AppPagesInfoServices { get; set; }
         CrudService<OurClientsInfo> OurClientsCrudService { get; set; }
         CrudService<AppMembersInfo> AppMembersCrudService { get; set; }
        CrudService<AppEventInfo> AppEventInfoCrudService { get; set; }
        CrudService<AppReviewInfo> AppReviewInfoCrudService { get; set; }

        Task AddUpdateMember(AppMembersInfo objAppMembersInfo);

    }
}
