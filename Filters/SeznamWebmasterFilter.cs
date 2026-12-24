using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrchardCore.Admin;
using OrchardCore.ResourceManagement;
using OrchardCore.Settings;
using PV.SeznamWebmaster.Models;

namespace PV.SeznamWebmaster.Filters;

/// <summary>
/// Vkládá do hlavičky stránek webu ověřovací meta tag Seznam Webmaster (<c>&lt;meta name="seznam-wmt" …&gt;</c>).
/// Téma musí vykreslovat <c>&lt;resources type="Meta" /&gt;</c> (běžná součást layoutu OrchardCore).
/// </summary>
public sealed class SeznamWebmasterFilter : IAsyncResultFilter
{
    private readonly ISiteService _siteService;
    private readonly IResourceManager _resourceManager;

    /// <summary>
    /// Vytvoří filtr.
    /// </summary>
    /// <param name="siteService">Přístup k nastavení webu.</param>
    /// <param name="resourceManager">Správce prostředků stránky (meta tagy).</param>
    public SeznamWebmasterFilter(ISiteService siteService, IResourceManager resourceManager)
    {
        _siteService = siteService;
        _resourceManager = resourceManager;
    }

    /// <inheritdoc/>
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        // Jen stránky webu: ne API, ne administrace
        if ((context.Result is ViewResult || context.Result is PageResult) && !AdminAttribute.IsApplied(context.HttpContext))
        {
            var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeznamWebmasterSettings>();

            if (!string.IsNullOrWhiteSpace(settings.VerificationCode))
            {
                _resourceManager.RegisterMeta(new MetaEntry
                {
                    Name = "seznam-wmt",
                    Content = settings.VerificationCode,
                });
            }
        }

        await next();
    }
}
