using DapperCrud.Data;
using ModelEntities.CommonEntities;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services.Message
{
    public class MessageServices: IMessageServices
    {
        public CrudService<AppMessageInfo> AppMessageCrudService { get; set; } = new CrudService<AppMessageInfo>();
    }
}
