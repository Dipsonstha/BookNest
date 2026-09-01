using DapperCrud.Data;
using ModelEntities.SystemManageModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.ContentSources.Providers
{
    // Wraps the existing Gallery table read-only - no schema change, no write path.
    public sealed class GalleryContentSourceProvider : IContentSourceProvider
    {
        private static readonly List<ContentFieldDescriptor> Fields = new List<ContentFieldDescriptor>
        {
            new ContentFieldDescriptor { FieldName = "GalleryName", DisplayName = "Name", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "Image", DisplayName = "Image", FieldType = ContentFieldType.Image },
            new ContentFieldDescriptor { FieldName = "CoverImage", DisplayName = "Cover Image", FieldType = ContentFieldType.Image },
            new ContentFieldDescriptor { FieldName = "Category", DisplayName = "Category", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "DisplayOrder", DisplayName = "Display Order", FieldType = ContentFieldType.Number },
        };

        public string SourceType => "Gallery";
        public string DisplayName => "Gallery";

        public IReadOnlyList<ContentFieldDescriptor> GetAvailableFields() => Fields;

        public async Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query)
        {
            var crud = new CrudService<GalleryInfo>();
            var list = await crud.GetListAsync("Where IsDeleted=0 AND IsActive=1", null);
            var sorted = ContentSourceReflectionHelper.ApplySort(list, query, Fields);
            return sorted.Take(query.ItemCount)
                .Select(x => ContentSourceReflectionHelper.ToContentItem(x, Fields))
                .ToList();
        }
    }
}
