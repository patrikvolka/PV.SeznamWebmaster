using System.Text.Json;
using PV.SeznamWebmaster.Services;

namespace PV.SeznamWebmaster.ViewModels;

/// <summary>
/// View model přehledu Seznam Webmaster (Nástroje → Analytika → Seznam Webmaster → Přehled).
/// </summary>
public sealed class SeznamWebmasterStatsViewModel
{
    /// <summary>
    /// Souhrn webu ze Seznam Reporter API, nebo <c>null</c>, když není API klíč, data nebo volání selhalo.
    /// </summary>
    public JsonElement? Summary { get; set; }

    /// <summary>
    /// Historie počtu dokumentů ze Seznam Reporter API (pole záznamů s datem), nebo <c>null</c>.
    /// </summary>
    public JsonElement? History { get; set; }

    /// <summary>
    /// Chyba volání Seznam Reporter API, kterou má administrátor vidět (odmítnutý klíč, chyba API, nedostupnost),
    /// nebo <c>null</c>.
    /// </summary>
    public ReporterApiResult? ReporterError { get; set; }

    /// <summary>
    /// API klíč je platný, ale Seznam pro web zatím nemá data (HTTP 204).
    /// </summary>
    public bool ReporterNoData { get; set; }

    /// <summary>
    /// Čas načtení dat ze Seznamu v časovém pásmu webu, nebo <c>null</c>, když se data nenačítala.
    /// </summary>
    public DateTimeOffset? RetrievedAt { get; set; }

    /// <summary>
    /// Data pocházejí z mezipaměti.
    /// </summary>
    public bool FromCache { get; set; }

    /// <summary>
    /// Je vyplněný API klíč Seznam Reporter.
    /// </summary>
    public bool HasApiKey { get; set; }

    /// <summary>
    /// Je vyplněný klíč IndexNow (bez něj nejde odesílat URL).
    /// </summary>
    public bool HasIndexNowKey { get; set; }

    /// <summary>
    /// Počet sitemap v OrchardCore.Sitemaps, které lze odeslat do IndexNow.
    /// </summary>
    public int SitemapCount { get; set; }

    /// <summary>
    /// Ukázková data jsou dostupná (jen ve vývojovém prostředí).
    /// </summary>
    public bool DemoDataAvailable { get; set; }

    /// <summary>
    /// Zobrazit ukázková data místo dat ze Seznamu (vývojové prostředí a parametr <c>?demo=true</c>).
    /// </summary>
    public bool ShowDemoData { get; set; }
}
