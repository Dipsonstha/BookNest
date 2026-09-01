using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEntities.CmsDesign
{
    // The site's design system, stored the same way a page is: one JSON document in one
    // column. TokensJson holds only the values that differ from the schema's defaults, so
    // adding a token to the schema does not require touching stored rows.
    [Table("CmsTheme")]
    public class CmsThemeInfo : CrudCommonInfo
    {
        [Key]
        public Guid ThemeID { get; set; }
        public string Name { get; set; }

        // Exactly one row is the site's active theme.
        public bool IsDefault { get; set; }

        // Serialized CmsThemeTokens.
        public string TokensJson { get; set; }
    }

    public class CmsThemeTokens
    {
        public int SchemaVersion { get; set; } = 1;

        // Token key (as declared in ThemeTokenSchema) -> value. Sparse: absent means
        // "use the schema default", which in turn may come from legacy branding.
        public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>();
    }

    // A theme after resolution: every token in the schema has a concrete value, so the
    // emitter never has to decide anything.
    public class ResolvedTheme
    {
        public Guid ThemeID { get; set; }
        public string Name { get; set; }

        // Token key -> resolved value.
        public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>();

        // CSS custom property name -> resolved value, ready to write into a style block.
        public Dictionary<string, string> CssVariables { get; set; } = new Dictionary<string, string>();

        // Distinct font families the page must request from the font host.
        public List<string> Fonts { get; set; } = new List<string>();

        public string Value(string key)
            => Values != null && Values.TryGetValue(key, out var v) ? v : null;
    }
}
