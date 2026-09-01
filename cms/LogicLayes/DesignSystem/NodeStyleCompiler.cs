using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LogicLayes.DesignSystem
{
    public interface INodeStyleCompiler
    {
        // Assigns each node a generated class and returns the stylesheet those classes
        // need. Mutates RenderedNode.StyleClass in place.
        string Compile(IEnumerable<RenderedNode> nodes);
    }

    // Turns node styles into a real stylesheet instead of inline style attributes.
    //
    // Inline styles cannot express a media query, which is the whole reason per-breakpoint
    // overrides were unimplementable before: only visibility worked, because visibility
    // was the one thing done with classes. Compiling to rules fixes that and costs less
    // markup: nodes with identical styling - every instance of a repeated template, every
    // card in a grid - share one class and one rule.
    public sealed class NodeStyleCompiler : INodeStyleCompiler
    {
        // Desktop-first, so a narrower breakpoint inherits everything it does not override.
        // "desktop" exists as an override for the reverse case.
        private static readonly (string Key, string Media)[] Breakpoints =
        {
            ("tablet", "@media (max-width: 1023px)"),
            ("mobile", "@media (max-width: 767px)"),
            ("desktop", "@media (min-width: 1024px)"),
        };

        // Generated rules are scoped under the page class so they outrank the design
        // stylesheet's own element rules. Without it ".cms-page h2" (0,1,1) beats a bare
        // ".cms-sN" (0,1,0) and a node's colour control silently does nothing - the exact
        // class of inert control this phase exists to eliminate.
        private const string Scope = ".cms-page ";

        private readonly INodeStyleSchema schema;

        public NodeStyleCompiler(INodeStyleSchema schema)
        {
            this.schema = schema;
        }

        public string Compile(IEnumerable<RenderedNode> nodes)
        {
            if (nodes == null)
            {
                return string.Empty;
            }

            // signature -> class name, so identical styling is emitted once.
            var classes = new Dictionary<string, string>(StringComparer.Ordinal);
            var baseRules = new List<string>();
            var stateRules = new List<string>();
            var mediaRules = Breakpoints.ToDictionary(b => b.Key, _ => new List<string>());

            void Visit(RenderedNode node)
            {
                if (node == null)
                {
                    return;
                }

                var signature = Signature(node);
                if (signature.Length > 0)
                {
                    if (!classes.TryGetValue(signature, out var className))
                    {
                        var candidate = "cms-s" + (classes.Count + 1).ToString(CultureInfo.InvariantCulture);
                        // Only keep the name if something was actually emitted for it: a
                        // node whose only styling rides on a class of its own (alignment)
                        // has no rule to attach, and an empty class is noise in the markup.
                        className = Emit(node, candidate, baseRules, stateRules, mediaRules)
                            ? candidate
                            : null;
                        classes[signature] = className;
                    }
                    node.StyleClass = className;
                }

                if (node.Children == null)
                {
                    return;
                }
                foreach (var child in node.Children)
                {
                    Visit(child);
                }
            }

            foreach (var node in nodes)
            {
                Visit(node);
            }

            var css = new StringBuilder();
            foreach (var rule in baseRules) { css.Append(rule); }
            foreach (var rule in stateRules) { css.Append(rule); }

            // Order matters: tablet then mobile then desktop, so the narrower override
            // wins over the wider one and an explicit desktop override wins over both.
            foreach (var breakpoint in Breakpoints)
            {
                var rules = mediaRules[breakpoint.Key];
                if (rules.Count == 0)
                {
                    continue;
                }
                css.Append(breakpoint.Media).Append('{');
                foreach (var rule in rules) { css.Append(rule); }
                css.Append('}');
            }
            return css.ToString();
        }

        // Returns whether any rule was emitted for this class.
        private bool Emit(RenderedNode node, string className,
            List<string> baseRules, List<string> stateRules,
            Dictionary<string, List<string>> mediaRules)
        {
            var selector = Scope + "." + className;
            var emitted = false;

            var self = Declarations(node.Type, node.Style, state: null, forResponsive: false);
            if (self.Count > 0)
            {
                baseRules.Add(selector + "{" + string.Join(";", self) + "}");
                emitted = true;
            }

            // Properties that dress a descendant layer rather than the node itself.
            foreach (var group in ChildDeclarations(node.Type, node.Style))
            {
                baseRules.Add(selector + " " + group.Key + "{" + string.Join(";", group.Value) + "}");
                emitted = true;
            }

            foreach (var state in new[] { "hover" })
            {
                var stateDeclarations = Declarations(node.Type, node.Style, state, forResponsive: false);
                if (stateDeclarations.Count > 0)
                {
                    stateRules.Add(selector + ":" + state + "{" + string.Join(";", stateDeclarations) + "}");
                    emitted = true;
                }
            }

            // A node that states its own column count opts out of the stylesheet's
            // blanket collapse, because its rule is more specific. Emitting the
            // narrower defaults alongside keeps "a wide row does not squash on a
            // phone" true without taking the choice away: an explicit override for
            // that breakpoint is used instead of the default.
            var collapse = CollapseDefaults(node);

            foreach (var breakpoint in Breakpoints)
            {
                NodeResponsiveOverride over = null;
                node.Responsive?.TryGetValue(breakpoint.Key, out over);

                var declarations = over?.Style != null && over.Style.Count > 0
                    ? Declarations(node.Type, over.Style, state: null, forResponsive: true)
                    : new List<string>();

                if (collapse.TryGetValue(breakpoint.Key, out var fallback)
                    && (over?.Style == null || !over.Style.ContainsKey("columns")))
                {
                    declarations.Add(fallback);
                }

                if (declarations.Count > 0)
                {
                    mediaRules[breakpoint.Key].Add(selector + "{" + string.Join(";", declarations) + "}");
                    emitted = true;
                }
            }
            return emitted;
        }

        // The narrower column counts a multi-column row falls back to. Two on a tablet,
        // one on a phone - the same defaults the stylesheet applies to a row that never
        // states a count of its own.
        private static Dictionary<string, string> CollapseDefaults(RenderedNode node)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!string.Equals(node.Type, CmsNodeType.Row, StringComparison.OrdinalIgnoreCase))
            {
                return result;
            }
            if (node.Style == null
                || !node.Style.TryGetValue("columns", out var raw)
                || !int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var columns)
                || columns <= 1)
            {
                return result;
            }

            if (columns > 2)
            {
                result["tablet"] = "--cms-row-columns:2";
            }
            result["mobile"] = "--cms-row-columns:1";
            return result;
        }

        private Dictionary<string, List<string>> ChildDeclarations(
            string nodeType, Dictionary<string, string> style)
        {
            var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (style == null)
            {
                return result;
            }
            foreach (var pair in style)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    continue;
                }
                var definition = schema.Get(pair.Key);
                if (definition?.ChildSelector == null
                    || definition.Declarations == null
                    || !definition.Supports(nodeType))
                {
                    continue;
                }
                var context = new StyleContext { Value = pair.Value.Trim(), NodeType = nodeType };
                foreach (var declaration in definition.Declarations(context) ?? Enumerable.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(declaration))
                    {
                        continue;
                    }
                    if (!result.TryGetValue(definition.ChildSelector, out var list))
                    {
                        list = new List<string>();
                        result[definition.ChildSelector] = list;
                    }
                    list.Add(declaration);
                }
            }
            return result;
        }

        private List<string> Declarations(string nodeType, Dictionary<string, string> style,
            string state, bool forResponsive)
        {
            var result = new List<string>();
            if (style == null)
            {
                return result;
            }

            foreach (var pair in style)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    continue;
                }
                var definition = schema.Get(pair.Key);
                if (definition == null || definition.Declarations == null)
                {
                    // A key the schema does not declare has no rendering path by design.
                    continue;
                }
                if (!definition.Supports(nodeType))
                {
                    continue;
                }
                if (!string.Equals(definition.State, state, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (definition.ClassPrefix != null && !forResponsive)
                {
                    // Handled as a class on the element.
                    continue;
                }
                if (definition.ChildSelector != null)
                {
                    // Handled by ChildDeclarations, against its own layer.
                    continue;
                }
                if (forResponsive && !definition.Responsive)
                {
                    continue;
                }

                var context = new StyleContext { Value = pair.Value.Trim(), NodeType = nodeType };
                foreach (var declaration in definition.Declarations(context) ?? Enumerable.Empty<string>())
                {
                    if (!string.IsNullOrWhiteSpace(declaration))
                    {
                        result.Add(declaration);
                    }
                }
            }
            return result;
        }

        // Two nodes share a class only if the same node type carries exactly the same
        // styling, base and per-breakpoint. Type is part of the key because a few
        // properties compile differently depending on it.
        private static string Signature(RenderedNode node)
        {
            var hasStyle = node.Style != null && node.Style.Any(p => !string.IsNullOrWhiteSpace(p.Value));
            var hasResponsiveStyle = node.Responsive != null && node.Responsive.Any(r =>
                r.Value?.Style != null && r.Value.Style.Any(p => !string.IsNullOrWhiteSpace(p.Value)));
            if (!hasStyle && !hasResponsiveStyle)
            {
                return string.Empty;
            }

            var sb = new StringBuilder(node.Type ?? "?");
            Append(sb, "|", node.Style);
            if (node.Responsive != null)
            {
                foreach (var pair in node.Responsive.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    Append(sb, "|" + pair.Key + ":", pair.Value?.Style);
                }
            }
            return sb.ToString();
        }

        private static void Append(StringBuilder sb, string prefix, Dictionary<string, string> style)
        {
            if (style == null || style.Count == 0)
            {
                return;
            }
            sb.Append(prefix);
            foreach (var pair in style.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                sb.Append(pair.Key).Append('=').Append(pair.Value).Append(';');
            }
        }
    }
}
