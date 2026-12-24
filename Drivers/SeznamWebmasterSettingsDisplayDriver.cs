using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;
using PV.SeznamWebmaster.Models;
using PV.SeznamWebmaster.Services;
using PV.SeznamWebmaster.ViewModels;

namespace PV.SeznamWebmaster.Drivers;

/// <summary>
/// Editor nastavení Seznam Webmaster v administraci (Nastavení → Seznam Webmaster).
/// </summary>
public sealed class SeznamWebmasterSettingsDisplayDriver : SiteDisplayDriver<SeznamWebmasterSettings>
{
    /// <summary>
    /// Skupina nastavení (část URL stránky nastavení).
    /// </summary>
    public const string GroupId = "seznamwebmaster";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly SeznamApiKeyProtector _apiKeyProtector;

    /// <summary>
    /// Vytvoří driver.
    /// </summary>
    /// <param name="httpContextAccessor">Přístup k aktuálnímu požadavku (uživatel).</param>
    /// <param name="authorizationService">Ověření oprávnění.</param>
    /// <param name="apiKeyProtector">Šifrování API klíče.</param>
    public SeznamWebmasterSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        SeznamApiKeyProtector apiKeyProtector)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _apiKeyProtector = apiKeyProtector;
    }

    /// <inheritdoc/>
    protected override string SettingsGroupId => GroupId;

    /// <inheritdoc/>
    public override async Task<IDisplayResult?> EditAsync(ISite site, SeznamWebmasterSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageSeznamWebmaster))
        {
            return null;
        }

        return Initialize<SeznamWebmasterSettingsViewModel>("SeznamWebmasterSettings_Edit", model =>
            {
                // API klíč se nikdy nevypisuje, view dostane jen příznak „klíč je uložený“
                model.HasApiKey = !string.IsNullOrEmpty(settings.ApiKey);
                model.IndexNowKey = settings.IndexNowKey;
                model.VerificationCode = settings.VerificationCode;
                model.AutoIndexEnabled = settings.AutoIndexEnabled;
            })
            .Location("Content:5")
            .OnGroup(GroupId);
    }

    /// <inheritdoc/>
    public override async Task<IDisplayResult?> UpdateAsync(ISite site, SeznamWebmasterSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, Permissions.ManageSeznamWebmaster))
        {
            return null;
        }

        var viewModel = new SeznamWebmasterSettingsViewModel();

        // Neplatný formulář: nic neměnit, OC zobrazí chyby validace a nastavení neuloží
        if (!await context.Updater.TryUpdateModelAsync(viewModel, Prefix))
        {
            return await EditAsync(site, settings, context);
        }

        if (viewModel.ClearApiKey)
        {
            settings.ApiKey = null;
        }
        else if (!string.IsNullOrWhiteSpace(viewModel.ApiKey))
        {
            // Prázdné pole hesla = ponechat uložený klíč. Nový klíč se ukládá zašifrovaný.
            settings.ApiKey = _apiKeyProtector.Protect(viewModel.ApiKey.Trim());
        }

        settings.IndexNowKey = viewModel.IndexNowKey?.Trim();
        settings.VerificationCode = viewModel.VerificationCode?.Trim();
        settings.AutoIndexEnabled = viewModel.AutoIndexEnabled;

        // Restart tenantu není potřeba: nastavení se čte při každém použití přes ISiteService
        return await EditAsync(site, settings, context);
    }
}
