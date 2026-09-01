using DapperCrud.Components;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DapperCrud.Components.PaginationClient
{
    [ViewComponent(Name = "PaginationClient")]
    public class PaginationClientsViewComponent : KachuwaViewComponent
    {
        public PaginationClientsViewComponent()
        {

        }

        public async Task<IViewComponentResult> InvokeAsync(ClientPager pager)
        {
            return View(pager);
        }

        public override string DisplayName { get; } = "Pagination";
        public override bool IsVisibleOnUI { get; } = false;
    }
}
