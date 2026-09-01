using DapperCrud.Data;
using ModelEntities.SystemManageModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.ContentSources.Providers
{
    // Wraps the existing AppMembers table read-only - no schema change, no write path.
    public sealed class MembersContentSourceProvider : IContentSourceProvider
    {
        private static readonly List<ContentFieldDescriptor> Fields = new List<ContentFieldDescriptor>
        {
            new ContentFieldDescriptor { FieldName = "FullName", DisplayName = "Full Name", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "Position", DisplayName = "Position", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "Description", DisplayName = "Description", FieldType = ContentFieldType.RichText },
            new ContentFieldDescriptor { FieldName = "Photo", DisplayName = "Photo", FieldType = ContentFieldType.Image },
            new ContentFieldDescriptor { FieldName = "Category", DisplayName = "Category", FieldType = ContentFieldType.Text },
        };

        public string SourceType => "Members";
        public string DisplayName => "Members";

        public IReadOnlyList<ContentFieldDescriptor> GetAvailableFields() => Fields;

        public async Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query)
        {
            var crud = new CrudService<AppMembersInfo>();
            var list = await crud.GetListAsync("Where IsDeleted=0 AND IsActive=1", null);
            var sorted = ContentSourceReflectionHelper.ApplySort(list, query, Fields);
            return sorted.Take(query.ItemCount)
                .Select(x => ContentSourceReflectionHelper.ToContentItem(x, Fields))
                .ToList();
        }
    }
}
