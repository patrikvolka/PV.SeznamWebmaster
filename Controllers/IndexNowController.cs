using Microsoft.AspNetCore.Mvc;
using OrchardCore.Settings;
using PV.SeznamWebmaster.Models;

namespace PV.SeznamWebmaster.Controllers;

/// <summary>
/// Veřejný ověřovací soubor IndexNow: na adrese <c>/{klíč}.txt</c> vrací klíč v prostém textu
/// (routa je v <see cref="Startup.Configure"/>). Soubor musí být dostupný bez licence i bez přihlášení.
/// </summary>
public sealed class IndexNowController : Controller
{
    private readonly ISiteService _siteService;

    /// <summary>
    /// Vytvoří controller.
    /// </summary>
    /// <param name="siteService">Přístup k nastavení webu.</param>
    public IndexNowController(ISiteService siteService)
    {
        _siteService = siteService;
    }

    /// <summary>
    /// Vrátí klíč IndexNow, pokud se shoduje s nastaveným klíčem, jinak 404.
    /// </summary>
    /// <param name="key">Klíč z názvu souboru.</param>
    /// <returns>Klíč jako <c>text/plain</c>, nebo 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Verify(string key)
    {
        var settings = (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeznamWebmasterSettings>();

        if (!string.IsNullOrEmpty(settings.IndexNowKey) && string.Equals(settings.IndexNowKey, key, StringComparison.Ordinal))
        {
            return Content(settings.IndexNowKey, "text/plain; charset=utf-8");
        }

        return NotFound();
    }
}
