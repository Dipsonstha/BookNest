using DapperCrud.Data;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.ContactUs
{
    public interface IContactusservices
    {
        CrudService<ContactusInfo> ContactusCrudService { get; set; }
    }

}
