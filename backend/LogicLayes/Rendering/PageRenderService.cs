using DapperCrud.Data;
using LogicLayes.Branding;
using LogicLayes.CmsBuilder;
using LogicLayes.DesignSystem;
using Microsoft.Extensions.Logging;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.Rendering
{
    public sealed class PageRenderService : IPageRenderService
    {
        private readonly IBrandingService brandingService;
        private readonly IThemeService themeService;
        private readonly ICmsDocumentService documentService;
        private readonly INodeRenderService nodeRenderService;
        private readonly INodeStyleCompiler styleCompiler;
        private readonly ILogger<PageRenderService> logger;
        private readonly CrudService<CmsPageInfo> pageCrudService = new CrudService<CmsPageInfo>();

        public PageRenderService(
            IBrandingService brandingService,
            IThemeService themeService,
            ICmsDocumentService documentService,
            INodeRenderService nodeRenderService,
            INodeStyleCompiler styleCompiler,
            ILogger<PageRenderService> logger)
        {
            this.brandingService = brandingService;
            this.themeService = themeService;
            this.documentService = documentService;
            this.nodeRenderService = nodeRenderService;
            this.styleCompiler = styleCompiler;
            this.logger = logger;
        }

        public async Task<PageRenderModel> RenderPageAsync(string slug)
        {
            var page = await pageCrudService.GetAsync(
                "Where Slug=@Slug AND IsDeleted=0 AND Status=@Status",
                new { Slug = slug, Status = CmsPageStatus.Published });
            if (page == null)
            {
                return null;
            }
            return await BuildRenderModelAsync(page, editable: false);
        }

        public async Task<PageRenderModel> RenderHomePageAsync()
        {
            var page = await pageCrudService.GetAsync(
                "Where PageType=@PageType AND IsDeleted=0 AND Status=@Status Order by AddedOn desc",
                new { PageType = "Home", Status = CmsPageStatus.Published });
            if (page == null)
            {
                return null;
            }
            return await BuildRenderModelAsync(page, editable: false);
        }

        public async Task<PageRenderModel> RenderPageByIdAsync(Guid pageId, bool editable = false)
        {
            var page = await pageCrudService.GetAsync("Where PageID=@PageID AND IsDeleted=0", new { PageID = pageId });
            if (page == null)
            {
                return null;
            }
            return await BuildRenderModelAsync(page, editable);
        }

        private async Task<PageRenderModel> BuildRenderModelAsync(CmsPageInfo page, bool editable)
        {
            var model = new PageRenderModel
            {
                Page = page,
                Editable = editable,
                Branding = await brandingService.GetSiteInfoAsync(),
                Theme = await themeService.GetActiveThemeAsync(),
            };

            // The composition document is the only rendering source. A page that has no
            // document yet (e.g. created but never opened in the builder) simply renders
            // no content rather than falling back to anything.
            var document = await documentService.GetDocumentAsync(page.PageID);
            model.Nodes = document != null
                ? await nodeRenderService.ResolveAsync(document)
                : new List<RenderedNode>();

            // Assigns each node its generated class and produces the rules they need.
            model.GeneratedCss = styleCompiler.Compile(model.Nodes);

            return model;
        }
    }
}
