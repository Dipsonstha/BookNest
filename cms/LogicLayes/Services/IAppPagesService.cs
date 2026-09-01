using DapperCrud.Data;
using ModelEntities.BlogEntities;
using ModelEntities.WebClientMenuInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services
{
    public interface IAppPagesService
    {
        CrudService<AppPagesInfo> AppPagesCrudService { get; set; }
        CrudService<Blog> AppBlogCrudService { get; set; }


    }
}
