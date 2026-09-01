using System;
using System.Collections.Generic;
using System.Linq;

namespace LogicLayes.ContentSources
{
    public sealed class ContentSourceRegistry : IContentSourceRegistry
    {
        private readonly Dictionary<string, IContentSourceProvider> byType;

        public ContentSourceRegistry(IEnumerable<IContentSourceProvider> providers)
        {
            byType = providers.ToDictionary(p => p.SourceType, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlyList<IContentSourceProvider> GetAll() => byType.Values.ToList();

        public IContentSourceProvider GetByType(string sourceType)
        {
            if (string.IsNullOrEmpty(sourceType))
            {
                return null;
            }
            return byType.TryGetValue(sourceType, out var provider) ? provider : null;
        }
    }
}
