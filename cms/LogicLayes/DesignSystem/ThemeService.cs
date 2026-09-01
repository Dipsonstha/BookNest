using CommonServices.DataHandling;
using DapperCrud.Data;
using DapperCrud.Extension;
using LogicLayes.Branding;
using ModelEntities.CmsDesign;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace LogicLayes.DesignSystem
{
    public interface IThemeService
    {
        // The site's active theme with every token resolved to a concrete value.
        Task<ResolvedTheme> GetActiveThemeAsync();

        // The stored overrides only, for the theme editor.
        Task<CmsThemeTokens> GetOverridesAsync();

        Task SaveOverridesAsync(CmsThemeTokens tokens);
    }

    public sealed class ThemeService : IThemeService
    {
        private readonly IThemeTokenSchema schema;
        private readonly IBrandingService brandingService;
        private readonly CrudService<CmsThemeInfo> themes = new CrudService<CmsThemeInfo>();

        public ThemeService(IThemeTokenSchema schema, IBrandingService brandingService)
        {
            this.schema = schema;
            this.brandingService = brandingService;
        }

        public async Task<ResolvedTheme> GetActiveThemeAsync()
        {
            var row = await ActiveRowAsync();
            var overrides = await ReadOverridesAsync(row);
            var legacy = await brandingService.GetSiteInfoAsync();

            var resolved = new ResolvedTheme
            {
                ThemeID = row?.ThemeID ?? Guid.Empty,
                Name = row?.Name ?? "Default",
            };

            foreach (var token in schema.All)
            {
                resolved.Values[token.Key] = Resolve(token, overrides, legacy);
                resolved.CssVariables[token.CssVar] = resolved.Values[token.Key];
            }

            resolved.Fonts = new[] { resolved.Value("font.heading"), resolved.Value("font.body") }
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Select(f => f.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return resolved;
        }

        // Precedence: an explicit theme override, then whatever the legacy branding record
        // already holds for that token, then the schema default. The middle step is what
        // lets an existing site adopt the design system without being re-themed.
        private static string Resolve(ThemeTokenDefinition token,
            CmsThemeTokens overrides, SiteInfo legacy)
        {
            if (overrides?.Values != null
                && overrides.Values.TryGetValue(token.Key, out var explicitValue)
                && !string.IsNullOrWhiteSpace(explicitValue))
            {
                return explicitValue.Trim();
            }

            if (!string.IsNullOrEmpty(token.LegacySiteInfoProperty) && legacy != null)
            {
                var property = typeof(SiteInfo).GetProperty(token.LegacySiteInfoProperty,
                    BindingFlags.Public | BindingFlags.Instance);
                var inherited = property?.GetValue(legacy) as string;
                if (!string.IsNullOrWhiteSpace(inherited))
                {
                    return inherited.Trim();
                }
            }

            return token.Default;
        }

        public async Task<CmsThemeTokens> GetOverridesAsync()
        {
            return await ReadOverridesAsync(await ActiveRowAsync()) ?? new CmsThemeTokens();
        }

        public async Task SaveOverridesAsync(CmsThemeTokens tokens)
        {
            tokens = tokens ?? new CmsThemeTokens();

            // Drop anything the schema does not declare, and anything blank: a theme must
            // never carry a token the emitter cannot place, and a blank means "inherit".
            tokens.Values = (tokens.Values ?? new Dictionary<string, string>())
                .Where(pair => schema.Get(pair.Key) != null && !string.IsNullOrWhiteSpace(pair.Value))
                .ToDictionary(pair => pair.Key, pair => pair.Value.Trim(), StringComparer.Ordinal);

            var row = await ActiveRowAsync();
            if (row == null)
            {
                row = new CmsThemeInfo
                {
                    Name = "Default",
                    IsDefault = true,
                    TokensJson = new AppJson().Serialize(tokens),
                };
                row.AutoFill();
                await themes.InsertGuidAsync(row);
                return;
            }

            row.TokensJson = new AppJson().Serialize(tokens);
            row.AutoFill();
            await themes.UpdateAsync(row);
        }

        private async Task<CmsThemeInfo> ActiveRowAsync()
            => await themes.GetAsync("Where IsDefault=1 AND IsDeleted=0 Order by AddedOn desc", null);

        private static async Task<CmsThemeTokens> ReadOverridesAsync(CmsThemeInfo row)
        {
            if (row == null || string.IsNullOrWhiteSpace(row.TokensJson))
            {
                return null;
            }
            return await new AppJson().Deserialize<CmsThemeTokens>(row.TokensJson);
        }
    }
}
