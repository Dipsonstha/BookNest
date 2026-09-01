using LogicLayes.Branding;
using LogicLayes.CmsBuilder;
using LogicLayes.ContentSources;
using LogicLayes.DesignSystem;
using LogicLayes.ContentSources.Providers;
using LogicLayes.NodeCatalog;
using LogicLayes.Rendering;
using LogicLayes.Services.ContactUs;
using LogicLayes.Services.Message;
using LogicLayes.Services.Permission;
using Microsoft.Extensions.DependencyInjection;
using ServicesLayers.AppPageServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.Services
{
    public static class ServicesExtensions
    {
        public static IServiceCollection AppServicesExtensions(this IServiceCollection services)
        {
            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<IContactusservices, ContactusServices>();
            services.AddScoped<IAppPagesService, AppPagesServices>();
            services.AddScoped<IAppPageService, AppPageService>();
            services.AddScoped<IMessageServices, MessageServices>();

            services.AddScoped<IContentSourceProvider, ManualContentSourceProvider>();
            services.AddScoped<IContentSourceProvider, ReviewsContentSourceProvider>();
            services.AddScoped<IContentSourceProvider, MembersContentSourceProvider>();
            services.AddScoped<IContentSourceProvider, EventsContentSourceProvider>();
            services.AddScoped<IContentSourceProvider, GalleryContentSourceProvider>();
            services.AddScoped<IContentSourceRegistry, ContentSourceRegistry>();
            services.AddScoped<IPageRenderService, PageRenderService>();
            services.AddScoped<INodeRenderService, NodeRenderService>();
            services.AddScoped<ICmsBuilderService, CmsBuilderService>();
            services.AddScoped<ICmsDocumentService, CmsDocumentService>();
            services.AddScoped<IBrandingService, BrandingService>();
            services.AddSingleton<IThemeTokenSchema, ThemeTokenSchema>();
            services.AddSingleton<INodeStyleSchema, NodeStyleSchema>();
            services.AddSingleton<INodeStyleCompiler, NodeStyleCompiler>();
            services.AddScoped<IThemeService, ThemeService>();
            services.AddSingleton<INodeTypeCatalog, NodeTypeCatalog>();
            return services;
        }

    }
}
