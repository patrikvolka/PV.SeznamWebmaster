using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Šifrování API klíče Seznam Reporter v site settings přes ASP.NET Core Data Protection (klíče tenantu OrchardCore).
/// </summary>
/// <remarks>
/// Starší verze modulu ukládala klíč jako prostý text. <see cref="Unprotect"/> takovou hodnotu (nejde dešifrovat)
/// vrátí beze změny, takže modul dál funguje. Zašifruje se při příštím uložení nastavení s novým klíčem.
/// Zašifrovaná hodnota se nedá přenést na jiný server ani tenant (export nastavení, recept): tam je potřeba klíč zadat znovu.
/// </remarks>
public sealed class SeznamApiKeyProtector
{
    /// <summary>
    /// Účel (purpose) chrániče Data Protection.
    /// </summary>
    public const string Purpose = "PV.SeznamWebmaster.ApiKey";

    private readonly IDataProtector _protector;

    /// <summary>
    /// Vytvoří chránič.
    /// </summary>
    /// <param name="dataProtectionProvider">Poskytovatel Data Protection tenantu.</param>
    public SeznamApiKeyProtector(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector(Purpose);
    }

    /// <summary>
    /// Zašifruje API klíč pro uložení.
    /// </summary>
    /// <param name="apiKey">API klíč v prostém textu.</param>
    /// <returns>Zašifrovaná hodnota.</returns>
    public string Protect(string apiKey) => _protector.Protect(apiKey);

    /// <summary>
    /// Dešifruje uložený API klíč.
    /// </summary>
    /// <param name="storedValue">Uložená hodnota (zašifrovaná, nebo u starších dat prostý text).</param>
    /// <returns>API klíč v prostém textu, nebo <c>null</c>, když není uložený.</returns>
    public string? Unprotect(string? storedValue)
    {
        if (string.IsNullOrWhiteSpace(storedValue))
        {
            return null;
        }

        try
        {
            return _protector.Unprotect(storedValue);
        }
        catch (CryptographicException)
        {
            // Hodnota uložená starší verzí modulu jako prostý text
            return storedValue;
        }
    }
}
