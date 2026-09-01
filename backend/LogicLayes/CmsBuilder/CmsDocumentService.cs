using CommonServices.DataHandling;
using DapperCrud.Data;
using DapperCrud.Extension;
using ModelEntities.CmsBuilder;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace LogicLayes.CmsBuilder
{
    public sealed class CmsDocumentService : ICmsDocumentService
    {
        private readonly CrudService<CmsPageInfo> pages = new CrudService<CmsPageInfo>();
        private readonly CrudService<CmsSectionInfo> sections = new CrudService<CmsSectionInfo>();

        public async Task<CmsDocument> GetDocumentAsync(Guid pageId)
        {
            var page = await pages.GetAsync("Where PageID=@PageID AND IsDeleted=0", new { PageID = pageId });
            if (page == null || string.IsNullOrWhiteSpace(page.DocumentJson))
            {
                return null;
            }
            return await new AppJson().Deserialize<CmsDocument>(page.DocumentJson);
        }

        public async Task<CmsDocument> GetOrBuildDocumentAsync(Guid pageId)
        {
            var stored = await GetDocumentAsync(pageId);
            if (stored != null)
            {
                return stored;
            }
            return await BuildFromSectionsAsync(pageId);
        }

        public async Task SaveDocumentAsync(Guid pageId, CmsDocument document)
        {
            // Load-then-update, the pattern used throughout this codebase. The
            // condition-based UpdateAsync overload can't be used here: QueryBuilder.Update
            // requires a [Key] on the passed object and only forwards the condition's
            // parameters, so an anonymous { DocumentJson } patch would emit
            // "set DocumentJson=@DocumentJson" with that parameter never supplied.
            var page = await pages.GetAsync("Where PageID=@PageID AND IsDeleted=0", new { PageID = pageId });
            if (page == null)
            {
                return;
            }
            page.DocumentJson = new AppJson().Serialize(document ?? new CmsDocument());
            page.AutoFill();
            await pages.UpdateAsync(page);
        }

        public async Task<CmsDocument> EnsureDocumentAsync(Guid pageId)
        {
            var stored = await GetDocumentAsync(pageId);
            if (stored != null)
            {
                return stored;
            }
            var built = await BuildFromSectionsAsync(pageId);
            await SaveDocumentAsync(pageId, built);
            return built;
        }

        public async Task<int> CountRootSectionsAsync()
        {
            // Counted in SQL via OPENJSON so the dashboard never pulls every document
            // into memory. Property names are PascalCase because documents are written
            // with AppJson's default serializer settings.
            return await new CrudService<int>().QueryAsync(
                @"SELECT COUNT(*)
                  FROM CmsPage p
                  CROSS APPLY OPENJSON(p.DocumentJson, '$.Root') r
                  WHERE p.IsDeleted = 0
                    AND ISJSON(p.DocumentJson) = 1
                    AND JSON_VALUE(r.value, '$.Type') = 'Section'");
        }

        // Migration only: lifts a page's legacy CmsSection rows into a document. Not part
        // of the rendering path - PageRenderService reads documents exclusively.
        private async Task<CmsDocument> BuildFromSectionsAsync(Guid pageId)
        {
            var rows = await sections.GetListAsync(
                "Where PageID=@PageID AND IsDeleted=0 AND IsActive=1", new { PageID = pageId });
            return await new CmsSectionToDocumentConverter().ConvertAsync(rows.OrderBy(s => s.OrderIndex));
        }
    }
}
