using CMSEngineV2.Repos;
using DapperCrud.Extension;
using LogicLayes.Branding;
using LogicLayes.CmsBuilder;
using LogicLayes.ContentSources;
using LogicLayes.NodeCatalog;
using LogicLayes.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.CmsBuilder;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    [Authorize]
    public class CmsBuilderController : BaseController
    {
        private readonly ICmsBuilderService cmsBuilderService;
        private readonly IPageRenderService pageRenderService;
        private readonly IContentSourceRegistry contentSourceRegistry;
        private readonly IBrandingService brandingService;
        private readonly ICmsDocumentService documentService;
        private readonly INodeTypeCatalog nodeTypeCatalog;

        public CmsBuilderController(
            ICheckPermission checkPermission,
            ICmsBuilderService cmsBuilderService,
            IPageRenderService pageRenderService,
            IContentSourceRegistry contentSourceRegistry,
            IBrandingService brandingService,
            ICmsDocumentService documentService,
            INodeTypeCatalog nodeTypeCatalog) : base(checkPermission)
        {
            this.cmsBuilderService = cmsBuilderService;
            this.pageRenderService = pageRenderService;
            this.contentSourceRegistry = contentSourceRegistry;
            this.brandingService = brandingService;
            this.documentService = documentService;
            this.nodeTypeCatalog = nodeTypeCatalog;
        }

        #region Page
        [HttpGet]
        public async Task<IActionResult> PageList(CmsPageSummary summary)
        {
            summary.ListPages = await cmsBuilderService.Pages.GetListPagedAsync(
                summary.Filter.DRow, summary.Filter.DFetch,
                "Where IsDeleted=0 AND (@search is null OR Title like @search)", "AddedOn desc",
                new { search = "%" + summary.Filter.Search + "%" });
            return View(summary);
        }

        [HttpGet]
        public async Task<IActionResult> AddPage(Guid pageId)
        {
            CmsPageInfo page = new CmsPageInfo();
            if (pageId != Guid.Empty)
            {
                page = await cmsBuilderService.Pages.GetAsync(pageId);
            }
            return View(page);
        }

        [HttpPost]
        public async Task<IActionResult> AddPage(CmsPageInfo page)
        {
            if (!ModelState.IsValid)
            {
                return View(page);
            }
            var existingBySlug = await cmsBuilderService.Pages.GetAsync(
                "Where Slug=@Slug AND IsDeleted=0 AND PageID<>@PageID", new { page.Slug, page.PageID });
            if (existingBySlug != null)
            {
                ModelState.AddModelError("Slug", "Slug is already in use.");
                return View(page);
            }
            page.AutoFill();
            if (page.PageID == Guid.Empty)
            {
                await cmsBuilderService.Pages.InsertGuidAsync(page);
                SetMessage("Page Added SuccessFully", true);
            }
            else
            {
                await cmsBuilderService.Pages.UpdateAsync(page);
                SetMessage("Page updated SuccessFully", true);
            }
            if (Request.Form["returnToBuilder"] == "true")
            {
                return RedirectToAction("Builder", new { pageId = page.PageID });
            }
            return RedirectToAction("PageList");
        }

        [HttpGet]
        public IActionResult DeletePage()
        {
            ViewBag.Title = "Delete Page";
            return PartialView("_delete");
        }

        [HttpPost]
        public async Task<IActionResult> DeletePage([FromBody] DeleteModelInfo deleteModelInfo)
        {
            if (deleteModelInfo == null || deleteModelInfo.DeletedGuidID == Guid.Empty)
            {
                ViewBag.Title = "Unable to delete Page";
                return PartialView("_deleteunsuccess");
            }
            ViewBag.Title = "Delete Page";
            deleteModelInfo.AutoFill();
            await cmsBuilderService.Pages.UpdateAsDeleted(deleteModelInfo.DeletedGuidID, deleteModelInfo.DeletedBy);
            SetMessage("Page deleted SuccessFully", true);
            return PartialView("_deleteSuccess");
        }

        [HttpGet]
        public async Task<IActionResult> Preview(Guid pageId, bool editable = false)
        {
            var model = await pageRenderService.RenderPageByIdAsync(pageId, editable);
            if (model?.Page == null)
            {
                return NotFound();
            }
            return View("~/Views/Page/Index.cshtml", model);
        }

        [HttpGet]
        public async Task<IActionResult> Builder(Guid pageId)
        {
            var page = await cmsBuilderService.Pages.GetAsync(pageId);
            if (page == null)
            {
                return NotFound();
            }

            // The canvas edits a document, so guarantee one exists. This converts a
            // legacy section-only page the first time it is opened in the builder.
            // Writing during a GET is deliberate here: it is idempotent, this action is
            // [Authorize]d, and the builder cannot function without a document.
            var document = await documentService.EnsureDocumentAsync(pageId);

            var viewModel = new BuilderViewModel
            {
                Page = page,
                AllPages = (await cmsBuilderService.Pages.GetListAsync("Where IsDeleted=0", null)).ToList(),
                Branding = await brandingService.GetSiteInfoAsync(),
                Document = document,
            };

            ViewBag.ContentSources = contentSourceRegistry.GetAll();
            ViewBag.NodeTypes = nodeTypeCatalog.GetAll();
            return View(viewModel);
        }
        #endregion

        #region Composition document (node engine)
        // Read-only view of the stored tree, for verifying a conversion.
        [HttpGet]
        public async Task<IActionResult> PageDocument(Guid pageId)
        {
            var document = await documentService.GetOrBuildDocumentAsync(pageId);
            return Json(document);
        }

        // Persists a whole tree in one write. The builder canvas will post the entire
        // document after any structural edit (add/move/nest/delete), which is what
        // makes a save atomic and undo/redo a snapshot rather than a change log.
        [HttpPost]
        public async Task<IActionResult> SaveDocument(Guid pageId, [FromBody] CmsDocument document)
        {
            if (document == null)
            {
                return BadRequest("Document was missing or could not be parsed.");
            }
            await documentService.SaveDocumentAsync(pageId, document);
            return Ok();
        }
        #endregion

        #region ContentSourceFields (AJAX for the builder's data-binding panel)
        [HttpGet]
        public IActionResult ContentSourceFields(string sourceType)
        {
            var provider = contentSourceRegistry.GetByType(sourceType);
            var fields = provider?.GetAvailableFields() ?? new System.Collections.Generic.List<ContentFieldDescriptor>();
            return Json(fields.Select(f => new { f.FieldName, f.DisplayName }));
        }
        #endregion
    }
}
