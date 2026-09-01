using DapperCrud.Data;
using ModelEntities.EmailTemplateEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.Email
{
    public class EmailServices : IEmailServices
    {
        public CrudService<EmailTemplateInfo> EmailCrudService { get; set; }=new CrudService<EmailTemplateInfo>();
    }
}
