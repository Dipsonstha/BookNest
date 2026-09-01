using System.Collections.Generic;

namespace ModelEntities.CmsBuilder
{
    // The whole composition tree for one page, persisted as CmsPage.DocumentJson.
    // Storing it as a single document (rather than a row per node) makes a save
    // atomic, makes undo/redo a snapshot, and makes draft/published two documents.
    public class CmsDocument
    {
        // Bumped only if the node shape changes in a way that needs migrating.
        public int SchemaVersion { get; set; } = 1;

        // Top-level nodes, normally all of Type "Section".
        public List<CmsNode> Root { get; set; } = new List<CmsNode>();
    }
}
