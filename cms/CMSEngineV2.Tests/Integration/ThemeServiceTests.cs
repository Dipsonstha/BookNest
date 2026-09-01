using CMSEngineV2.Tests.TestSupport;
using CommonServices.DataHandling;
using LogicLayes.Branding;
using LogicLayes.DesignSystem;
using ModelEntities.CmsDesign;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace CMSEngineV2.Tests.Integration
{
    // Runs against the real CmsTheme row. Each test restores whatever overrides it found,
    // so the site's theme is never left changed.
    [Collection("database")]
    public class ThemeServiceTests : IDisposable
    {
        private readonly DatabaseFixture db;
        private readonly IThemeTokenSchema schema = new ThemeTokenSchema();
        private readonly IThemeService service;
        private readonly string originalTokensJson;

        public ThemeServiceTests(DatabaseFixture db)
        {
            this.db = db;
            service = new ThemeService(schema, new BrandingService());
            originalTokensJson = db.Scalar<string>(
                "SELECT TokensJson FROM CmsTheme WHERE IsDefault = 1 AND IsDeleted = 0");
        }

        public void Dispose()
        {
            db.Execute("UPDATE CmsTheme SET TokensJson = @json WHERE IsDefault = 1 AND IsDeleted = 0",
                c => c.Parameters.AddWithValue("@json", (object)originalTokensJson ?? DBNull.Value));
        }

        [Fact]
        public void The_site_has_exactly_one_active_theme()
        {
            Assert.Equal(1, db.Scalar<int>(
                "SELECT COUNT(*) FROM CmsTheme WHERE IsDefault = 1 AND IsDeleted = 0"));
        }

        [Fact]
        public async Task Every_declared_token_resolves_to_a_concrete_value()
        {
            var theme = await service.GetActiveThemeAsync();

            foreach (var token in schema.All)
            {
                Assert.True(theme.Values.ContainsKey(token.Key), $"{token.Key} did not resolve");
                Assert.False(string.IsNullOrWhiteSpace(theme.Values[token.Key]),
                    $"{token.Key} resolved to blank");
                Assert.Equal(theme.Values[token.Key], theme.CssVariables[token.CssVar]);
            }
            Assert.Equal(schema.All.Count, theme.CssVariables.Count);
        }

        [Fact]
        public async Task An_untouched_theme_inherits_the_existing_branding_record()
        {
            // This is what lets a live site adopt the design system without being
            // re-themed: a token that names a legacy branding field takes its value.
            var branding = await new BrandingService().GetSiteInfoAsync();
            var theme = await service.GetActiveThemeAsync();

            await service.SaveOverridesAsync(new CmsThemeTokens());
            theme = await service.GetActiveThemeAsync();

            if (!string.IsNullOrWhiteSpace(branding.HeadingColor))
            {
                Assert.Equal(branding.HeadingColor, theme.Value("color.heading"));
            }
            if (!string.IsNullOrWhiteSpace(branding.BodyFont))
            {
                Assert.Equal(branding.BodyFont, theme.Value("font.body"));
            }
        }

        [Fact]
        public async Task An_override_beats_both_the_legacy_record_and_the_schema_default()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string>
                {
                    ["color.heading"] = "#ab1234",
                    ["container.width"] = "980px",
                }
            });

            var theme = await service.GetActiveThemeAsync();

            Assert.Equal("#ab1234", theme.Value("color.heading"));
            Assert.Equal("980px", theme.Value("container.width"));
            Assert.Equal("#ab1234", theme.CssVariables["--cms-color-heading"]);
        }

        [Fact]
        public async Task Overrides_survive_a_save_and_reload()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string> { ["color.accent"] = "#00aa88" }
            });

            var reloaded = await service.GetOverridesAsync();

            Assert.Equal("#00aa88", reloaded.Values["color.accent"]);
        }

        [Fact]
        public async Task A_token_the_schema_does_not_declare_is_refused_rather_than_stored()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string>
                {
                    ["color.accent"] = "#00aa88",
                    ["not.a.token"] = "whatever",
                }
            });

            var reloaded = await service.GetOverridesAsync();

            Assert.True(reloaded.Values.ContainsKey("color.accent"));
            Assert.False(reloaded.Values.ContainsKey("not.a.token"),
                "an undeclared token would have no CSS variable to be written into");
        }

        [Fact]
        public async Task A_blank_override_is_dropped_so_the_value_falls_back()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string> { ["color.accent"] = "   " }
            });

            Assert.False((await service.GetOverridesAsync()).Values.ContainsKey("color.accent"));
            Assert.Equal(schema.Get("color.accent").Default,
                (await service.GetActiveThemeAsync()).Value("color.accent"));
        }

        [Fact]
        public async Task Saving_null_clears_the_overrides_without_throwing()
        {
            await service.SaveOverridesAsync(null);
            Assert.Empty((await service.GetOverridesAsync()).Values);
        }

        [Fact]
        public async Task Malformed_stored_tokens_fall_back_to_defaults_instead_of_throwing()
        {
            db.Execute("UPDATE CmsTheme SET TokensJson = '{ not json' WHERE IsDefault = 1 AND IsDeleted = 0");

            var theme = await service.GetActiveThemeAsync();

            Assert.Equal(schema.All.Count, theme.Values.Count);
            Assert.Equal(schema.Get("container.width").Default, theme.Value("container.width"));
        }

        [Fact]
        public async Task The_theme_reports_only_the_font_families_it_actually_uses()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string>
                {
                    ["font.heading"] = "Montserrat",
                    ["font.body"] = "Montserrat",
                }
            });

            var theme = await service.GetActiveThemeAsync();

            Assert.Equal(new[] { "Montserrat" }, theme.Fonts);
        }

        [Fact]
        public async Task Two_different_families_are_both_reported()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string>
                {
                    ["font.heading"] = "Playfair Display",
                    ["font.body"] = "Inter",
                }
            });

            var fonts = (await service.GetActiveThemeAsync()).Fonts;

            Assert.Contains("Playfair Display", fonts);
            Assert.Contains("Inter", fonts);
            Assert.Equal(2, fonts.Count);
        }

        [Fact]
        public async Task What_lands_in_the_column_is_json()
        {
            await service.SaveOverridesAsync(new CmsThemeTokens
            {
                Values = new Dictionary<string, string> { ["color.primary"] = "#123456" }
            });

            Assert.Equal(1, db.Scalar<int>(
                "SELECT ISJSON(TokensJson) FROM CmsTheme WHERE IsDefault = 1 AND IsDeleted = 0"));
            Assert.Equal("#123456", db.Scalar<string>(
                "SELECT JSON_VALUE(TokensJson, '$.Values.\"color.primary\"') FROM CmsTheme WHERE IsDefault = 1 AND IsDeleted = 0"));
        }
    }
}
