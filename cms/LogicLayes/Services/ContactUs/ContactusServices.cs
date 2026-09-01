using DapperCrud.Data;
using ModelEntities.EmailTemplateEntities;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.ContactUs
{
    public sealed class ContactusServices : IContactusservices
    {
      public CrudService<ContactusInfo> ContactusCrudService { get; set; } = new CrudService<ContactusInfo>();
    }
}
