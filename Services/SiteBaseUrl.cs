using Microsoft.AspNetCore.Http;
using OrchardCore.Settings;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Určení veřejné základní adresy webu pro sestavení absolutních URL odesílaných do IndexNow.
/// </summary>
public static class SiteBaseUrl
{
    /// <summary>
    /// Vrátí základní adresu webu bez koncového lomítka: <c>BaseUrl</c> z obecného nastavení webu,
    /// jinak schéma, hostitel a PathBase aktuálního požadavku.
    /// </summary>
    /// <param name="siteService">Přístup k nastavení webu.</param>
    /// <param name="request">Aktuální požadavek, nebo <c>null</c> mimo požadavek.</param>
    /// <returns>Základní adresa, nebo <c>null</c>, když ji nelze určit.</returns>
    public static async Task<string?> GetAsync(ISiteService siteService, HttpRequest? request)
    {
        var site = await siteService.GetSiteSettingsAsync();

        if (!string.IsNullOrWhiteSpace(site.BaseUrl))
        {
            return site.BaseUrl.TrimEnd('/');
        }

        return request is null ? null : $"{request.Scheme}://{request.Host}{request.PathBase}";
    }

    /// <summary>
    /// Spojí základní adresu a relativní cestu jedním lomítkem.
    /// </summary>
    /// <param name="baseUrl">Základní adresa bez koncového lomítka.</param>
    /// <param name="path">Relativní cesta (s lomítkem na začátku i bez něj).</param>
    /// <returns>Absolutní URL.</returns>
    public static string Combine(string baseUrl, string path) => $"{baseUrl}/{path.TrimStart('/')}";

    /// <summary>
    /// Převede adresu na absolutní http(s) URL v kódovaném tvaru (diakritika a mezery jako <c>%XX</c>).
    /// </summary>
    /// <param name="url">Adresa k normalizaci.</param>
    /// <param name="normalized">Normalizovaná adresa.</param>
    /// <returns><c>true</c>, pokud jde o absolutní adresu se schématem http nebo https.</returns>
    public static bool TryNormalize(string? url, out Uri normalized)
    {
        normalized = null!;

        if (string.IsNullOrWhiteSpace(url)
            || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return false;
        }

        normalized = new Uri(uri.AbsoluteUri);
        return true;
    }

    /// <summary>
    /// Zjistí, zda adresa patří k webu: stejný hostitel jako základní adresa a cesta pod její cestou (PathBase tenantu).
    /// Schéma se neporovnává, za proxy bez forwarded headers může sitemapa obsahovat http místo https.
    /// </summary>
    /// <param name="url">Absolutní adresa stránky.</param>
    /// <param name="baseUri">Základní adresa webu.</param>
    /// <returns><c>true</c>, pokud ji lze odeslat s klíčem IndexNow tohoto webu.</returns>
    public static bool BelongsTo(Uri url, Uri baseUri)
    {
        if (!string.Equals(url.IdnHost, baseUri.IdnHost, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var basePath = baseUri.AbsolutePath.TrimEnd('/');

        return basePath.Length == 0
            || string.Equals(url.AbsolutePath.TrimEnd('/'), basePath, StringComparison.OrdinalIgnoreCase)
            || url.AbsolutePath.StartsWith(basePath + "/", StringComparison.OrdinalIgnoreCase);
    }
}
