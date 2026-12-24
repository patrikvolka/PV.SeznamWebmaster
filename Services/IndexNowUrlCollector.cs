using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell.Scope;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Sbírá adresy změněného obsahu během jednoho požadavku (shell scope) a na jeho konci je pošle do IndexNow
/// jedním voláním <see cref="ISeznamWebmasterService.SubmitUrlsToIndexNowAsync"/> (jeden POST až na 10 000 adres).
/// </summary>
/// <remarks>
/// Registrovaný jako scoped. Odložená úloha se zaregistruje při první přidané adrese a odkazuje na tuto instanci,
/// protože OrchardCore spouští odložené úlohy v novém scope, kde by nová instance kolektoru byla prázdná.
/// </remarks>
public sealed class IndexNowUrlCollector
{
    private readonly HashSet<string> _urls = new(StringComparer.Ordinal);
    private bool _deferredTaskRegistered;

    /// <summary>
    /// Přidá adresu k odeslání na konci požadavku.
    /// </summary>
    /// <param name="url">Normalizovaná absolutní adresa stránky.</param>
    public void Add(string url)
    {
        _urls.Add(url);

        if (_deferredTaskRegistered)
        {
            return;
        }

        _deferredTaskRegistered = true;

        ShellScope.AddDeferredTask(async scope =>
        {
            if (_urls.Count == 0)
            {
                return;
            }

            var seznamService = scope.ServiceProvider.GetRequiredService<ISeznamWebmasterService>();
            var result = await seznamService.SubmitUrlsToIndexNowAsync(_urls.ToList());

            if (!result.Succeeded)
            {
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<IndexNowUrlCollector>>();
                logger.LogWarning(
                    "Automatické odeslání {Count} adres do IndexNow selhalo se stavem {Status} (přijato {SubmittedCount}).",
                    _urls.Count, result.Status, result.SubmittedCount);
            }
        });
    }
}
