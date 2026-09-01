using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.EmailTemplateEntities;
using ModelEntities.PageListing;
using System;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public sealed class AppEmailTemplateController
    {
        public async Task AddEmailTemplate(EmailTemplateInfo objEmailTemplateInfo, Guid UserID)
        {
            objEmailTemplateInfo.AddedBy = UserID;
            await new EmailTemplateDataProvider().AddEmailTemplate(objEmailTemplateInfo);
        }
        public async Task<SummaryEmailTemplate> GetEmailTemplateList(SummaryEmailTemplate objSummeryEmailTemplate)
        {
            var lst = await new EmailTemplateDataProvider().GetEmailTemplateList(objSummeryEmailTemplate.Filter);
            objSummeryEmailTemplate.Page = new PageListed<EmailTemplateInfo>(lst, objSummeryEmailTemplate.Filter.Row, objSummeryEmailTemplate.Filter.Fetch).CreateListForView();

            objSummeryEmailTemplate.Paging.HasNextPage = objSummeryEmailTemplate.Page.HasNextPage;
            objSummeryEmailTemplate.Paging.HasPreviousPage = objSummeryEmailTemplate.Page.HasPreviousPage;
            objSummeryEmailTemplate.Paging.Next = objSummeryEmailTemplate.Page.Next;
            objSummeryEmailTemplate.Paging.Prev = objSummeryEmailTemplate.Page.Prev;


            return objSummeryEmailTemplate;
        }
        public async Task<EmailTemplateInfo> GetEmailTemplateByID(int tempLateId)
        {
            return await new EmailTemplateDataProvider().GetEmailTemplateByID(tempLateId);
        }
        public async Task DeleteEmailTemplate(DeleteModelInfo objDeleteInfo, Guid UserID)
        {
            objDeleteInfo.DeletedBy = UserID;
            await new EmailTemplateDataProvider().DeleteRole(objDeleteInfo);
        }
    }
}
