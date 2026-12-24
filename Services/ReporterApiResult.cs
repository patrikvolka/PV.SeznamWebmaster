using System.Text.Json;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Stav volání Seznam Reporter API.
/// </summary>
public enum ReporterApiStatus
{
    /// <summary>API vrátilo data (<see cref="ReporterApiResult.Data"/>).</summary>
    Success,

    /// <summary>V nastavení chybí API klíč.</summary>
    NoKey,

    /// <summary>HTTP 204: klíč je platný, ale Seznam pro web zatím nemá data.</summary>
    NoData,

    /// <summary>HTTP 401 nebo 403: Seznam API klíč odmítl (neexistuje, je neplatný nebo nemá oprávnění).</summary>
    Unauthorized,

    /// <summary>Jiná chybová odpověď API (stavový kód je v <see cref="ReporterApiResult.HttpStatusCode"/>).</summary>
    HttpError,

    /// <summary>API nebylo dostupné (síťová chyba nebo timeout).</summary>
    NetworkError,

    /// <summary>Odpověď nebyla platný JSON.</summary>
    InvalidResponse,
}

/// <summary>
/// Výsledek volání Seznam Reporter API.
/// </summary>
/// <param name="Status">Stav volání.</param>
/// <param name="Data">
/// JSON odpovědi při stavu <see cref="ReporterApiStatus.Success"/>. Jde o samostatnou kopii
/// (<see cref="JsonElement.Clone"/>) nezávislou na <see cref="JsonDocument"/>: nevyžaduje uvolnění a smí ležet v mezipaměti.
/// </param>
/// <param name="HttpStatusCode">Stavový kód odpovědi, pokud nějaká přišla.</param>
/// <param name="Detail">Text chyby od Seznamu (pole <c>detail</c> nebo <c>title</c> z odpovědi), zkrácený.</param>
public sealed record ReporterApiResult(
    ReporterApiStatus Status,
    JsonElement? Data = null,
    int? HttpStatusCode = null,
    string? Detail = null)
{
    /// <summary>
    /// Výsledek lze uložit do mezipaměti: data nebo potvrzení, že Seznam data nemá. Chyby se neukládají,
    /// aby se po opravě (např. nového klíče) projevila hned.
    /// </summary>
    public bool IsCacheable => Status is ReporterApiStatus.Success or ReporterApiStatus.NoData;

    /// <summary>
    /// Nejdelší uchovaný text chyby od Seznamu.
    /// </summary>
    public const int MaxDetailLength = 300;

    /// <summary>
    /// Jde o chybu, kterou má administrátor vidět (ne chybějící klíč ani chybějící data).
    /// </summary>
    public bool IsError => Status is ReporterApiStatus.Unauthorized
        or ReporterApiStatus.HttpError
        or ReporterApiStatus.NetworkError
        or ReporterApiStatus.InvalidResponse;

    /// <summary>
    /// Vytáhne z chybové odpovědi API (problem details) text pole <c>detail</c>, případně <c>title</c>.
    /// </summary>
    /// <param name="content">Tělo odpovědi.</param>
    /// <returns>Zkrácený text chyby, nebo <c>null</c>, když odpověď není JSON s takovým polem.</returns>
    public static string? ExtractDetail(string content)
    {
        try
        {
            using var doc = JsonDocument.Parse(content);

            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var name in new[] { "detail", "title" })
            {
                if (doc.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    var text = value.GetString();

                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return text.Length <= MaxDetailLength ? text : text[..MaxDetailLength] + "…";
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Tělo není JSON: detail se nezobrazí, celé (zkrácené) tělo je v logu
        }

        return null;
    }
}
