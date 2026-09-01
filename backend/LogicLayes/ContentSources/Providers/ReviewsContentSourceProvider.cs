using DapperCrud.Data;
using ModelEntities.WebClientMenuInfo;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.ContentSources.Providers
{
    // Wraps the existing AppReview table read-only - no schema change, no write path.
    public sealed class ReviewsContentSourceProvider : IContentSourceProvider
    {
        private static readonly List<ContentFieldDescriptor> Fields = new List<ContentFieldDescriptor>
        {
            new ContentFieldDescriptor { FieldName = "Title", DisplayName = "Title", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "Description", DisplayName = "Description", FieldType = ContentFieldType.RichText },
            new ContentFieldDescriptor { FieldName = "Image", DisplayName = "Image", FieldType = ContentFieldType.Image },
            new ContentFieldDescriptor { FieldName = "Link", DisplayName = "Link", FieldType = ContentFieldType.Url },
            new ContentFieldDescriptor { FieldName = "OrderNo", DisplayName = "Order No", FieldType = ContentFieldType.Number },
        };

        public string SourceType => "Reviews";
        public string DisplayName => "Reviews";

        public IReadOnlyList<ContentFieldDescriptor> GetAvailableFields() => Fields;

        public async Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query)
        {
            var crud = new CrudService<AppReviewInfo>();
            var list = await crud.GetListAsync("Where IsDeleted=0 AND IsActive=1", null);
            var sorted = ContentSourceReflectionHelper.ApplySort(list, query, Fields);
            return sorted.Take(query.ItemCount)
                .Select(x => ContentSourceReflectionHelper.ToContentItem(x, Fields))
                .ToList();
        }
    }
}
