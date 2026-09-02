using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.IO.Compression;
using System;
using System.Linq;
using CMSEngineV2.Supports;
using Marketplace.Api;
using CMSEngineV2.Dropdown;
using DapperCrud.Data;
using DapperCrud.ENUM;
using DapperCrud.InterfaceCRUD;
using System.Configuration;
using Microsoft.Extensions.Configuration;
using EmailHelper.Helper;
using CMSEngineV2.Repos;
using LogicLayes.Services.Email;
using LogicLayes.Services.Permission;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using LogicLayes.Services.ContactUs;
using LogicLayes.Services;
using ServicesLayers.AppPageServices;
using LogicLayes.Services.Message;
using DapperCrud.Context;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using LogicLayes.Services.Facebook;
using System.Data.SqlClient;
using System.Data;
using System.Threading.Tasks;



QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

builder.Services.AddHttpContextAccessor();
var configuration = builder.Configuration;
builder.Services.AddSingleton<IConfiguration>(configuration);

// Hand the host's fully composed configuration to the parts of the stack that are built
// with `new` rather than resolved from the container - GetAppSetting, and through it
// ConnectionDataProvider, which every database call goes through. Without this the
// application re-reads appsettings.json from the current working directory, which is not
// the content root under IIS or when run as a service. See GetAppSetting for detail.
CommonServices.AppSettings.GetAppSetting.UseConfiguration(configuration);
ServiceProvider serviceProvider = builder.Services.BuildServiceProvider();
IDatabaseFactory dbFactory = DatabaseFactories.SetFactory(Dialect.SQLServer, serviceProvider);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme,
           options =>
           {
               options.LoginPath = new PathString("/account/login");
               options.AccessDeniedPath = new PathString("/home/pagenotfound");
           });
builder.Services.AddResponseCompression(options =>
{
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes =
        ResponseCompressionDefaults.MimeTypes.Concat(
            new[] {"text/plain",
            "text/css",
            "application/javascript",
            "application/x-javascript",
            "text/javascript",
            "application/json",
            "text/json",
            "application/xml",
            "text/xml",
            "text/html",
            "image/svg+xml",
            "font/woff2",
            "application/font-woff2"});
});
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Optimal;
});

builder.Services.AddHttpClient();
builder.Services.AddTransient(typeof(Lazy<>));
builder.Services.AddTransient<ICheckPermission, CheckPermission>();

builder.Services.AddTransient<IEmailServices, EmailServices>();
builder.Services.AddTransient<IEmailHelper, EmailHelpers>();

builder.Services.AppServicesExtensions();

builder.Services.AddTransient<IDropDowns, Dropdowns>();


builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.Name = ".radiant_slovetech";
    options.Cookie.IsEssential = true;
});

// BookNest marketplace API. Registers its own DbContext, a named JWT bearer scheme, a CORS
// policy and problem-details handling - all scoped to /api. Adds nothing to, and changes
// nothing about, the CMS's own services: the default authentication scheme remains cookies.
builder.Services.AddMarketplaceApi(builder.Configuration);


//I used this is facebook iconfiguration
builder.Services.AddScoped<IDbConnection>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    return new SqlConnection(connectionString);
});





var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    // Scoped away from /api: this re-executes into a Razor view, so an API client would
    // receive an HTML error page instead of a problem document. The marketplace branch
    // installs its own exception handler. Behaviour for every CMS route is unchanged.
    app.UseWhen(
        context => !MarketplaceStartup.IsApiRequest(context),
        cms => cms.UseExceptionHandler("/Home/Error"));

    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}


// Same reasoning: this renders /home/pagenotfound as HTML. A 404 or 401 on /api must be
// problem+json, which the marketplace branch supplies.
app.UseWhen(
    context => !MarketplaceStartup.IsApiRequest(context),
    cms => cms.UseStatusCodePagesWithReExecute("/home/pagenotfound"));

app.UseResponseCompression();
app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.Append("Cache-Control", "public,max-age=31536000");
    }
});
app.UseStaticHttpContext();
app.UseRouting();

// The /api branch: problem-details error handling, JSON bodies for empty status codes, and
// the marketplace CORS policy. Runs only for /api requests; everything else continues
// straight into the CMS pipeline below, unchanged.
app.UseMarketplaceApi();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

