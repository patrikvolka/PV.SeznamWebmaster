using System.Net;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Stav odeslání adres do IndexNow Seznamu.
/// </summary>
public enum IndexNowStatus
{
    /// <summary>Seznam přijal všechny dávky (HTTP 200 nebo 202), případně nebylo co odeslat (index sitemap).</summary>
    Success,

    /// <summary>V nastavení chybí klíč IndexNow.</summary>
    NoKey,

    /// <summary>Žádná platná adresa tohoto webu k odeslání (prázdný seznam, neplatné nebo cizí adresy).</summary>
    NoValidUrls,

    /// <summary>HTTP 400: Seznam považuje požadavek za neplatný.</summary>
    BadRequest,

    /// <summary>HTTP 403: Seznam neověřil klíč (soubor s klíčem není dostupný nebo neobsahuje klíč).</summary>
    KeyNotVerified,

    /// <summary>HTTP 422: adresy nepatří k webu, pro který platí klíč.</summary>
    UrlsNotAllowed,

    /// <summary>HTTP 429: příliš mnoho požadavků.</summary>
    TooManyRequests,

    /// <summary>Jiná chybová odpověď Seznamu (stavový kód je v <see cref="IndexNowResult.HttpStatusCode"/>).</summary>
    HttpError,

    /// <summary>Seznam nebyl dostupný (síťová chyba nebo timeout).</summary>
    NetworkError,

    /// <summary>Sitemapu nešlo stáhnout nebo přečíst.</summary>
    SitemapError,
}

/// <summary>
/// Výsledek odeslání adres do IndexNow.
/// </summary>
/// <param name="Status">Stav odeslání.</param>
/// <param name="SubmittedCount">Počet adres, které Seznam přijal (při selhání pozdější dávky počet adres z dřívějších dávek).</param>
/// <param name="HttpStatusCode">Stavový kód odpovědi Seznamu, pokud nějaká přišla.</param>
/// <param name="KeyLocation">Adresa souboru s klíčem, kterou modul Seznamu poslal (pro hlášku u stavu 403).</param>
public sealed record IndexNowResult(
    IndexNowStatus Status,
    int SubmittedCount = 0,
    int? HttpStatusCode = null,
    string? KeyLocation = null)
{
    /// <summary>
    /// Odeslání proběhlo celé bez chyby.
    /// </summary>
    public bool Succeeded => Status == IndexNowStatus.Success;

    /// <summary>
    /// Převede chybový stavový kód odpovědi IndexNow na <see cref="IndexNowStatus"/>.
    /// </summary>
    /// <param name="statusCode">Stavový kód odpovědi.</param>
    /// <returns>Odpovídající stav.</returns>
    public static IndexNowStatus FromHttpStatus(HttpStatusCode statusCode) => statusCode switch
    {
        System.Net.HttpStatusCode.BadRequest => IndexNowStatus.BadRequest,
        System.Net.HttpStatusCode.Forbidden => IndexNowStatus.KeyNotVerified,
        System.Net.HttpStatusCode.UnprocessableEntity => IndexNowStatus.UrlsNotAllowed,
        System.Net.HttpStatusCode.TooManyRequests => IndexNowStatus.TooManyRequests,
        _ => IndexNowStatus.HttpError,
    };
}
