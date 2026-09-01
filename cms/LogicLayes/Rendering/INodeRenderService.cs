using ModelEntities.CmsBuilder;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LogicLayes.Rendering
{
    public interface INodeRenderService
    {
        // Resolves a stored composition tree into a fully-expanded render tree:
        // data-bound repeats become real children and {{Field}} placeholders are
        // substituted, so the view layer does no data access.
        Task<List<RenderedNode>> ResolveAsync(CmsDocument document);
    }
}
