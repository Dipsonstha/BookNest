using LogicLayes.NodeCatalog;
using ModelEntities.CmsBuilder;
using System.Collections.Generic;
using System.Linq;

namespace CMSEngineV2.Tests.TestSupport
{
    // Structural invariants a stored CmsDocument must satisfy. There is no such
    // validator in production code - the engine trusts what the builder writes - so this
    // encodes the contract explicitly and lets the same checks run against fixtures and
    // against every real document in the database.
    public static class DocumentValidator
    {
        public sealed class Problem
        {
            public string Kind { get; set; }
            public string NodeId { get; set; }
            public string Detail { get; set; }
            public override string ToString() => $"{Kind} [{NodeId}] {Detail}";
        }

        public static List<Problem> Validate(CmsDocument document, INodeTypeCatalog catalog)
        {
            var problems = new List<Problem>();
            if (document == null)
            {
                problems.Add(new Problem { Kind = "NullDocument", Detail = "document was null" });
                return problems;
            }
            if (document.Root == null)
            {
                problems.Add(new Problem { Kind = "NullRoot", Detail = "Root collection was null" });
                return problems;
            }

            var seen = new HashSet<string>();
            foreach (var node in document.Root)
            {
                if (node != null && node.Type != CmsNodeType.Section)
                {
                    problems.Add(new Problem
                    {
                        Kind = "NonSectionAtRoot", NodeId = node.Id,
                        Detail = $"root node is '{node.Type}', only Section is valid at root"
                    });
                }
                Visit(node, parent: null, catalog, seen, problems, depth: 0);
            }
            return problems;
        }

        private static void Visit(CmsNode node, CmsNode parent, INodeTypeCatalog catalog,
            HashSet<string> seen, List<Problem> problems, int depth)
        {
            if (node == null)
            {
                problems.Add(new Problem { Kind = "NullNode", NodeId = parent?.Id, Detail = "null child" });
                return;
            }
            if (depth > 32)
            {
                problems.Add(new Problem { Kind = "TooDeep", NodeId = node.Id, Detail = "depth exceeds renderer limit of 32" });
                return;
            }
            if (string.IsNullOrWhiteSpace(node.Id))
            {
                problems.Add(new Problem { Kind = "MissingId", NodeId = "(blank)", Detail = $"{node.Type} has no id" });
            }
            else if (!seen.Add(node.Id))
            {
                problems.Add(new Problem { Kind = "DuplicateId", NodeId = node.Id, Detail = "id appears more than once" });
            }
            if (string.IsNullOrWhiteSpace(node.Type))
            {
                problems.Add(new Problem { Kind = "MissingType", NodeId = node.Id, Detail = "node has no type" });
            }
            else if (catalog.Get(node.Type) == null)
            {
                problems.Add(new Problem { Kind = "UnknownType", NodeId = node.Id, Detail = $"'{node.Type}' is not in the catalog" });
            }

            if (parent != null && !catalog.CanContain(parent.Type, node.Type))
            {
                problems.Add(new Problem
                {
                    Kind = "InvalidNesting", NodeId = node.Id,
                    Detail = $"'{node.Type}' is not allowed inside '{parent.Type}'"
                });
            }

            if (node.Children == null)
            {
                return;
            }
            foreach (var child in node.Children)
            {
                Visit(child, node, catalog, seen, problems, depth + 1);
            }
        }

        public static IEnumerable<CmsNode> Flatten(CmsDocument document)
        {
            if (document?.Root == null) { yield break; }
            foreach (var n in document.Root)
            {
                foreach (var d in Flatten(n)) { yield return d; }
            }
        }

        public static IEnumerable<CmsNode> Flatten(CmsNode node)
        {
            if (node == null) { yield break; }
            yield return node;
            if (node.Children == null) { yield break; }
            foreach (var c in node.Children)
            {
                foreach (var d in Flatten(c)) { yield return d; }
            }
        }
    }
}
