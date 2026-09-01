using LogicLayes.DesignSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    // The token schema is the design system's single declaration point. If a token is
    // malformed here it is malformed everywhere: in the emitted CSS, in the theme editor,
    // and in every node style that references it.
    public class ThemeTokenSchemaTests
    {
        private readonly IThemeTokenSchema schema = new ThemeTokenSchema();

        public static IEnumerable<object[]> AllTokens()
            => new ThemeTokenSchema().All.Select(t => new object[] { t.Key });

        [Theory]
        [MemberData(nameof(AllTokens))]
        public void Every_token_is_completely_declared(string key)
        {
            var token = schema.Get(key);
            Assert.NotNull(token);
            Assert.False(string.IsNullOrWhiteSpace(token.Label), $"{key} has no Label");
            Assert.False(string.IsNullOrWhiteSpace(token.Default), $"{key} has no Default");
            Assert.Contains(token.Group, schema.Groups);
            Assert.Contains(token.Editor, new[] { "color", "text", "select", "number" });
            if (token.Editor == "select")
            {
                Assert.True(token.Options != null && token.Options.Count > 0,
                    $"{key} is a select with no Options");
                Assert.Contains(token.Default, token.Options);
            }
        }

        [Theory]
        [MemberData(nameof(AllTokens))]
        public void Every_token_maps_to_a_valid_css_custom_property(string key)
        {
            var token = schema.Get(key);
            Assert.Matches("^--cms-[a-z0-9-]+$", token.CssVar);
        }

        [Fact]
        public void Token_keys_and_css_variables_are_unique()
        {
            var keys = schema.All.Select(t => t.Key).ToList();
            Assert.Equal(keys.Count, keys.Distinct(StringComparer.OrdinalIgnoreCase).Count());

            var vars = schema.All.Select(t => t.CssVar).ToList();
            Assert.Equal(vars.Count, vars.Distinct(StringComparer.Ordinal).Count());
        }

        [Fact]
        public void Every_group_the_editor_offers_actually_has_tokens_in_it()
        {
            foreach (var group in schema.Groups)
            {
                Assert.True(schema.All.Any(t => t.Group == group), $"group '{group}' is empty");
            }
        }

        [Fact]
        public void Every_colour_token_defaults_to_a_real_colour()
        {
            foreach (var token in schema.All.Where(t => t.Editor == "color"))
            {
                Assert.Matches("^#[0-9a-fA-F]{3,8}$", token.Default);
            }
        }

        [Fact]
        public void Every_token_the_brief_asked_for_exists()
        {
            var required = new[]
            {
                // global colour
                "color.primary", "color.secondary", "color.accent", "color.background",
                "color.surface", "color.text", "color.muted", "color.heading",
                "color.button", "color.buttonText", "color.border",
                // typography
                "font.heading", "font.body",
                "text.h1", "text.h2", "text.h3", "text.h4", "text.h5", "text.h6", "text.body",
                "weight.heading", "weight.body",
                "leading.heading", "leading.body",
                "tracking.heading", "tracking.body",
                // spacing
                "space.sectionY", "space.sectionX", "space.component",
                "space.columnGap", "space.rowGap", "space.elementMargin", "space.elementPadding",
                // shape
                "border.width", "border.style", "radius.base", "shadow.base", "container.width",
            };

            var missing = required.Where(k => schema.Get(k) == null).ToList();
            Assert.True(missing.Count == 0, "tokens missing from the schema: " + string.Join(", ", missing));
        }

        [Fact]
        public void Get_is_case_insensitive_and_null_safe()
        {
            Assert.NotNull(schema.Get("COLOR.PRIMARY"));
            Assert.Null(schema.Get("not.a.token"));
            Assert.Null(schema.Get(null));
            Assert.Null(schema.Get(""));
        }

        [Fact]
        public void Legacy_branding_sources_name_real_SiteInfo_properties()
        {
            // A typo here would silently stop an existing site inheriting its own colours.
            foreach (var token in schema.All.Where(t => !string.IsNullOrEmpty(t.LegacySiteInfoProperty)))
            {
                var property = typeof(ModelEntities.SystemManageModel.SiteInfo)
                    .GetProperty(token.LegacySiteInfoProperty);
                Assert.NotNull(property);
                Assert.Equal(typeof(string), property.PropertyType);
            }
        }

        [Fact]
        public void Font_tokens_only_offer_families_the_page_can_actually_load()
        {
            var stack = ThemeTokenSchema.FontStack();
            Assert.NotEmpty(stack);
            Assert.Equal(stack.Count, stack.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            foreach (var family in stack)
            {
                // Family names go into a Google Fonts query and a CSS font-family, so
                // anything with a quote or brace would break one or the other.
                Assert.DoesNotMatch("[\"'{}();]", family);
            }
            foreach (var token in new[] { "font.heading", "font.body" })
            {
                Assert.Equal(stack, schema.Get(token).Options);
            }
        }

        [Fact]
        public void No_token_default_contains_a_css_terminator_that_could_escape_its_declaration()
        {
            // Defaults are written verbatim into a style block, so a stray brace or
            // semicolon-plus-selector would let a token inject arbitrary CSS.
            foreach (var token in schema.All)
            {
                Assert.DoesNotContain("}", token.Default);
                Assert.DoesNotContain("<", token.Default);
                Assert.False(Regex.IsMatch(token.Default, @";\s*\S"),
                    $"{token.Key} default looks like more than one declaration");
            }
        }
    }
}
