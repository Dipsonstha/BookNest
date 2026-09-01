using DapperCrud.Data;
using ModelEntities.CmsBuilder;

namespace LogicLayes.CmsBuilder
{
    public sealed class CmsBuilderService : ICmsBuilderService
    {
        public CrudService<CmsPageInfo> Pages { get; } = new CrudService<CmsPageInfo>();
    }
}
