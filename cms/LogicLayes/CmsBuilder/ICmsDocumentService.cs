using ModelEntities.CmsBuilder;
using System;
using System.Threading.Tasks;

namespace LogicLayes.CmsBuilder
{
    public interface ICmsDocumentService
    {
        // The page's stored composition tree, or null if it has none yet.
        Task<CmsDocument> GetDocumentAsync(Guid pageId);

        // Returns the stored document, or migrates one from the page's legacy
        // CmsSection rows (without persisting) so callers always get a tree.
        Task<CmsDocument> GetOrBuildDocumentAsync(Guid pageId);

        Task SaveDocumentAsync(Guid pageId, CmsDocument document);

        // One-time migration for a page: convert its CmsSection rows to a document
        // and persist it. No-op if the page already has one.
        Task<CmsDocument> EnsureDocumentAsync(Guid pageId);

        // Total root-level Section nodes across every page's document. Used for the
        // admin dashboard's "Page Sections" figure.
        Task<int> CountRootSectionsAsync();
    }
}
