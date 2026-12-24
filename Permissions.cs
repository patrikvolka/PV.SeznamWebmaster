using OrchardCore.Security.Permissions;

namespace PV.SeznamWebmaster;

/// <summary>
/// Oprávnění modulu Seznam Webmaster.
/// </summary>
public sealed class Permissions : IPermissionProvider
{
    /// <summary>
    /// Správa nastavení Seznam Webmaster, zobrazení statistik a ruční odesílání URL do IndexNow.
    /// </summary>
    public static readonly Permission ManageSeznamWebmaster = new("ManageSeznamWebmaster", "Spravovat Seznam Webmaster");

    private readonly IEnumerable<Permission> _allPermissions =
    [
        ManageSeznamWebmaster,
    ];

    /// <inheritdoc/>
    public Task<IEnumerable<Permission>> GetPermissionsAsync() => Task.FromResult(_allPermissions);

    /// <inheritdoc/>
    public IEnumerable<PermissionStereotype> GetDefaultStereotypes()
    {
        return
        [
            new PermissionStereotype
            {
                Name = "Administrator",
                Permissions = _allPermissions,
            },
        ];
    }
}
