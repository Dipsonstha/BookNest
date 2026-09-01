using LogicLayes.Rendering;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    // Public, anonymous rendering route. Renders a page from its composition
    // document (CmsPage.DocumentJson), independent of the [Authorize] admin pipeline.
    public class PageController : Controller
    {
        private readonly IPageRenderService renderService;

        public PageController(IPageRenderService renderService)
        {
            this.renderService = renderService;
        }

        // Site root: renders whichever Published page is marked PageType "Home".
        [HttpGet("/")]
        public async Task<IActionResult> Home()
        {
            var model = await renderService.RenderHomePageAsync();
            if (model?.Page == null)
            {
                return View("NoHomePage");
            }
            return View("Index", model);
        }

        [HttpGet("/page/{slug}")]
        public async Task<IActionResult> Index(string slug)
        {
            var model = await renderService.RenderPageAsync(slug);
            if (model?.Page == null)
            {
                return NotFound();
            }
            return View(model);
        }
    }
}
