# PV Seznam Webmaster for Orchard Core

**English** · [Čeština](README.cs.md)

An [Orchard Core](https://orchardcore.net) 3.0.1 (.NET 10) module for [Seznam.cz](https://www.seznam.cz), the Czech
search engine. It notifies Seznam of content changes through the [IndexNow](https://www.indexnow.org) protocol
(automatically after publishing, manually, or in bulk from sitemaps), adds the Seznam Webmaster verification meta tag
and shows indexing statistics from the Seznam Reporter API in the admin.

IndexNow only tells the search engine that a URL has changed. Whether and when a page appears in the results is up to
Seznam.

A non-technical guide for site administrators is in [GUIDE.md](GUIDE.md) (Czech: [NAVOD.md](NAVOD.md)).

License: [MIT](LICENSE).

---

## 0. Installation

Requirements: Orchard Core 3.0.1, .NET 10.

1. Clone the repository next to your Orchard Core host application.
2. Add a reference to the module in the host application project:

   ```xml
   <ProjectReference Include="..\PV.SeznamWebmaster\PV.SeznamWebmaster.csproj" />
   ```

3. Build and run the application.
4. In the admin, enable the "Seznam Webmaster" feature on the **Features** page.
5. Optional: for the Czech admin UI, copy `Localization/cs/PV.SeznamWebmaster.cs.po` to the `Localization/cs/` folder
   of your host application.
6. The settings are described in [GUIDE.md](GUIDE.md).

## 1. Feature and dependencies

| | |
| --- | --- |
| Feature ID | `PV.SeznamWebmaster` |
| Name / category | Seznam Webmaster / SEO |
| Manifest dependencies | `OrchardCore.Settings`, `OrchardCore.Resources`, `OrchardCore.Contents`, `OrchardCore.Sitemaps` |
| NuGet | `OrchardCore.*` 3.0.1 only: Admin.Abstractions, Autoroute.Core, ContentManagement, DisplayManagement, Module.Targets, Navigation.Core, ResourceManagement, Settings, Sitemaps.Abstractions |

The module version matches the Orchard Core version it is built for. NuGet audit may report vulnerable transitive
packages of Orchard Core (MySqlConnector, System.Security.Cryptography.Pkcs); you can enforce newer versions in the
host application.

## 2. Project structure

| Path | Contents |
| --- | --- |
| `Startup.cs` | registration of services, filter, handler, resources and the `/{key}.txt` route |
| `AdminMenu.cs`, `Permissions.cs` | admin menu items and the `ManageSeznamWebmaster` permission |
| `Models/SeznamWebmasterSettings.cs` | site settings |
| `Services/SeznamWebmasterService.cs` | `ISeznamWebmasterService`: IndexNow and the Seznam Reporter API (typed `HttpClient`) |
| `Services/IndexNowUrlCollector.cs` | collects URLs during a request and submits them in one call at its end |
| `Services/IndexNowResult.cs`, `ReporterApiResult.cs`, `ReporterData.cs` | call results: status, data, HTTP status code |
| `Services/SeznamApiKeyProtector.cs` | encryption of the API key (Data Protection) |
| `Services/SiteBaseUrl.cs` | base URL of the site, URL normalization and ownership check |
| `Filters/SeznamWebmasterFilter.cs` | adds the `seznam-wmt` meta tag |
| `Handlers/SeznamIndexNowHandler.cs` | reports publishing, unpublishing and deletion of content |
| `Drivers/SeznamWebmasterSettingsDisplayDriver.cs` | settings editor |
| `Controllers/AdminController.cs` | dashboard, manual URL submission, sitemap submission |
| `Controllers/IndexNowController.cs` | public IndexNow key file |
| `wwwroot/js/` | dashboard chart and key generation |
| `wwwroot/lib/chart.js/` | local copy of [Chart.js](https://www.chartjs.org/) 4.4.7 (MIT license) |
| `Localization/cs/` | Czech translation |

## 3. Settings (`SeznamWebmasterSettings`)

Stored in site settings and read on every use, so saving does not require a tenant restart. The settings group is
`seznamwebmaster`.

| Property | Default | Meaning |
| --- | --- | --- |
| `VerificationCode` | `null` | content of the `seznam-wmt` meta tag |
| `ApiKey` | `null` | Seznam Reporter API key, encrypted; never written back to the form |
| `IndexNowKey` | `null` | IndexNow key, validated by `^[a-zA-Z0-9-]{8,128}$` |
| `AutoIndexEnabled` | `true` | report published, unpublished and deleted content with a URL |

The API key is encrypted with the tenant's Data Protection keys (purpose `PV.SeznamWebmaster.ApiKey`). It cannot be
transferred to another server or tenant by exporting the settings and has to be entered again there.

## 4. How it works

### Automatic submission

`SeznamIndexNowHandler` runs when `AutoIndexEnabled` is on, an IndexNow key is set and the item has an `AutoroutePart`
with a path (or is the homepage):

- `PublishedAsync` – the URL of the published version and of the previous one, so a changed path is reported too,
- `UnpublishedAsync` – the URL of the unpublished page,
- `RemovedAsync` – the URL of the deleted item, only when no active version is left.

Items without Autoroute (widgets, menus) are not submitted. The handler only adds URLs to the scoped
`IndexNowUrlCollector`. The collector registers a single `ShellScope.AddDeferredTask`, which sends all the URLs in one
call after the request completes. A bulk publish therefore means one request, and an outage at Seznam does not block
publishing; a failure is only logged.

### IndexNow

`POST https://search.seznam.cz/indexnow` with `{ host, key, keyLocation, urlList }`, up to 10,000 URLs per request
(more in batches, stopping at the first rejected one). `keyLocation` includes the tenant's `PathBase`. URLs are
normalized (diacritics as `%XX`); invalid URLs and URLs of other sites are dropped.

`SubmitSitemapToIndexNowAsync` downloads a sitemap over HTTP and reads it with a hardened `XmlReader` (no DTD, no
resolver, at most 50,000,000 characters). Sitemap indexes are skipped.

### Seznam Reporter API

`GET https://reporter.seznam.cz/wm-api/web` (summary) and `…/web/documents-history` (history) run concurrently. The
result is kept in `IMemoryCache` for one hour under a key made of the tenant name and a fingerprint of the API key.
Errors are not cached. The API requires the key in the query string, so request URLs are never logged by the module.

### Base URL

`BaseUrl` from the general site settings, otherwise the scheme, host and `PathBase` of the current request. Fill in
`BaseUrl` when the site runs behind a reverse proxy without forwarded headers, or uses scheduled publishing: outside an
HTTP request the URL cannot be built without it, and the handler logs a warning.

## 5. Routes

| Route | Description |
| --- | --- |
| `/Admin/PV.SeznamWebmaster/Admin/Index` | dashboard; `?refresh=true` bypasses the cache |
| `POST …/Admin/ForceIndex` | submits one absolute URL of this site |
| `POST …/Admin/SubmitAllSitemaps` | submits URLs from all enabled sitemaps |
| `/{key}.txt` | IndexNow key file as `text/plain`, otherwise 404 |

The key route is constrained to the key format, so it does not capture `robots.txt` or `llms.txt`. Admin actions require
the `ManageSeznamWebmaster` permission and POST actions an antiforgery token. In the Development environment, the
dashboard can show sample data (`?demo=true`).

## 6. Permission and menu

- `ManageSeznamWebmaster`, granted to the Administrator role by default. It protects the settings, the dashboard and
  manual submission.
- Menu: **Tools → Analytics → Seznam Webmaster → Dashboard** and **Settings → Seznam Webmaster**.

## 7. Theme requirements

The theme must render `<resources type="Meta" />`, otherwise the verification meta tag is missing from the pages.

## 8. Known limitations

- The response fields of the Seznam Reporter API (`downloaded`, `stored`, `indexed`, `redirected`, `error`, `date`) have
  not been verified against real data yet; so far the API has only returned 204 (no data). Feedback is welcome.
- The summary is loaded, but the dashboard takes the current state from the last history record.
- The site must be reachable from itself at its base URL to submit sitemaps.
- The statistics cache lives in process memory; with multiple servers, each has its own.
- The permission name, the module description and the IndexNow key validation message are in Czech only.
- There are no automated tests. Changes are verified manually in a running application.

## 9. Localization

Texts in code and views are English `msgid`s with a context (`msgctxt`) per type or view. The Czech translation is
`Localization/cs/PV.SeznamWebmaster.cs.po`; copy it to the `Localization/cs/` folder of the host application (again
after every change).

## 10. Build

```powershell
dotnet build PV.SeznamWebmaster.csproj
```
