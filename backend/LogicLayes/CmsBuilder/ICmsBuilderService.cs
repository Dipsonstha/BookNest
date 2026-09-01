using DapperCrud.Data;
using ModelEntities.CmsBuilder;

namespace LogicLayes.CmsBuilder
{
    // Page-level CRUD for the builder. A page's structure lives in its composition
    // document (see ICmsDocumentService), not here.
    public interface ICmsBuilderService
    {
        CrudService<CmsPageInfo> Pages { get; }
    }
}
