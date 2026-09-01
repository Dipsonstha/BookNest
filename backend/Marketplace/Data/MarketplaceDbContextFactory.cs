using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Marketplace.Data;

/// <summary>
/// Supplies a <see cref="MarketplaceDbContext"/> to the EF Core command-line tools, which
/// cannot resolve one from the web host because this is a class library.
/// </summary>
/// <remarks>
/// <para>Used only by <c>dotnet ef</c> at design time; the running application builds its
/// context from the host's dependency injection instead.</para>
/// <para>The connection string is never hardcoded. It is taken from the
/// <c>BOOKNEST_CONNECTION</c> environment variable if set, and otherwise read from the
/// application's own <c>appsettings.json</c> - the same file the CMS uses, which is not
/// committed. If neither is available the tools fail with an explanation rather than falling
/// back to some default server.</para>
/// </remarks>
public class MarketplaceDbContextFactory : IDesignTimeDbContextFactory<MarketplaceDbContext>
{
    public MarketplaceDbContext CreateDbContext(string[] args)
    {
        var connectionString = ResolveConnectionString();

        var options = new DbContextOptionsBuilder<MarketplaceDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__MktMigrationsHistory"))
            .Options;

        return new MarketplaceDbContext(options);
    }

    private static string ResolveConnectionString()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("BOOKNEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var settingsPath = FindAppSettings()
            ?? throw new InvalidOperationException(
                "Could not locate CMSEngineV2/appsettings.json, and BOOKNEST_CONNECTION is not set. " +
                "Set the environment variable, or copy appsettings.example.json into place.");

        using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));

        if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings)
            && connectionStrings.TryGetProperty("DatabaseConnection", out var connection)
            && connection.GetString() is { Length: > 0 } value)
        {
            return value;
        }

        throw new InvalidOperationException(
            $"No ConnectionStrings:DatabaseConnection found in {settingsPath}.");
    }

    private static string? FindAppSettings()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "CMSEngineV2", "appsettings.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
