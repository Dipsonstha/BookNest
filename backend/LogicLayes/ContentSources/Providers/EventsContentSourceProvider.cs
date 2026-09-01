using DapperCrud.Data;
using ModelEntities.BlogEntities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.ContentSources.Providers
{
    // Wraps the existing AppEvent table read-only - no schema change, no write path.
    public sealed class EventsContentSourceProvider : IContentSourceProvider
    {
        private static readonly List<ContentFieldDescriptor> Fields = new List<ContentFieldDescriptor>
        {
            new ContentFieldDescriptor { FieldName = "EventName", DisplayName = "Event Name", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "Details", DisplayName = "Details", FieldType = ContentFieldType.RichText },
            new ContentFieldDescriptor { FieldName = "Location", DisplayName = "Location", FieldType = ContentFieldType.Text },
            new ContentFieldDescriptor { FieldName = "EventDate", DisplayName = "Event Date", FieldType = ContentFieldType.Date },
            new ContentFieldDescriptor { FieldName = "OrderNo", DisplayName = "Order No", FieldType = ContentFieldType.Number },
        };

        public string SourceType => "Events";
        public string DisplayName => "Events";

        public IReadOnlyList<ContentFieldDescriptor> GetAvailableFields() => Fields;

        public async Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query)
        {
            var crud = new CrudService<AppEventInfo>();
            var list = await crud.GetListAsync("Where IsDeleted=0 AND IsActive=1", null);
            var sorted = ContentSourceReflectionHelper.ApplySort(list, query, Fields);
            return sorted.Take(query.ItemCount)
                .Select(x => ContentSourceReflectionHelper.ToContentItem(x, Fields))
                .ToList();
        }
    }
}
