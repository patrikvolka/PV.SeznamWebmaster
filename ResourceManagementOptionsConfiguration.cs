using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace PV.SeznamWebmaster;

/// <summary>
/// Registrace statických prostředků modulu (wwwroot) pro Resource Manager.
/// Soubory z wwwroot modulu jsou dostupné pod <c>~/PV.SeznamWebmaster/...</c>.
/// </summary>
/// <remarks>
/// Chart.js má pevnou verzi a lokální kopii (<c>wwwroot/lib/chart.js</c>).
/// CDN s kontrolou integrity (SRI) se použije jen při zapnutém „Use CDN“ v nastavení OrchardCore. Při přechodu
/// na novou verzi Chart.js je potřeba vyměnit lokální soubor, URL i hash.
/// </remarks>
public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
{
    /// <summary>Název prostředku knihovny Chart.js.</summary>
    public const string ChartJsResourceName = "PV.SeznamWebmaster.ChartJs";

    /// <summary>Název prostředku skriptu přehledu (graf vývoje, závisí na Chart.js).</summary>
    public const string DashboardResourceName = "PV.SeznamWebmaster.Dashboard";

    /// <summary>Název prostředku skriptu editoru nastavení (generování klíče IndexNow).</summary>
    public const string SettingsResourceName = "PV.SeznamWebmaster.Settings";

    /// <summary>Verze Chart.js (lokální kopie i CDN).</summary>
    private const string ChartJsVersion = "4.4.7";

    /// <summary>Verze vlastních prostředků modulu (= verze OrchardCore).</summary>
    private const string ModuleVersion = "3.0.2";

    private static readonly ResourceManifest _manifest;

    /// <summary>
    /// Sestaví manifest prostředků modulu.
    /// </summary>
    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest
            .DefineScript(ChartJsResourceName)
            .SetUrl("~/PV.SeznamWebmaster/lib/chart.js/chart.umd.min.js")
            .SetCdn($"https://cdn.jsdelivr.net/npm/chart.js@{ChartJsVersion}/dist/chart.umd.min.js")
            .SetCdnIntegrity("sha384-vsrfeLOOY6KuIYKDlmVH5UiBmgIdB1oEf7p01YgWHuqmOHfZr374+odEv96n9tNC")
            .SetVersion(ChartJsVersion);

        _manifest
            .DefineScript(DashboardResourceName)
            .SetUrl("~/PV.SeznamWebmaster/js/dashboard.js")
            .SetDependencies(ChartJsResourceName)
            .SetVersion(ModuleVersion);

        _manifest
            .DefineScript(SettingsResourceName)
            .SetUrl("~/PV.SeznamWebmaster/js/settings.js")
            .SetVersion(ModuleVersion);
    }

    /// <inheritdoc/>
    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
