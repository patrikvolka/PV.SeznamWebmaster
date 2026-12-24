using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;
using PV.SeznamWebmaster.Drivers;

namespace PV.SeznamWebmaster;

/// <summary>
/// Položky administrace: přehled (Nástroje → Analytika → Seznam Webmaster) a nastavení (Nastavení → Seznam Webmaster).
/// </summary>
public sealed class AdminMenu : AdminNavigationProvider
{
    /// <summary>
    /// Cesta na přehled modulu.
    /// </summary>
    private static readonly RouteValueDictionary _dashboardRouteValues = new()
    {
        { "area", "PV.SeznamWebmaster" },
    };

    /// <summary>
    /// Cesta na skupinu nastavení modulu ve stránce Nastavení OrchardCore.
    /// </summary>
    private static readonly RouteValueDictionary _settingsRouteValues = new()
    {
        { "area", "OrchardCore.Settings" },
        { "groupId", SeznamWebmasterSettingsDisplayDriver.GroupId },
    };

    /// <summary>
    /// Lokalizace textů menu.
    /// </summary>
    internal readonly IStringLocalizer S;

    /// <summary>
    /// Vytvoří poskytovatele menu.
    /// </summary>
    /// <param name="stringLocalizer">Lokalizace.</param>
    public AdminMenu(IStringLocalizer<AdminMenu> stringLocalizer)
    {
        S = stringLocalizer;
    }

    /// <inheritdoc/>
    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Tools"], tools => tools
                .Add(S["Analytics"], analytics => analytics
                    .Add(S["Seznam Webmaster"], "4", seznam => seznam
                        .Add(S["Dashboard"], "1", entry => entry
                            .Action("Index", "Admin", _dashboardRouteValues)
                            .Permission(Permissions.ManageSeznamWebmaster)
                            .LocalNav()
                        ),
                        priority: 5)
                )
            );

        builder
            .Add(S["Settings"], settings => settings
                .Add(S["Seznam Webmaster"], S["Seznam Webmaster"].PrefixPosition(), seznam => seznam
                    .AddClass("seznam-webmaster")
                    .Id("seznamwebmaster")
                    .Action("Index", "Admin", _settingsRouteValues)
                    .Permission(Permissions.ManageSeznamWebmaster)
                    .LocalNav()
                )
            );

        return ValueTask.CompletedTask;
    }
}
