using ModelEntities.CommonEntities;
using ModelEntities.EmailTemplateEntities;
using ModelEntities.Users;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class EmailTemplateDataProvider : ConnectionDataProvider
    {

        public async Task AddEmailTemplate(EmailTemplateInfo objEmailTemplateInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@TemplateID", objEmailTemplateInfo.TemplateID),
                new SQLParam("@TemplateName", objEmailTemplateInfo.TemplateName),
                new SQLParam("@TemplateType", objEmailTemplateInfo.TemplateType),
                new SQLParam("@Template", objEmailTemplateInfo.Template),
                new SQLParam("@EmailSubject", objEmailTemplateInfo.EmailSubject),
                new SQLParam("@AddedOn", objEmailTemplateInfo.AddedOn),
                new SQLParam("@AddedBy", objEmailTemplateInfo.AddedBy),
            };
            await new SQLGetAsync()
                .ExecuteAsObjectAsync<EmailTemplateInfo>("[dbo].[usp_Emailtemplate_Insert]", param);
        }
        public async Task<IList<EmailTemplateInfo>> GetEmailTemplateList(FilterInfo Filter)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@Search", Filter.Search),
                new SQLParam("@Row", Filter.Row),
                new SQLParam("@Fetch", Filter.Fetch),
            };
            return await new SQLGetListAsync().ExecuteAsListAsync<EmailTemplateInfo>("[dbo].[usp_Emailtemplate_List]", param);
        }
        public async Task<EmailTemplateInfo> GetEmailTemplateByID(int templateId)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@templateId", templateId),
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<EmailTemplateInfo>("[dbo].[usp_EmailTemplate_Select]", param);
        }

        public async Task DeleteRole(DeleteModelInfo objDeleteInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@TemplateID", objDeleteInfo.DeletedID),
                new SQLParam("@DeletedBy", objDeleteInfo.DeletedBy),
                new SQLParam("@DeletedOn", objDeleteInfo.DeletedOn),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_Emailtemplate_Deleted]", param);
        }

    }
}
