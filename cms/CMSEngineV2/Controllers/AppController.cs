using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    public class AppsController : Controller
    {
        public IActionResult unauthorize()
        {
            return View();
        }
    }
}
