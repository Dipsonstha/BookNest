using System.Collections.Generic;

namespace LogicLayes.ContentSources
{
    public interface IContentSourceRegistry
    {
        IReadOnlyList<IContentSourceProvider> GetAll();
        IContentSourceProvider GetByType(string sourceType);
    }
}
