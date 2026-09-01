using System.Collections.Generic;
using System.Threading.Tasks;

namespace LogicLayes.ContentSources
{
    public interface IContentSourceProvider
    {
        // Key stored in CmsSection.ContentSourceType, e.g. "Manual", "Reviews", "Members".
        string SourceType { get; }
        string DisplayName { get; }
        IReadOnlyList<ContentFieldDescriptor> GetAvailableFields();
        Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query);
    }
}
