using DapperCrud.Data;
using ModelEntities.EmailTemplateEntities;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.Email
{
    public interface IEmailServices
    {
        CrudService<EmailTemplateInfo> EmailCrudService { get; set; }
    }
}
