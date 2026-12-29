using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Hosting;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using OrchardCore.Settings;
using OrchardCore.Sitemaps.Models;
using OrchardCore.Sitemaps.Services;
using PV.SeznamWebmaster.Models;
using PV.SeznamWebmaster.Services;
using PV.SeznamWebmaster.ViewModels;

namespace PV.SeznamWebmaster.Controllers;

/// <summary>
/// Administrace modulu: přehled statistik ze Seznam Reporter API a ruční odesílání URL a sitemap do IndexNow.
/// Modul nevyžaduje licenci.
/// </summary>
[Authorize]
public sealed class AdminController : Controller
{
    private readonly ISeznamWebmasterService _seznamService;
    private readonly ISitemapManager _sitemapManager;
    private readonly ISiteService _siteService;
    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILocalClock _localClock;

    /// <summary>
    /// Lokalizace hlášek.
    /// </summary>
    internal readonly IHtmlLocalizer H;

    /// <summary>
    /// Vytvoří controller.
    /// </summary>
    /// <param name="seznamService">Komunikace se Seznamem.</param>
    /// <param name="sitemapManager">Sitemapy z OrchardCore.Sitemaps.</param>
    /// <param name="siteService">Přístup k nastavení webu.</param>
    /// <param name="authorizationService">Ověření oprávnění.</param>
    /// <param name="notifier">Oznámení v administraci.</param>
    /// <param name="hostEnvironment">Prostředí aplikace (ukázková data jen ve vývoji).</param>
    /// <param name="localClock">Převod času načtení dat do časového pásma webu.</param>
    /// <param name="htmlLocalizer">Lokalizace.</param>
    public AdminController(
        ISeznamWebmasterService seznamService,
        ISitemapManager sitemapManager,
        ISiteService siteService,
        IAuthorizationService authorizationService,
        INotifier notifier,
        IHostEnvironment hostEnvironment,
        ILocalClock localClock,
        IHtmlLocalizer<AdminController> htmlLocalizer)
    {
        _hostEnvironment = hostEnvironment;
        _localClock = localClock;
        _seznamService = seznamService;
        _sitemapManager = sitemapManager;
        _siteService = siteService;
        _authorizationService = authorizationService;
        _notifier = notifier;
        H = htmlLocalizer;
    }

    /// <summary>
    /// Přehled: aktuální stav webu, graf vývoje a nástroje IndexNow.
    /// </summary>
    /// <param name="demo">Ve vývojovém prostředí zobrazit ukázková data místo dat ze Seznamu.</param>
    /// <param name="refresh">Načíst data ze Seznamu znovu bez mezipaměti.</param>
    /// <returns>Stránka přehledu, nebo 403 bez oprávnění.</returns>
    public async Task<IActionResult> Index(bool demo = false, bool refresh = false)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageSeznamWebmaster))
        {
            return Forbid();
        }

        var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeznamWebmasterSettings>();
        var hasApiKey = !string.IsNullOrWhiteSpace(settings.ApiKey);
        var demoDataAvailable = _hostEnvironment.IsDevelopment();

        var model = new SeznamWebmasterStatsViewModel
        {
            HasApiKey = hasApiKey,
            HasIndexNowKey = !string.IsNullOrWhiteSpace(settings.IndexNowKey),
            SitemapCount = (await GetSubmittableSitemapsAsync()).Count,
            DemoDataAvailable = demoDataAvailable,
            ShowDemoData = demo && demoDataAvailable,
        };

        if (hasApiKey && !model.ShowDemoData)
        {
            var data = await _seznamService.GetReporterDataAsync(refresh);

            model.History = ReporterCounts.FromHistory(data.History.Data);

            // Aktuální stav je v souhrnu; když chybí, použije se poslední záznam historie
            model.Current = ReporterCounts.FromSummary(data.Summary.Data) ?? model.History.LastOrDefault()?.Counts;
            model.ErrorUrls = ReporterCounts.ErrorUrlsFromSummary(data.Summary.Data);

            // Chyba se zobrazí, aby se nezaměnila za „Seznam zatím nemá data“ (např. odmítnutý API klíč)
            model.ReporterError = data.Error;
            model.ReporterNoData = data.Error is null && data.NoData;
            model.RetrievedAt = await _localClock.ConvertToLocalAsync(data.RetrievedAtUtc);
            model.FromCache = data.FromCache;
        }

        return View(model);
    }

    /// <summary>
    /// Odešle jednu zadanou URL do IndexNow.
    /// </summary>
    /// <param name="url">Absolutní URL stránky.</param>
    /// <returns>Přesměrování na přehled s oznámením.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForceIndex(string? url)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageSeznamWebmaster))
        {
            return Forbid();
        }

        if (!SiteBaseUrl.TryNormalize(url, out var uri))
        {
            await _notifier.ErrorAsync(H["Enter an absolute URL starting with http:// or https://."]);
            return RedirectToAction(nameof(Index));
        }

        // Klíč IndexNow leží jen na tomto webu: adresu jiné domény (nebo mimo cestu tenantu) by Seznam odmítl
        var baseUrl = await SiteBaseUrl.GetAsync(_siteService, Request) ?? $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

        if (!SiteBaseUrl.BelongsTo(uri, new Uri(baseUrl)))
        {
            await _notifier.ErrorAsync(H["The URL does not belong to this site ({0}). Only addresses of this site can be submitted.", baseUrl]);
            return RedirectToAction(nameof(Index));
        }

        var result = await _seznamService.SubmitUrlToIndexNowAsync(uri.AbsoluteUri);

        if (result.Succeeded)
        {
            await _notifier.SuccessAsync(H["The URL was submitted to Seznam for indexing."]);
        }
        else
        {
            await _notifier.ErrorAsync(H["Submitting the URL failed: {0}", GetFailureReason(result)]);
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Odešle do IndexNow adresy ze všech sitemap modulu OrchardCore.Sitemaps (indexy sitemap se přeskočí).
    /// </summary>
    /// <returns>Přesměrování na přehled s oznámením.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitAllSitemaps()
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageSeznamWebmaster))
        {
            return Forbid();
        }

        var sitemaps = await GetSubmittableSitemapsAsync();

        if (sitemaps.Count == 0)
        {
            await _notifier.WarningAsync(H["No sitemaps were found."]);
            return RedirectToAction(nameof(Index));
        }

        var baseUrl = await SiteBaseUrl.GetAsync(_siteService, Request) ?? $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var totalSubmitted = 0;
        var failedCount = 0;
        IndexNowResult? firstFailure = null;

        foreach (var sitemap in sitemaps)
        {
            var result = await _seznamService.SubmitSitemapToIndexNowAsync(SiteBaseUrl.Combine(baseUrl, sitemap.Path));
            totalSubmitted += result.SubmittedCount;

            // Prázdná sitemapa (nebo jen cizí adresy) není chyba, jen nemá co odeslat
            if (!result.Succeeded && result.Status != IndexNowStatus.NoValidUrls)
            {
                failedCount++;
                firstFailure ??= result;

                // Bez klíče nebo při omezení počtu požadavků nemá smysl pokračovat dalšími sitemapami
                if (result.Status is IndexNowStatus.NoKey or IndexNowStatus.TooManyRequests)
                {
                    break;
                }
            }
        }

        if (firstFailure is null)
        {
            if (totalSubmitted > 0)
            {
                await _notifier.SuccessAsync(H["The sitemaps were processed, {0} URL(s) were submitted for indexing.", totalSubmitted]);
            }
            else
            {
                await _notifier.WarningAsync(H["The sitemaps contain no addresses of this site."]);
            }
        }
        else if (totalSubmitted > 0)
        {
            await _notifier.WarningAsync(H["{0} URL(s) were submitted, but {1} sitemap(s) failed: {2}", totalSubmitted, failedCount, GetFailureReason(firstFailure)]);
        }
        else
        {
            await _notifier.ErrorAsync(H["Processing the sitemaps failed: {0}", GetFailureReason(firstFailure)]);
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Vrátí srozumitelný důvod neúspěšného odeslání do IndexNow.
    /// </summary>
    /// <param name="result">Neúspěšný výsledek odeslání.</param>
    /// <returns>Lokalizovaný důvod.</returns>
    private LocalizedHtmlString GetFailureReason(IndexNowResult result) => result.Status switch
    {
        IndexNowStatus.NoKey => H["The IndexNow key is not set in the settings."],
        IndexNowStatus.NoValidUrls => H["There is no valid address of this site to submit."],
        IndexNowStatus.BadRequest => H["Seznam rejected the request as invalid (HTTP 400)."],
        IndexNowStatus.KeyNotVerified => H["Seznam could not verify the IndexNow key (HTTP 403). Check that the address {0} opens and shows the key.", result.KeyLocation ?? string.Empty],
        IndexNowStatus.UrlsNotAllowed => H["Seznam rejected the addresses because they do not belong to the site of the key (HTTP 422)."],
        IndexNowStatus.TooManyRequests => H["Seznam is receiving too many requests (HTTP 429). Try again later."],
        IndexNowStatus.NetworkError => H["Seznam could not be reached. Try again later."],
        IndexNowStatus.SitemapError => H["The sitemap could not be downloaded or read."],
        _ => H["Seznam returned an error (HTTP {0}).", result.HttpStatusCode?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "?"],
    };

    /// <summary>
    /// Vrátí zapnuté sitemapy s cestou, bez indexů sitemap.
    /// </summary>
    /// <remarks>
    /// Typ <c>SitemapIndex</c> je v sestavení modulu OrchardCore.Sitemaps (ne v Abstractions), proto se porovnává podle názvu typu.
    /// Kdyby se název změnil, index sitemap přeskočí i <see cref="ISeznamWebmasterService.SubmitSitemapToIndexNowAsync"/>.
    /// </remarks>
    private async Task<List<SitemapType>> GetSubmittableSitemapsAsync()
    {
        var sitemaps = await _sitemapManager.GetSitemapsAsync();

        return sitemaps
            .Where(s => s.Enabled && s.GetType().Name != "SitemapIndex" && !string.IsNullOrWhiteSpace(s.Path))
            .ToList();
    }
}
