using ModelEntities.CmsBuilder;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LogicLayes.ContentSources.Providers
{
    // Listed in the registry only so "Manual" appears alongside real data sources in the
    // AddSection UI. PageRenderService never calls GetItemsAsync for a Manual section - it
    // reads ManualContentJson directly instead.
    public sealed class ManualContentSourceProvider : IContentSourceProvider
    {
        public string SourceType => CmsContentSourceType.Manual;
        public string DisplayName => "Manual Content";

        public IReadOnlyList<ContentFieldDescriptor> GetAvailableFields() => new List<ContentFieldDescriptor>();

        public Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query)
        {
            return Task.FromResult<IReadOnlyList<ContentItem>>(new List<ContentItem>());
        }
    }
}
