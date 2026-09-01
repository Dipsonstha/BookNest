using LogicLayes.ContentSources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Tests.TestSupport
{
    // An in-memory content source, so renderer tests exercise data binding without a
    // database and can force edge cases (empty source, throwing source) that the real
    // providers cannot be made to produce on demand.
    public sealed class FakeContentSourceProvider : IContentSourceProvider
    {
        private readonly List<ContentItem> items;
        private readonly List<ContentFieldDescriptor> fields;

        public bool Throws { get; set; }
        public ContentSourceQuery LastQuery { get; private set; }

        public FakeContentSourceProvider(string sourceType, IEnumerable<string> fieldNames,
            IEnumerable<Dictionary<string, object>> rows)
        {
            SourceType = sourceType;
            DisplayName = sourceType;
            fields = fieldNames.Select(f => new ContentFieldDescriptor
            {
                FieldName = f, DisplayName = f, FieldType = ContentFieldType.Text
            }).ToList();
            items = rows.Select(r => new ContentItem { Values = new Dictionary<string, object>(r) }).ToList();
        }

        public string SourceType { get; }
        public string DisplayName { get; }

        public IReadOnlyList<ContentFieldDescriptor> GetAvailableFields() => fields;

        public Task<IReadOnlyList<ContentItem>> GetItemsAsync(ContentSourceQuery query)
        {
            LastQuery = query;
            if (Throws)
            {
                throw new InvalidOperationException("content source failure");
            }
            return Task.FromResult<IReadOnlyList<ContentItem>>(items.Take(query.ItemCount).ToList());
        }
    }

    public sealed class FakeRegistry : IContentSourceRegistry
    {
        private readonly Dictionary<string, IContentSourceProvider> byType;

        public FakeRegistry(params IContentSourceProvider[] providers)
        {
            byType = providers.ToDictionary(p => p.SourceType, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlyList<IContentSourceProvider> GetAll() => byType.Values.ToList();

        public IContentSourceProvider GetByType(string sourceType)
        {
            if (string.IsNullOrEmpty(sourceType)) { return null; }
            return byType.TryGetValue(sourceType, out var p) ? p : null;
        }
    }
}
