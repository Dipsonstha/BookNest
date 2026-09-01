using ModelEntities.CmsBuilder;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;

namespace LogicLayes.DesignSystem
{
    // One design property a node can carry.
    //
    // This is the contract that makes "every Builder control has a real rendering path"
    // structural rather than a promise. A property declares BOTH the editor the settings
    // panel shows AND the CSS it compiles to, in the same object. The settings panel is
    // generated from this list and the stylesheet compiler emits from this list, so a
    // control cannot exist without a rendering path and a rendered property cannot exist
    // without a control.
    public sealed class StylePropertyDefinition
    {
        // Key stored in CmsNode.Style / NodeResponsiveOverride.Style.
        public string Key { get; set; }

        // The settings panel addresses every field it renders - content or design - by
        // "name", so a design property answers to both. One name, one dictionary key.
        public string Name => Key;

        public string Label { get; set; }

        // Layout | Spacing | Typography | Style | Background - groups the settings panel.
        public string Group { get; set; }

        // Which control the panel renders. The builder knows these names:
        // color | spacing | select | text | number | radius | shadow | align | image | url
        public string Editor { get; set; } = "text";
        public List<string> Options { get; set; }
        public string Placeholder { get; set; }
        public string Hint { get; set; }

        // Behind the panel's "Advanced" disclosure rather than shown immediately.
        public bool Advanced { get; set; }

        // Node types this applies to. Null/empty means every type.
        // JsonIgnore: the server has already filtered by node type before handing the
        // catalog to the builder, so shipping the lists again added over 100KB to every
        // Builder page load for nothing.
        [JsonIgnore]
        public List<string> AppliesTo { get; set; }

        // Whether the property may be overridden per breakpoint.
        public bool Responsive { get; set; } = true;

        // Emitted as a class rather than a declaration. Alignment is the case: the
        // stylesheet uses it for flex alignment as well as text-align, which a single
        // declaration cannot express. Compiler-only, like the rest of the CSS mapping.
        [JsonIgnore]
        public string ClassPrefix { get; set; }

        // Applied to a state rather than the element itself, e.g. "hover".
        [JsonIgnore]
        public string State { get; set; }

        // Applied to a descendant rather than the node itself. A section's overlay is a
        // real layer between its background and its content, so its properties compile to
        // a rule for that layer instead of for the section.
        [JsonIgnore]
        public string ChildSelector { get; set; }

        // Turns a stored value into CSS declarations. Never called with a blank value.
        // JsonIgnore because the definition is serialized to the builder, which needs the
        // editor metadata but must never see (or be able to influence) the CSS mapping.
        [JsonIgnore]
        public Func<StyleContext, IEnumerable<string>> Declarations { get; set; }

        public bool Supports(string nodeType)
            => AppliesTo == null || AppliesTo.Count == 0
               || AppliesTo.Any(t => string.Equals(t, nodeType, StringComparison.OrdinalIgnoreCase));
    }

    // What a property is being compiled for. Node type matters to a handful of
    // properties - alignment on a flex container has to set align-items as well as
    // text-align - and passing it in beats declaring those properties twice.
    public sealed class StyleContext
    {
        public string Value { get; set; }
        public string NodeType { get; set; }

        public bool IsFlexBox =>
            string.Equals(NodeType, CmsNodeType.Container, StringComparison.OrdinalIgnoreCase)
            || string.Equals(NodeType, CmsNodeType.Column, StringComparison.OrdinalIgnoreCase)
            || string.Equals(NodeType, CmsNodeType.Card, StringComparison.OrdinalIgnoreCase)
            || string.Equals(NodeType, CmsNodeType.Nav, StringComparison.OrdinalIgnoreCase);
    }

    public interface INodeStyleSchema
    {
        IReadOnlyList<StylePropertyDefinition> All { get; }
        StylePropertyDefinition Get(string key);

        // Every property valid on this node type, in panel order.
        IReadOnlyList<StylePropertyDefinition> For(string nodeType);

        IReadOnlyList<string> Groups { get; }
    }

    public sealed class NodeStyleSchema : INodeStyleSchema
    {
        public const string GroupLayout = "Layout";
        public const string GroupSpacing = "Spacing";
        public const string GroupTypography = "Typography";
        public const string GroupStyle = "Style";
        public const string GroupBackground = "Background";

        private const string T = CmsNodeType.Text;
        private const string H = CmsNodeType.Heading;
        private const string Html = CmsNodeType.Html;
        private const string Img = CmsNodeType.Image;
        private const string Btn = CmsNodeType.Button;
        private const string Sec = CmsNodeType.Section;
        private const string Con = CmsNodeType.Container;
        private const string Row = CmsNodeType.Row;
        private const string Col = CmsNodeType.Column;
        private const string Card = CmsNodeType.Card;
        private const string Nav = CmsNodeType.Nav;
        private const string Grid = CmsNodeType.Grid;
        private const string Spc = CmsNodeType.Spacer;
        private const string Div = CmsNodeType.Divider;

        private static List<string> On(params string[] types) => types.ToList();

        // ---- value vocabularies ------------------------------------------------------

        // Presets keep the common case one click away while still allowing a raw value.
        private static readonly Dictionary<string, string> RadiusPresets =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["none"] = "0",
                ["small"] = "6px",
                ["medium"] = "var(--cms-radius-base, 10px)",
                ["large"] = "20px",
                ["pill"] = "999px",
            };

        private static readonly Dictionary<string, string> ShadowPresets =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["none"] = "none",
                ["soft"] = "0 1px 2px rgba(16,24,40,.05), 0 8px 20px -14px rgba(16,24,40,.25)",
                ["medium"] = "var(--cms-shadow-base, 0 1px 2px rgba(16,24,40,.06), 0 12px 32px -18px rgba(16,24,40,.35))",
                ["strong"] = "0 2px 6px rgba(16,24,40,.08), 0 28px 60px -24px rgba(16,24,40,.45)",
            };

        private static readonly Dictionary<string, string> JustifyValues =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["start"] = "flex-start",
                ["center"] = "center",
                ["end"] = "flex-end",
                ["between"] = "space-between",
                ["around"] = "space-around",
            };

        private static readonly Dictionary<string, string> AlignItemsValues =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["start"] = "flex-start",
                ["center"] = "center",
                ["end"] = "flex-end",
                ["stretch"] = "stretch",
            };

        // Font choices resolve to a theme token where the user picked "inherit the theme",
        // so changing the theme still moves the whole site.
        private static readonly Dictionary<string, string> FontChoices =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["heading"] = "var(--cms-font-heading), sans-serif",
                ["body"] = "var(--cms-font-body), sans-serif",
            };

        // Sizes offered as theme steps, so most pages never hardcode a pixel value.
        private static readonly Dictionary<string, string> TextSizeChoices =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["h1"] = "var(--cms-text-h1)",
                ["h2"] = "var(--cms-text-h2)",
                ["h3"] = "var(--cms-text-h3)",
                ["h4"] = "var(--cms-text-h4)",
                ["h5"] = "var(--cms-text-h5)",
                ["h6"] = "var(--cms-text-h6)",
                ["body"] = "var(--cms-text-body)",
                ["small"] = "var(--cms-text-small)",
            };

        // Colour choices resolve to tokens for the same reason.
        private static readonly Dictionary<string, string> ColorTokens =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["primary"] = "var(--cms-color-primary)",
                ["secondary"] = "var(--cms-color-secondary)",
                ["accent"] = "var(--cms-color-accent)",
                ["heading"] = "var(--cms-color-heading)",
                ["text"] = "var(--cms-color-text)",
                ["muted"] = "var(--cms-color-muted)",
                ["surface"] = "var(--cms-color-surface)",
                ["background"] = "var(--cms-color-background)",
                ["border"] = "var(--cms-color-border)",
                ["button"] = "var(--cms-color-button)",
                ["buttonText"] = "var(--cms-color-button-text)",
                ["transparent"] = "transparent",
            };

        // A stored colour is either a token name or a literal. Literals are validated so a
        // hand-edited document cannot inject arbitrary CSS through a colour field.
        internal static string ResolveColor(string value)
        {
            if (ColorTokens.TryGetValue(value, out var token))
            {
                return token;
            }
            return CssValue.IsSafeColor(value) ? value : null;
        }

        private static string Mapped(Dictionary<string, string> map, string value)
        {
            if (map.TryGetValue(value, out var mapped))
            {
                return mapped;
            }
            return CssValue.IsSafeValue(value) ? value : null;
        }

        // ---- declaration helpers -----------------------------------------------------

        private static IEnumerable<string> One(string property, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                yield return property + ":" + value;
            }
        }

        private static Func<StyleContext, IEnumerable<string>> Direct(string property)
            => c => One(property, CssValue.IsSafeValue(c.Value) ? c.Value : null);

        private static Func<StyleContext, IEnumerable<string>> Colour(string property)
            => c => One(property, ResolveColor(c.Value));

        private static Func<StyleContext, IEnumerable<string>> Choice(string property, Dictionary<string, string> map)
            => c => One(property, Mapped(map, c.Value));

        private static StylePropertyDefinition P(string key, string label, string group,
            string editor, Func<StyleContext, IEnumerable<string>> declarations,
            List<string> appliesTo = null, List<string> options = null,
            string placeholder = null, string hint = null, bool advanced = false,
            bool responsive = true, string state = null)
            => new StylePropertyDefinition
            {
                Key = key, Label = label, Group = group, Editor = editor,
                Declarations = declarations, AppliesTo = appliesTo, Options = options,
                Placeholder = placeholder, Hint = hint, Advanced = advanced,
                Responsive = responsive, State = state,
            };

        // ---- the schema --------------------------------------------------------------

        private static readonly List<StylePropertyDefinition> Definitions = new List<StylePropertyDefinition>
        {
            // ============ Layout ============
            new StylePropertyDefinition
            {
                Key = "align", Label = "Alignment", Group = GroupLayout, Editor = "align",
                Options = On("left", "center", "right"),
                ClassPrefix = "cms-align-",
                AppliesTo = On(Sec, Con, Col, Card, H, T, Html, Btn, Nav, Grid),
                Hint = "Aligns text and, in a column or container, its contents.",
                // The base value rides on the class above; these declarations exist so a
                // per-breakpoint override can still be expressed inside a media query.
                Declarations = c =>
                {
                    if (!On("left", "center", "right").Contains(c.Value))
                    {
                        return Enumerable.Empty<string>();
                    }
                    var declarations = new List<string> { "text-align:" + c.Value };
                    if (c.IsFlexBox)
                    {
                        declarations.Add("align-items:" + (c.Value == "left" ? "flex-start"
                            : c.Value == "right" ? "flex-end" : "center"));
                    }
                    return declarations;
                },
            },

            P("width", "Width", GroupLayout, "select",
                c => c.Value == "full"
                    ? One("max-width", "none")
                    : c.Value == "contained"
                        ? new[]
                        {
                            "max-width:var(--cms-container-width, 1200px)",
                            "margin-left:auto", "margin-right:auto",
                        }
                        : Enumerable.Empty<string>(),
                On(Sec, Con), On("", "contained", "full"),
                hint: "Contained keeps the page measure; full runs edge to edge."),

            P("maxWidth", "Max width", GroupLayout, "text", Direct("max-width"),
                On(Sec, Con, Col, Card, H, T, Html, Img), placeholder: "e.g. 720px"),

            P("minHeight", "Min height", GroupLayout, "text", Direct("min-height"),
                On(Sec, Con, Row, Col, Card, Grid), placeholder: "e.g. 80vh"),

            P("columns", "Columns", GroupLayout, "number",
                c => int.TryParse(c.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
                     && n > 0 && n <= 12
                    ? One("--cms-row-columns", n.ToString(CultureInfo.InvariantCulture))
                    : Enumerable.Empty<string>(),
                On(Row, Grid), placeholder: "3"),

            P("minItemWidth", "Minimum item width", GroupLayout, "text",
                c => CssValue.IsSafeValue(c.Value)
                    ? One("--cms-grid-min", c.Value)
                    : Enumerable.Empty<string>(),
                On(Grid), placeholder: "e.g. 260px",
                hint: "Items wrap automatically instead of using a fixed column count."),

            P("columnTemplate", "Custom column widths", GroupLayout, "text",
                c => CssValue.IsSafeValue(c.Value)
                    ? One("grid-template-columns", c.Value)
                    : Enumerable.Empty<string>(),
                On(Row), placeholder: "e.g. 2fr 1fr",
                hint: "Overrides the column count. Any CSS grid track list.", advanced: true),

            P("direction", "Direction", GroupLayout, "select",
                c => One("flex-direction", Mapped(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["row"] = "row", ["column"] = "column",
                    ["rowReverse"] = "row-reverse", ["columnReverse"] = "column-reverse",
                }, c.Value)),
                On(Con, Col, Card, Nav), On("", "row", "column", "rowReverse", "columnReverse"),
                hint: "Row-reverse is how an image/text split swaps sides."),

            P("justify", "Distribute", GroupLayout, "select", Choice("justify-content", JustifyValues),
                On(Con, Row, Col, Card, Nav, Grid), On("", "start", "center", "end", "between", "around")),

            P("alignItems", "Vertical alignment", GroupLayout, "select", Choice("align-items", AlignItemsValues),
                On(Con, Row, Col, Card, Nav, Grid), On("", "start", "center", "end", "stretch")),

            P("order", "Order", GroupLayout, "number",
                c => int.TryParse(c.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
                    ? One("order", n.ToString(CultureInfo.InvariantCulture))
                    : Enumerable.Empty<string>(),
                placeholder: "0",
                hint: "Set this per device to reorder without changing the structure."),

            // ============ Spacing ============
            P("padding", "Padding", GroupSpacing, "spacing", Direct("padding")),
            P("margin", "Margin", GroupSpacing, "spacing", Direct("margin")),

            P("gap", "Gap", GroupSpacing, "text",
                c => CssValue.IsSafeValue(c.Value)
                    ? new[] { "column-gap:" + c.Value, "row-gap:" + c.Value }
                    : Enumerable.Empty<string>(),
                On(Con, Row, Col, Card, Nav, Grid), placeholder: "e.g. 24px"),

            // ============ Typography ============
            P("fontFamily", "Font", GroupTypography, "select", Choice("font-family", FontChoices),
                On(H, T, Html, Btn, Nav, Sec, Con, Col, Card), On("", "heading", "body")),

            P("fontSize", "Size", GroupTypography, "select", Choice("font-size", TextSizeChoices),
                On(H, T, Html, Btn, Nav),
                On("", "h1", "h2", "h3", "h4", "h5", "h6", "body", "small"),
                hint: "Theme steps, so a type-scale change moves the whole site."),

            P("fontSizeCustom", "Custom size", GroupTypography, "text", Direct("font-size"),
                On(H, T, Html, Btn, Nav), placeholder: "e.g. 3.25rem", advanced: true),

            P("fontWeight", "Weight", GroupTypography, "select", Direct("font-weight"),
                On(H, T, Html, Btn, Nav),
                On("", "300", "400", "500", "600", "700", "800")),

            P("lineHeight", "Line height", GroupTypography, "text", Direct("line-height"),
                On(H, T, Html, Btn, Nav), placeholder: "e.g. 1.2"),

            P("letterSpacing", "Letter spacing", GroupTypography, "text", Direct("letter-spacing"),
                On(H, T, Html, Btn, Nav), placeholder: "e.g. -0.02em"),

            P("textTransform", "Case", GroupTypography, "select", Direct("text-transform"),
                On(H, T, Html, Btn, Nav), On("", "none", "uppercase", "lowercase", "capitalize")),

            P("color", "Text colour", GroupTypography, "color",
                c =>
                {
                    var colour = ResolveColor(c.Value);
                    if (colour == null)
                    {
                        return Enumerable.Empty<string>();
                    }
                    // On a wrapper, also drive the local heading colour: a user setting a
                    // dark section's text to white expects its headings to follow.
                    var isWrapper = new[] { Sec, Con, Col, Card, Grid, Row }
                        .Any(t => string.Equals(t, c.NodeType, StringComparison.OrdinalIgnoreCase));
                    return isWrapper
                        ? new[] { "color:" + colour, "--cms-heading-color-local:" + colour }
                        : new[] { "color:" + colour };
                },
                On(H, T, Html, Btn, Nav, Sec, Con, Col, Card, Grid, Row)),

            // ============ Style ============
            P("background", "Background", GroupBackground, "color", Colour("background-color"),
                On(Sec, Con, Row, Col, Card, Btn, Nav, Grid)),

            P("backgroundImage", "Background image", GroupBackground, "image",
                c => CssValue.IsSafeUrl(c.Value)
                    ? new[]
                    {
                        "background-image:url('" + c.Value.Replace("'", "%27") + "')",
                        "background-repeat:no-repeat",
                    }
                    : Enumerable.Empty<string>(),
                On(Sec, Con, Row, Col, Card)),

            P("backgroundSize", "Image size", GroupBackground, "select", Direct("background-size"),
                On(Sec, Con, Row, Col, Card, Grid), On("", "cover", "contain", "auto")),

            P("backgroundPosition", "Image position", GroupBackground, "select", Direct("background-position"),
                On(Sec, Con, Row, Col, Card),
                On("", "center", "top", "bottom", "left", "right", "top left", "top right", "bottom left", "bottom right")),

            new StylePropertyDefinition
            {
                Key = "overlay", Label = "Overlay", Group = GroupBackground, Editor = "color",
                AppliesTo = On(Sec), ChildSelector = ".cms-overlay",
                Declarations = Colour("background-color"),
                Hint = "Painted over the background image, under the content.",
            },
            new StylePropertyDefinition
            {
                Key = "overlayOpacity", Label = "Overlay opacity", Group = GroupBackground,
                Editor = "text", AppliesTo = On(Sec), ChildSelector = ".cms-overlay",
                Declarations = Direct("opacity"), Placeholder = "0.5",
            },

            P("borderWidth", "Border width", GroupStyle, "text",
                c => CssValue.IsSafeValue(c.Value)
                    ? new[] { "border-width:" + c.Value, "border-style:solid" }
                    : Enumerable.Empty<string>(),
                On(Sec, Con, Row, Col, Card, Img, Btn, Grid), placeholder: "e.g. 1px"),

            P("borderStyle", "Border style", GroupStyle, "select", Direct("border-style"),
                On(Sec, Con, Row, Col, Card, Img, Btn, Grid), On("", "solid", "dashed", "dotted", "none")),

            P("borderColor", "Border colour", GroupStyle, "color", Colour("border-color"),
                On(Sec, Con, Row, Col, Card, Img, Btn, Grid)),

            P("radius", "Corner radius", GroupStyle, "radius", Choice("border-radius", RadiusPresets),
                On(Sec, Con, Row, Col, Card, Img, Btn, Grid),
                On("", "none", "small", "medium", "large", "pill")),

            P("shadow", "Shadow", GroupStyle, "shadow", Choice("box-shadow", ShadowPresets),
                On(Sec, Con, Row, Col, Card, Img, Btn, Grid),
                On("", "none", "soft", "medium", "strong")),

            // ============ Image ============
            P("imageWidth", "Image width", GroupLayout, "text", Direct("width"),
                On(Img), placeholder: "e.g. 100%"),

            P("imageHeight", "Image height", GroupLayout, "text", Direct("height"),
                On(Img), placeholder: "e.g. 420px"),

            P("aspectRatio", "Aspect ratio", GroupLayout, "select", Direct("aspect-ratio"),
                On(Img, Card), On("", "1 / 1", "4 / 3", "3 / 2", "16 / 9", "21 / 9", "3 / 4", "2 / 3")),

            P("objectFit", "Fit", GroupLayout, "select", Direct("object-fit"),
                On(Img), On("", "cover", "contain", "fill", "none", "scale-down")),

            P("objectPosition", "Focal point", GroupLayout, "select", Direct("object-position"),
                On(Img),
                On("", "center", "top", "bottom", "left", "right", "top left", "top right", "bottom left", "bottom right")),

            // ============ Button states ============
            P("hoverBackground", "Hover background", GroupStyle, "color", Colour("background-color"),
                On(Btn, Card), state: "hover", responsive: false),

            P("hoverColor", "Hover text", GroupStyle, "color", Colour("color"),
                On(Btn, Nav), state: "hover", responsive: false),

            // ============ Advanced ============
            P("height", "Height", GroupLayout, "text", Direct("height"),
                On(Spc, Div, Con, Col, Card), placeholder: "e.g. 32px"),

            P("opacity", "Opacity", GroupStyle, "text", Direct("opacity"), advanced: true),

            P("zIndex", "Layer", GroupStyle, "number",
                c => int.TryParse(c.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
                    ? One("z-index", n.ToString(CultureInfo.InvariantCulture))
                    : Enumerable.Empty<string>(),
                advanced: true),

            P("position", "Position", GroupStyle, "select", Direct("position"),
                On(Sec, Con, Row, Col, Card, Img), On("", "relative", "sticky", "absolute"),
                advanced: true, hint: "Sticky needs an offset below."),

            P("top", "Offset top", GroupStyle, "text", Direct("top"),
                On(Sec, Con, Row, Col, Card, Img), placeholder: "e.g. 0", advanced: true),

            // Retained so documents written before the design system keep round-tripping.
            // It never had a rendering path; the settings panel no longer offers it.
            new StylePropertyDefinition
            {
                Key = "variant", Label = "Variant (legacy)", Group = GroupStyle, Editor = "text",
                AppliesTo = On(Sec), Advanced = true, Responsive = false,
                Declarations = _ => Enumerable.Empty<string>(),
                Hint = "Kept for older documents. Has no visual effect; use the controls above.",
            },
        };

        public IReadOnlyList<StylePropertyDefinition> All => Definitions;

        public IReadOnlyList<string> Groups => new[]
        {
            GroupLayout, GroupSpacing, GroupTypography, GroupBackground, GroupStyle
        };

        public StylePropertyDefinition Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }
            return Definitions.FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        public IReadOnlyList<StylePropertyDefinition> For(string nodeType)
            => Definitions.Where(d => d.Supports(nodeType)).ToList();
    }
}
