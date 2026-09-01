using DapperCrud.Data;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.Message
{
    public interface IMessageServices
    {
        CrudService<AppMessageInfo> AppMessageCrudService { get; set; }
    }
}
