using BookNest.Api.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Events;

// A bootstrap logger so failures during start-up are recorded too; it is replaced by the
// fully configured logger once configuration has been read.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "BookNest.Api"));

    // ---- Configuration -------------------------------------------------------------
    // Secrets never live in appsettings.json (audit E-06, E-15). Local development reads
    // them from user-secrets; deployed environments read them from environment variables,
    // which the default configuration sources already cover.
    var connectionString = builder.Configuration.GetConnectionString("BookNest");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'BookNest' is not configured. For local development run: " +
            "dotnet user-secrets set \"ConnectionStrings:BookNest\" \"<connection string>\" " +
            "--project src/BookNest.Api");
    }

    var corsOptions = builder.Configuration
        .GetSection(CorsSettings.SectionName)
        .Get<CorsSettings>() ?? new CorsSettings();

    // ---- Services ------------------------------------------------------------------
    builder.Services.AddControllers();
    builder.Services.AddOpenApi();

    builder.Services.AddProblemDetails(options =>
        options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    builder.Services.AddHealthChecks()
        .AddSqlServer(
            connectionString,
            name: "sql-server",
            failureStatus: HealthStatus.Unhealthy,
            tags: ["ready"]);

    // The storefront is same-origin behind the reverse proxy in every deployed
    // environment, so this policy exists only for local development where Next.js runs
    // on its own port. It is deliberately not AllowAnyOrigin: credentials are cookies.
    builder.Services.AddCors(options => options.AddPolicy(
        CorsSettings.PolicyName,
        policy => policy
            .WithOrigins(corsOptions.AllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

    var app = builder.Build();

    // ---- Pipeline ------------------------------------------------------------------
    app.UseExceptionHandler();
    app.UseStatusCodePages();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }
    else
    {
        app.UseHsts();
    }

    app.UseSerilogRequestLogging(options =>
        options.GetLevel = (httpContext, _, exception) =>
            exception is not null || httpContext.Response.StatusCode >= 500
                ? LogEventLevel.Error
                // Health probes run constantly; logging them at Information drowns the log.
                : httpContext.Request.Path.StartsWithSegments("/health")
                    ? LogEventLevel.Verbose
                    : LogEventLevel.Information);

    app.UseHttpsRedirection();
    app.UseCors(CorsSettings.PolicyName);

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    // Liveness: is the process up at all. Used by the orchestrator to decide on a restart,
    // so it must not touch the database — a database outage is not a reason to kill the app.
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false,
    });

    // Readiness: can this instance actually serve traffic, database included.
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = HealthReportWriter.WriteJsonResponse,
    });

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = HealthReportWriter.WriteJsonResponse,
    });

    Log.Information("BookNest API starting in {Environment}", app.Environment.EnvironmentName);
    app.Run();
    return 0;
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "BookNest API terminated unexpectedly");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>Exposed so the integration tests can drive the application through WebApplicationFactory.</summary>
public partial class Program;
