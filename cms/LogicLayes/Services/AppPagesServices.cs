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
    public class AppPagesServices : IAppPagesService
    {
        public CrudService<AppPagesInfo> AppPagesCrudService { get; set; } = new CrudService<AppPagesInfo>();
        public CrudService<Blog> AppBlogCrudService { get; set; } = new ();

        
    }
}
