using System.ComponentModel.DataAnnotations;

namespace PV.SeznamWebmaster.ViewModels;

/// <summary>
/// View model editoru nastavení (Nastavení → Seznam Webmaster).
/// </summary>
/// <remarks>
/// Nesmí být <c>sealed</c>: <c>Initialize&lt;T&gt;()</c> v display driveru z něj vytváří shape jako dynamickou proxy (Castle).
/// U zapečetěné třídy driver spadne na <see cref="TypeLoadException"/> a stránka nastavení vrátí 404.
/// </remarks>
public class SeznamWebmasterSettingsViewModel
{
    /// <summary>
    /// Nově zadaný API klíč Seznam Reporter. Prázdná hodnota ponechá uložený klíč.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Příznak, že je API klíč uložený (pole hesla se nepředvyplňuje).
    /// </summary>
    public bool HasApiKey { get; set; }

    /// <summary>
    /// Smazat uložený API klíč.
    /// </summary>
    public bool ClearApiKey { get; set; }

    /// <summary>
    /// Klíč IndexNow.
    /// </summary>
    [RegularExpression("^[a-zA-Z0-9-]{8,128}$", ErrorMessage = "Klíč IndexNow musí mít 8 až 128 znaků a smí obsahovat jen písmena bez diakritiky, číslice a pomlčku.")]
    public string? IndexNowKey { get; set; }

    /// <summary>
    /// Ověřovací kód pro meta tag <c>seznam-wmt</c>.
    /// </summary>
    public string? VerificationCode { get; set; }

    /// <summary>
    /// Automaticky odesílat URL publikovaného obsahu do IndexNow.
    /// </summary>
    public bool AutoIndexEnabled { get; set; }
}
