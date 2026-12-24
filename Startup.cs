using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.ResourceManagement;
using OrchardCore.Security.Permissions;
using PV.SeznamWebmaster.Drivers;
using PV.SeznamWebmaster.Filters;
using PV.SeznamWebmaster.Handlers;
using PV.SeznamWebmaster.Services;

namespace PV.SeznamWebmaster;

/// <summary>
/// Registrace služeb modulu Seznam Webmaster.
/// </summary>
public sealed class Startup : StartupBase
{
    /// <inheritdoc/>
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IPermissionProvider, Permissions>();
        services.AddNavigationProvider<AdminMenu>();
        services.AddSiteDisplayDriver<SeznamWebmasterSettingsDisplayDriver>();
        services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();

        // Šifrování API klíče v site settings (Data Protection tenantu)
        services.AddScoped<SeznamApiKeyProtector>();

        // Typovaný klient s omezeným timeoutem: při výpadku Seznamu nesmí administrace ani publikace viset 100 s (výchozí timeout)
        services.AddHttpClient<ISeznamWebmasterService, SeznamWebmasterService>(client => client.Timeout = SeznamWebmasterService.RequestTimeout);

        // Ověřovací meta tag <meta name="seznam-wmt" …> do stránek webu
        services.AddScoped<SeznamWebmasterFilter>();
        services.Configure<MvcOptions>(options => options.Filters.AddService<SeznamWebmasterFilter>());

        // Automatické ohlášení změn obsahu do IndexNow (publikace, zrušení publikace, smazání), jedním požadavkem na konci požadavku
        services.AddScoped<IndexNowUrlCollector>();
        services.AddScoped<IContentHandler, SeznamIndexNowHandler>();
    }

    /// <inheritdoc/>
    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        // Ověřovací soubor IndexNow v kořeni webu ({klíč}.txt). Omezení na tvar klíče IndexNow (8–128 znaků a–z, A–Z, 0–9, „-“),
        // aby routa nezachytávala jiné .txt soubory (robots.txt, llms.txt).
        routes.MapAreaControllerRoute(
            name: "PV.SeznamWebmaster.IndexNowKey",
            areaName: "PV.SeznamWebmaster",
            pattern: "{key:regex(^[a-zA-Z0-9-]{{8,128}}$)}.txt",
            defaults: new { controller = "IndexNow", action = "Verify" }
        );
    }
}
