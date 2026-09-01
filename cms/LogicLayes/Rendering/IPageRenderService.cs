using ModelEntities.CmsBuilder;
using System;
using System.Threading.Tasks;

namespace LogicLayes.Rendering
{
    public interface IPageRenderService
    {
        // Public path: only resolves pages with Status == Published.
        Task<PageRenderModel> RenderPageAsync(string slug);

        // Public site root: the most recent Published page with PageType == "Home".
        Task<PageRenderModel> RenderHomePageAsync();

        // Admin preview: same resolution/section pipeline, ignores the publish gate.
        // editable=true enables the Builder's click-to-select wiring on the rendered sections.
        Task<PageRenderModel> RenderPageByIdAsync(Guid pageId, bool editable = false);
    }
}
