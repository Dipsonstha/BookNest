using DapperCrud.Components;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DapperCrud.Components.Pagination
{
    [ViewComponent(Name = "Pagination")]
    public class PaginationClientViewComponent : KachuwaViewComponent
    {
        public PaginationClientViewComponent()
        {

        }

        public async Task<IViewComponentResult> InvokeAsync(Pager pager)
        {
            return View(pager);
        }

        public override string DisplayName { get; } = "Kachuwa Pagination";
        public override bool IsVisibleOnUI { get; } = false;
    }
}
