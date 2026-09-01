using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class AppMessageController
    {
        public async Task AppMessageAddAsync(AppMessageInfo objAppMessage, Guid AddedBy)
        {
            objAppMessage.AddedBy = AddedBy;
            await new AppSettingsDataProvider().AppMessageAddAsync(objAppMessage);
        }
        public void AppMessageUpdate(AppMessageInfo objAppMessage)
        {
            AppSettingsDataProvider objAppMessageProvider = new();
            //objAppMessageProvider.AppMessageUpdate(objAppMessage);
        }
        public async Task<AppMessageInfo> AppMessageGetByIDAsync(Guid MessageID)
        {
            AppMessageInfo objInfo = await new AppSettingsDataProvider().AppMessageGetByIDAsync(MessageID);
            return objInfo;
        }
        public async Task<List<AppMessageInfo>> AppMessageActive(string CategoryID)
        {
            return await new AppSettingsDataProvider().AppMessageActiveAsync(CategoryID);
        }
        public async Task<MessageSummary> AppMessageGetListAsync(MessageSummary objMessageSummary)
        {
            List<AppMessageInfo> lstMessage = await new AppSettingsDataProvider().AppMessageGetList(objMessageSummary.Filter);
            objMessageSummary.Page = new PageListed<AppMessageInfo>(lstMessage, objMessageSummary.Filter.Row, objMessageSummary.Filter.Fetch).CreateListForView();

            objMessageSummary.Paging.HasNextPage = objMessageSummary.Page.HasNextPage;
            objMessageSummary.Paging.HasPreviousPage = objMessageSummary.Page.HasPreviousPage;
            objMessageSummary.Paging.Next = objMessageSummary.Page.Next;
            objMessageSummary.Paging.Prev = objMessageSummary.Page.Prev;

            return objMessageSummary;
        }
        public void AppMessageDeleteByID(DeleteModelInfo deleteModelInfo, Guid DeletedBy)
        {
            deleteModelInfo.DeletedBy = DeletedBy;
            new AppSettingsDataProvider().AppMessageDeleteByID(deleteModelInfo);
        }
    }
}
