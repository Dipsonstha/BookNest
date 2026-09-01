using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;

namespace CMSEngineV2.Tests.TestSupport
{
    // Terse builders so a test's tree is readable at a glance.
    public static class Nodes
    {
        public static CmsNode Node(string type, string id = null, params CmsNode[] children)
        {
            var n = new CmsNode { Id = id ?? Guid.NewGuid().ToString(), Type = type };
            n.Children.AddRange(children);
            return n;
        }

        public static CmsNode Section(string id = null, params CmsNode[] children)
            => Node(CmsNodeType.Section, id, children);

        public static CmsNode Container(string id = null, params CmsNode[] children)
            => Node(CmsNodeType.Container, id, children);

        public static CmsNode Column(string id = null, params CmsNode[] children)
            => Node(CmsNodeType.Column, id, children);

        public static CmsNode Row(string id = null, params CmsNode[] children)
            => Node(CmsNodeType.Row, id, children);

        public static CmsNode Heading(string text, string id = null, string level = "h2")
        {
            var n = Node(CmsNodeType.Heading, id);
            n.Props["text"] = text;
            n.Props["level"] = level;
            return n;
        }

        public static CmsNode Text(string text, string id = null)
        {
            var n = Node(CmsNodeType.Text, id);
            n.Props["text"] = text;
            return n;
        }

        public static CmsNode Image(string src, string id = null)
        {
            var n = Node(CmsNodeType.Image, id);
            n.Props["src"] = src;
            return n;
        }

        public static CmsNode Bind(this CmsNode node, string sourceType, int itemCount = 6,
            string sortBy = null, bool sortDescending = false)
        {
            node.DataBinding = new NodeDataBinding
            {
                SourceType = sourceType, Repeat = true, ItemCount = itemCount,
                SortBy = sortBy, SortDescending = sortDescending
            };
            return node;
        }

        public static CmsNode WithStyle(this CmsNode node, string key, string value)
        {
            node.Style[key] = value;
            return node;
        }

        public static CmsNode HideOn(this CmsNode node, string breakpoint)
        {
            node.Responsive[breakpoint] = new NodeResponsiveOverride { Hidden = true };
            return node;
        }

        public static CmsDocument Document(params CmsNode[] roots)
        {
            var d = new CmsDocument();
            d.Root.AddRange(roots);
            return d;
        }

        public static IEnumerable<Dictionary<string, object>> Rows(params (string, string)[][] rows)
        {
            foreach (var row in rows)
            {
                var d = new Dictionary<string, object>();
                foreach (var (k, v) in row) { d[k] = v; }
                yield return d;
            }
        }
    }
}
