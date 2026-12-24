namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Data přehledu ze Seznam Reporter API: souhrn a historie webu načtené jedním (paralelním) dotazem.
/// </summary>
/// <param name="Summary">Výsledek volání souhrnu webu (<c>/wm-api/web</c>).</param>
/// <param name="History">Výsledek volání historie dokumentů (<c>/wm-api/web/documents-history</c>).</param>
/// <param name="RetrievedAtUtc">Čas načtení ze Seznamu (UTC).</param>
/// <param name="FromCache">Data pocházejí z mezipaměti, ne z právě provedeného volání.</param>
public sealed record ReporterData(
    ReporterApiResult Summary,
    ReporterApiResult History,
    DateTimeOffset RetrievedAtUtc,
    bool FromCache)
{
    /// <summary>
    /// První chyba, kterou má administrátor vidět (přednost má historie, ze které se kreslí přehled), nebo <c>null</c>.
    /// </summary>
    public ReporterApiResult? Error => History.IsError ? History : Summary.IsError ? Summary : null;

    /// <summary>
    /// Klíč je platný, ale Seznam pro web zatím nemá data (HTTP 204 u historie i souhrnu).
    /// </summary>
    public bool NoData => History.Status == ReporterApiStatus.NoData && Summary.Status == ReporterApiStatus.NoData;
}
