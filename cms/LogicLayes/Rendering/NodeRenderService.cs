using LogicLayes.ContentSources;
using Microsoft.Extensions.Logging;
using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace LogicLayes.Rendering
{
    public sealed class NodeRenderService : INodeRenderService
    {
        // Guards against a malformed or hand-edited document recursing forever.
        private const int MaxDepth = 32;

        // Caps how many items one repeat can emit, so a bad ItemCount can't try to
        // render an unbounded page.
        private const int MaxRepeatItems = 200;

        private static readonly Regex BindingPattern = new Regex(@"\{\{\s*([A-Za-z0-9_]+)\s*\}\}",
            RegexOptions.Compiled);

        private readonly IContentSourceRegistry contentSourceRegistry;
        private readonly ILogger<NodeRenderService> logger;

        public NodeRenderService(IContentSourceRegistry contentSourceRegistry, ILogger<NodeRenderService> logger)
        {
            this.contentSourceRegistry = contentSourceRegistry;
            this.logger = logger;
        }

        public async Task<List<RenderedNode>> ResolveAsync(CmsDocument document)
        {
            var output = new List<RenderedNode>();
            if (document?.Root == null)
            {
                return output;
            }
            foreach (var node in document.Root)
            {
                // One bad node must never take down the whole page - same policy the
                // section renderer already applies.
                try
                {
                    var resolved = await ResolveNodeAsync(node, bindingContext: null, depth: 0);
                    if (resolved != null)
                    {
                        output.Add(resolved);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to resolve node {NodeId} ({NodeType})", node?.Id, node?.Type);
                }
            }
            return output;
        }

        private async Task<RenderedNode> ResolveNodeAsync(
            CmsNode node, IReadOnlyDictionary<string, object> bindingContext, int depth)
        {
            if (node == null)
            {
                return null;
            }
            if (depth > MaxDepth)
            {
                logger.LogWarning("Node {NodeId} exceeded max depth {MaxDepth}; subtree dropped", node.Id, MaxDepth);
                return null;
            }

            var rendered = new RenderedNode
            {
                Id = node.Id,
                Type = node.Type,
                Props = Substitute(node.Props, bindingContext),
                Style = node.Style != null
                    ? new Dictionary<string, string>(node.Style)
                    : new Dictionary<string, string>(),
                Responsive = node.Responsive != null
                    ? new Dictionary<string, NodeResponsiveOverride>(node.Responsive)
                    : new Dictionary<string, NodeResponsiveOverride>(),
            };

            var binding = node.DataBinding;
            if (binding != null && !string.IsNullOrWhiteSpace(binding.SourceType) && binding.Repeat)
            {
                await ExpandRepeatAsync(node, rendered, binding, depth);
                return rendered;
            }

            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    var resolvedChild = await ResolveNodeAsync(child, bindingContext, depth + 1);
                    if (resolvedChild != null)
                    {
                        rendered.Children.Add(resolvedChild);
                    }
                }
            }
            return rendered;
        }

        // A data-bound node's children are a template: render them once per item with
        // that item's values as the binding context.
        private async Task ExpandRepeatAsync(CmsNode node, RenderedNode rendered, NodeDataBinding binding, int depth)
        {
            var provider = contentSourceRegistry.GetByType(binding.SourceType);
            if (provider == null)
            {
                logger.LogWarning("Node {NodeId} references unknown content source '{SourceType}'",
                    node.Id, binding.SourceType);
                return;
            }
            if (node.Children == null || node.Children.Count == 0)
            {
                return;
            }

            var take = binding.ItemCount > 0 ? Math.Min(binding.ItemCount, MaxRepeatItems) : 0;
            if (take == 0)
            {
                return;
            }

            var items = await provider.GetItemsAsync(new ContentSourceQuery
            {
                ItemCount = take,
                SortBy = binding.SortBy,
                SortDescending = binding.SortDescending,
            });

            var itemIndex = 0;
            foreach (var item in items)
            {
                foreach (var template in node.Children)
                {
                    var instance = await ResolveNodeAsync(template, item.Values, depth + 1);
                    if (instance != null)
                    {
                        // Every node in a repeated instance - not just its root - would
                        // otherwise reuse the template's id and collide with the other
                        // iterations, making per-node selection in the builder ambiguous.
                        SuffixIds(instance, "__" + itemIndex);
                        rendered.Children.Add(instance);
                    }
                }
                itemIndex++;
            }
        }

        private static void SuffixIds(RenderedNode node, string suffix)
        {
            if (node == null)
            {
                return;
            }
            node.Id = node.Id + suffix;
            if (node.Children == null)
            {
                return;
            }
            foreach (var child in node.Children)
            {
                SuffixIds(child, suffix);
            }
        }

        // Replaces {{FieldName}} with the bound item's value. Outside a data-bound
        // region there is nothing to resolve against, so placeholders are stripped
        // rather than shown raw to a visitor.
        private static Dictionary<string, string> Substitute(
            Dictionary<string, string> props, IReadOnlyDictionary<string, object> context)
        {
            var result = new Dictionary<string, string>();
            if (props == null)
            {
                return result;
            }
            foreach (var pair in props)
            {
                result[pair.Key] = SubstituteValue(pair.Value, context);
            }
            return result;
        }

        private static string SubstituteValue(string value, IReadOnlyDictionary<string, object> context)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf("{{", StringComparison.Ordinal) < 0)
            {
                return value;
            }
            return BindingPattern.Replace(value, match =>
            {
                var field = match.Groups[1].Value;
                if (context != null && context.TryGetValue(field, out var bound) && bound != null)
                {
                    return bound.ToString();
                }
                return string.Empty;
            });
        }
    }
}
