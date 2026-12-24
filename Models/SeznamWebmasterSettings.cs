namespace PV.SeznamWebmaster.Models;

/// <summary>
/// Nastavení modulu uložené v site settings (klíč <c>SeznamWebmasterSettings</c>).
/// </summary>
public sealed class SeznamWebmasterSettings
{
    /// <summary>
    /// API klíč Seznam Reporter (Webmaster API) pro čtení statistik indexace, zašifrovaný přes
    /// <see cref="Services.SeznamApiKeyProtector"/> (starší data mohou obsahovat prostý text). V editoru se nikdy nevypisuje.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Klíč IndexNow (8–128 znaků a–z, A–Z, 0–9, „-“). Web ho vrací na adrese <c>/{klíč}.txt</c>.
    /// </summary>
    public string? IndexNowKey { get; set; }

    /// <summary>
    /// Ověřovací kód z Seznam Webmaster, vkládá se jako <c>&lt;meta name="seznam-wmt" content="…"&gt;</c>.
    /// </summary>
    public string? VerificationCode { get; set; }

    /// <summary>
    /// Po publikaci položky s adresou (AutoroutePart) automaticky odeslat její URL do IndexNow.
    /// </summary>
    public bool AutoIndexEnabled { get; set; } = true;
}
