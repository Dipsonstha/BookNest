using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.AppPageSeoEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Supports.callviewComponent
{
    public class NavigationViewComponent: ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync(Guid AppPageSeoGuid)
        {
            AppPageSeoInfo objAppPageSeo = await new AppPageSeoController().AppPageSeoGetByIDAsync(AppPageSeoGuid);
            return View("_addSeo", objAppPageSeo);
        }
    }
}
