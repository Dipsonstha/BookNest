using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LogicLayes.DesignSystem
{
    // One design token: the site-wide value a node's styles are expressed in terms of.
    //
    // Declared once here and nowhere else. The CSS emitter walks this list to write the
    // custom properties, the admin theme editor renders its form from it, and the node
    // style schema references these keys instead of hardcoding colours or sizes. Adding a
    // token is one entry - no renderer change, no view change, no schema change.
    public sealed class ThemeTokenDefinition
    {
        public string Key { get; set; }
        public string CssVar { get; set; }
        public string Label { get; set; }

        // Color | Typography | Spacing | Shape - groups the theme editor.
        public string Group { get; set; }

        // color | text | select | number
        public string Editor { get; set; } = "text";
        public List<string> Options { get; set; }

        // Used when the theme carries no override for this key.
        public string Default { get; set; }

        // When set, this token seeds itself from the legacy "site info" branding record
        // so an existing site keeps its colours and fonts without being re-themed.
        public string LegacySiteInfoProperty { get; set; }
    }

    public interface IThemeTokenSchema
    {
        IReadOnlyList<ThemeTokenDefinition> All { get; }
        ThemeTokenDefinition Get(string key);
        IReadOnlyList<string> Groups { get; }
    }

    public sealed class ThemeTokenSchema : IThemeTokenSchema
    {
        public const string GroupColor = "Color";
        public const string GroupTypography = "Typography";
        public const string GroupSpacing = "Spacing";
        public const string GroupShape = "Shape";

        // Token keys read naturally in camelCase ("space.columnGap"); CSS custom
        // properties are conventionally kebab-case. Deriving one from the other here is
        // what keeps the two vocabularies from drifting apart by hand.
        internal static string ToCssVar(string key)
        {
            var sb = new StringBuilder("--cms-");
            foreach (var ch in key)
            {
                if (ch == '.') { sb.Append('-'); }
                else if (char.IsUpper(ch)) { sb.Append('-').Append(char.ToLowerInvariant(ch)); }
                else { sb.Append(ch); }
            }
            return sb.ToString();
        }

        private static ThemeTokenDefinition Color(string key, string label, string fallback, string legacy = null)
            => new ThemeTokenDefinition
            {
                Key = key, CssVar = ToCssVar(key), Label = label,
                Group = GroupColor, Editor = "color", Default = fallback,
                LegacySiteInfoProperty = legacy,
            };

        private static ThemeTokenDefinition Value(string key, string label, string group,
            string fallback, string editor = "text", List<string> options = null, string legacy = null)
            => new ThemeTokenDefinition
            {
                Key = key, CssVar = ToCssVar(key), Label = label,
                Group = group, Editor = editor, Options = options, Default = fallback,
                LegacySiteInfoProperty = legacy,
            };

        private static readonly List<ThemeTokenDefinition> Definitions = new List<ThemeTokenDefinition>
        {
            // ---- Color -------------------------------------------------------------
            Color("color.primary",     "Primary",        "#1f5fbf", "ButtonColor"),
            Color("color.secondary",   "Secondary",      "#0f2e5c"),
            Color("color.accent",      "Accent",         "#e07a1f"),
            Color("color.background",  "Page background","#ffffff", "BackgroundColor"),
            Color("color.surface",     "Surface",        "#f5f7fa"),
            Color("color.text",        "Body text",      "#2a2f3a", "TitleColor"),
            Color("color.muted",       "Muted text",     "#69707f"),
            Color("color.heading",     "Heading",        "#12203a", "HeadingColor"),
            Color("color.button",      "Button",         "#1f5fbf", "ButtonColor"),
            Color("color.buttonText",  "Button text",    "#ffffff", "ButtonFontColor"),
            Color("color.border",      "Border",         "#e2e6ed"),

            // ---- Typography --------------------------------------------------------
            Value("font.heading", "Heading font", GroupTypography, "Poppins", "select", FontStack(), "HeadingFont"),
            Value("font.body",    "Body font",    GroupTypography, "Inter",   "select", FontStack(), "BodyFont"),

            Value("text.h1", "H1 size", GroupTypography, "clamp(2.25rem, 4.5vw, 3.5rem)"),
            Value("text.h2", "H2 size", GroupTypography, "clamp(1.75rem, 3.2vw, 2.5rem)"),
            Value("text.h3", "H3 size", GroupTypography, "1.5rem"),
            Value("text.h4", "H4 size", GroupTypography, "1.25rem"),
            Value("text.h5", "H5 size", GroupTypography, "1.0625rem"),
            Value("text.h6", "H6 size", GroupTypography, "0.9375rem"),
            Value("text.body",  "Body size",  GroupTypography, "1rem"),
            Value("text.small", "Small size", GroupTypography, "0.875rem"),

            Value("weight.heading", "Heading weight", GroupTypography, "600", "select",
                new List<string> { "300", "400", "500", "600", "700", "800" }),
            Value("weight.body", "Body weight", GroupTypography, "400", "select",
                new List<string> { "300", "400", "500", "600", "700" }),

            Value("leading.heading", "Heading line height", GroupTypography, "1.18"),
            Value("leading.body",    "Body line height",    GroupTypography, "1.65"),

            Value("tracking.heading", "Heading letter spacing", GroupTypography, "-0.015em"),
            Value("tracking.body",    "Body letter spacing",    GroupTypography, "0"),

            // ---- Spacing -----------------------------------------------------------
            Value("space.sectionY", "Section padding (vertical)",   GroupSpacing, "clamp(3rem, 7vw, 6rem)"),
            Value("space.sectionX", "Section padding (horizontal)", GroupSpacing, "1.5rem"),
            Value("space.component","Component spacing",            GroupSpacing, "1.25rem"),
            Value("space.columnGap","Column gap",                   GroupSpacing, "2rem"),
            Value("space.rowGap",   "Row gap",                      GroupSpacing, "2rem"),
            Value("space.elementPadding", "Element padding",        GroupSpacing, "0"),
            Value("space.elementMargin",  "Element margin",         GroupSpacing, "0"),

            // ---- Shape -------------------------------------------------------------
            Value("border.width", "Border width", GroupShape, "1px"),
            Value("border.style", "Border style", GroupShape, "solid", "select",
                new List<string> { "solid", "dashed", "dotted", "none" }),
            Value("radius.base", "Border radius", GroupShape, "10px"),
            Value("shadow.base", "Shadow", GroupShape,
                "0 1px 2px rgba(16,24,40,.06), 0 12px 32px -18px rgba(16,24,40,.35)"),
            Value("container.width", "Container width", GroupShape, "1200px"),
        };

        // Kept in one place so the theme editor and the node typography control offer the
        // same list. All are Google Fonts the site layer requests.
        public static List<string> FontStack() => new List<string>
        {
            "Inter", "Poppins", "Roboto", "Open Sans", "Lato", "Montserrat", "Work Sans",
            "DM Sans", "Source Sans 3", "Playfair Display", "Merriweather", "Newsreader",
            "IBM Plex Sans", "Georgia", "Arial",
        };

        public IReadOnlyList<ThemeTokenDefinition> All => Definitions;

        public IReadOnlyList<string> Groups => new[]
        {
            GroupColor, GroupTypography, GroupSpacing, GroupShape
        };

        public ThemeTokenDefinition Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }
            return Definitions.FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase));
        }
    }
}
