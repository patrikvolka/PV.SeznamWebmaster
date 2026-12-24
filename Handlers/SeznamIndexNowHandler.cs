using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OrchardCore.Autoroute.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Settings;
using PV.SeznamWebmaster.Models;
using PV.SeznamWebmaster.Services;

namespace PV.SeznamWebmaster.Handlers;

/// <summary>
/// Ohlašuje Seznamu přes IndexNow změny obsahu s adresou (<see cref="AutoroutePart"/>), pokud je v nastavení zapnuté
/// automatické odesílání: publikaci (nová adresa i původní adresa po změně cesty), zrušení publikace a smazání.
/// </summary>
/// <remarks>
/// Adresy se sbírají v <see cref="IndexNowUrlCollector"/> a odešlou se jedním požadavkem na konci požadavku:
/// hromadná publikace neznamená stovky volání a chyba nebo pomalá odpověď Seznamu publikaci neblokuje.
/// U zrušené nebo smazané stránky vyhledávač adresu znovu navštíví a zjistí, že už neexistuje.
/// Položky bez AutoroutePart (widgety, menu apod.) se neodesílají.
/// </remarks>
public sealed class SeznamIndexNowHandler : ContentHandlerBase
{
    private readonly ISiteService _siteService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IndexNowUrlCollector _collector;
    private readonly ILogger _logger;

    /// <summary>
    /// Vytvoří handler.
    /// </summary>
    /// <param name="siteService">Přístup k nastavení webu.</param>
    /// <param name="httpContextAccessor">Přístup k aktuálnímu požadavku (základní adresa webu).</param>
    /// <param name="collector">Sběr adres k odeslání na konci požadavku.</param>
    /// <param name="logger">Logování.</param>
    public SeznamIndexNowHandler(
        ISiteService siteService,
        IHttpContextAccessor httpContextAccessor,
        IndexNowUrlCollector collector,
        ILogger<SeznamIndexNowHandler> logger)
    {
        _siteService = siteService;
        _httpContextAccessor = httpContextAccessor;
        _collector = collector;
        _logger = logger;
    }

    /// <inheritdoc/>
    public override async Task PublishedAsync(PublishContentContext context)
    {
        await CollectAsync(context.ContentItem);

        // Změna cesty: původní adresa už neexistuje, Seznam ji má znovu navštívit
        if (context.PreviousItem is not null)
        {
            await CollectAsync(context.PreviousItem);
        }
    }

    /// <inheritdoc/>
    public override Task UnpublishedAsync(PublishContentContext context) => CollectAsync(context.ContentItem);

    /// <inheritdoc/>
    public override Task RemovedAsync(RemoveContentContext context)
    {
        // Smazání jen konceptu ponechá publikovanou verzi beze změny adresy
        return context.NoActiveVersionLeft ? CollectAsync(context.ContentItem) : Task.CompletedTask;
    }

    /// <summary>
    /// Přidá adresu položky do <see cref="IndexNowUrlCollector"/>, pokud je automatické odesílání zapnuté
    /// a položka má adresu z Autoroute.
    /// </summary>
    /// <param name="contentItem">Položka obsahu.</param>
    private async Task CollectAsync(ContentItem contentItem)
    {
        if (!contentItem.TryGet<AutoroutePart>(out var autoroute) || (!autoroute.SetHomepage && string.IsNullOrWhiteSpace(autoroute.Path)))
        {
            return;
        }

        var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeznamWebmasterSettings>();

        if (!settings.AutoIndexEnabled || string.IsNullOrWhiteSpace(settings.IndexNowKey))
        {
            return;
        }

        var baseUrl = await SiteBaseUrl.GetAsync(_siteService, _httpContextAccessor.HttpContext?.Request);

        if (baseUrl is null)
        {
            // Mimo HTTP požadavek (např. plánovaná publikace) bez vyplněné Základní URL nelze adresu sestavit
            _logger.LogWarning(
                "IndexNow: adresu položky {ContentItemId} nelze sestavit, protože není vyplněná Základní URL webu (Nastavení → Obecné) a změna neproběhla v HTTP požadavku.",
                contentItem.ContentItemId);
            return;
        }

        // Normalizace zakóduje diakritiku a mezery v cestě Autoroute (články/nová stránka → %C4%8Dl%C3%A1nky/nov%C3%A1%20str%C3%A1nka)
        if (SiteBaseUrl.TryNormalize(SiteBaseUrl.Combine(baseUrl, autoroute.SetHomepage ? string.Empty : autoroute.Path!), out var uri))
        {
            _collector.Add(uri.AbsoluteUri);
        }
    }
}
