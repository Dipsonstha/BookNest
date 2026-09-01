using CMSEngineV2.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace CMSEngineV2.Controllers
{
    /// <summary>
    /// Minimal error endpoints. The public website is served by PageController via the
    /// generic Website Builder (CmsPage.DocumentJson); this controller only hosts the
    /// app-wide error/not-found views.
    /// </summary>
    public class HomeController : Controller
    {
        [Route("/home/error")]
        public IActionResult Error()
        {
            return View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        [Route("/home/pagenotfound")]
        public IActionResult PageNotFound()
        {
            Response.StatusCode = 404;
            return View("~/Views/Shared/NotFound.cshtml");
        }
    }
}
