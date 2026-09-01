using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace LogicLayes.ContentSources
{
    // Shared helper for content-source providers: turns a typed entity into the generic
    // Dictionary<string,object> shape IContentSourceProvider.GetItemsAsync returns, restricted
    // to the fields the provider actually advertises via GetAvailableFields().
    internal static class ContentSourceReflectionHelper
    {
        public static ContentItem ToContentItem(object entity, IReadOnlyList<ContentFieldDescriptor> fields)
        {
            var item = new ContentItem();
            if (entity == null)
            {
                return item;
            }
            var type = entity.GetType();
            foreach (var field in fields)
            {
                var prop = type.GetProperty(field.FieldName, BindingFlags.Public | BindingFlags.Instance);
                item.Values[field.FieldName] = prop?.GetValue(entity);
            }
            return item;
        }

        // Applies query.SortBy only if it matches one of the provider's own field names,
        // preventing DisplayRulesJson (admin-authored JSON) from injecting arbitrary ORDER BY input.
        public static IEnumerable<T> ApplySort<T>(IEnumerable<T> items, ContentSourceQuery query, IReadOnlyList<ContentFieldDescriptor> fields)
        {
            if (string.IsNullOrEmpty(query.SortBy) || fields.All(f => f.FieldName != query.SortBy))
            {
                return items;
            }
            var prop = typeof(T).GetProperty(query.SortBy, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null)
            {
                return items;
            }
            return query.SortDescending
                ? items.OrderByDescending(x => prop.GetValue(x))
                : items.OrderBy(x => prop.GetValue(x));
        }
    }
}
