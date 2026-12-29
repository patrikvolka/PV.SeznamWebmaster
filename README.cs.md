# PV Seznam Webmaster pro Orchard Core

[English](README.md) · **Čeština**

Modul OrchardCore 3.0.1 (.NET 10) pro vyhledávač Seznam.cz. Vkládá ověřovací meta tag Seznam Webmaster, v administraci
zobrazuje statistiky indexace ze Seznam Reporter API a odesílá adresy stránek k indexaci přes protokol
IndexNow (ručně, hromadně ze sitemap a automaticky po publikaci obsahu).

Uživatelský návod pro administrátora je v [NAVOD.md](NAVOD.md) (anglicky [GUIDE.md](GUIDE.md)).

Licence: [MIT](LICENSE).

---

## 0. Instalace

Požadavky: Orchard Core 3.0.1, .NET 10.

1. Naklonujte repozitář vedle své hostitelské aplikace Orchard Core.
2. V projektu hostitelské aplikace přidejte odkaz na modul:

   ```xml
   <ProjectReference Include="..\PV.SeznamWebmaster\PV.SeznamWebmaster.csproj" />
   ```

3. Sestavte a spusťte aplikaci.
4. V administraci zapněte na stránce **Funkce** feature „Seznam Webmaster“.
5. Volitelně: pro českou administraci zkopírujte `Localization/cs/PV.SeznamWebmaster.cs.po` do složky
   `Localization/cs/` hostitelské aplikace.
6. Nastavení popisuje [NAVOD.md](NAVOD.md).

## 1. Feature a závislosti

| | |
| --- | --- |
| Feature ID | `PV.SeznamWebmaster` (`Id` v `Manifest.cs`) |
| Název / kategorie | Seznam Webmaster / SEO |
| Závislosti v manifestu | `OrchardCore.Settings`, `OrchardCore.Resources`, `OrchardCore.Contents`, `OrchardCore.Sitemaps` |
| Licence | MIT, bez licenčního klíče |
| NuGet | `OrchardCore.*` 3.0.1: Admin.Abstractions, Autoroute.Core, ContentManagement, DisplayManagement, Module.Targets, Navigation.Core, ResourceManagement, Settings, Sitemaps.Abstractions. Jiné balíčky ani odkazy na projekty nemá. |

Verze modulu se drží verze OrchardCore (`<Version>` v csproj, `Version` v `Manifest.cs`, `SetVersion` u resources).
Po změnách v modulu se nezvedá.

NuGet audit může u projektu hlásit zranitelné tranzitivní balíčky Orchard Core (MySqlConnector,
System.Security.Cryptography.Pkcs). Vyšší verze lze vynutit v hostitelské aplikaci.

## 2. Struktura projektu

| Cesta | Obsah |
| --- | --- |
| `Manifest.cs` | definice modulu |
| `Startup.cs` | registrace služeb, filtru, handleru, resources a routy `/{klíč}.txt` |
| `AdminMenu.cs` | položky menu administrace |
| `Permissions.cs` | oprávnění `ManageSeznamWebmaster` |
| `ResourceManagementOptionsConfiguration.cs` | Chart.js a skript přehledu |
| `Models/SeznamWebmasterSettings.cs` | nastavení v site settings |
| `Services/SeznamWebmasterService.cs` | `ISeznamWebmasterService`: IndexNow a Seznam Reporter API (typovaný `HttpClient`) |
| `Services/IndexNowResult.cs` | výsledek odeslání do IndexNow (`IndexNowStatus`, počet přijatých adres, stavový kód) |
| `Services/IndexNowUrlCollector.cs` | sběr adres během požadavku a jejich odeslání jedním voláním na konci |
| `Services/ReporterApiResult.cs` | výsledek volání Seznam Reporter API (`ReporterApiStatus`, data, stavový kód, text chyby) |
| `Services/ReporterData.cs` | souhrn a historie z Reporter API načtené jedním dotazem (čas načtení, příznak mezipaměti) |
| `Services/ReporterCounts.cs` | počty stránek podle kategorií: čtení souhrnu a historie z JSON odpovědí |
| `Services/SeznamApiKeyProtector.cs` | šifrování API klíče v site settings (Data Protection) |
| `Services/SiteBaseUrl.cs` | základní adresa webu, normalizace adres a kontrola, zda adresa patří k webu |
| `Filters/SeznamWebmasterFilter.cs` | vložení meta tagu `seznam-wmt` |
| `Handlers/SeznamIndexNowHandler.cs` | ohlášení publikace, zrušení publikace a smazání obsahu do IndexNow |
| `Drivers/SeznamWebmasterSettingsDisplayDriver.cs` | editor nastavení (`SiteDisplayDriver<SeznamWebmasterSettings>`) |
| `Controllers/AdminController.cs` | přehled, ruční odeslání URL, odeslání všech sitemap |
| `Controllers/IndexNowController.cs` | veřejný ověřovací soubor IndexNow |
| `ViewModels/` | view modely nastavení a přehledu |
| `Views/` | editor nastavení (`SeznamWebmasterSettings.Edit`), přehled (`Admin/Index`) |
| `wwwroot/js/dashboard.js` | graf vývoje na přehledu |
| `wwwroot/js/settings.js` | generování klíče IndexNow v editoru nastavení |
| `wwwroot/lib/chart.js/` | lokální kopie [Chart.js](https://www.chartjs.org/) 4.4.7 (licence MIT) |
| `Localization/cs/PV.SeznamWebmaster.cs.po` | zdroj překladů (viz kap. 9) |

## 3. Nastavení (`SeznamWebmasterSettings`)

Uloženo v site settings pod klíčem `SeznamWebmasterSettings`. Čte se při každém použití přes
`ISiteService.GetSiteSettingsAsync()` a `GetOrCreate<SeznamWebmasterSettings>()`, uložení nevyžaduje restart tenantu.
Skupina nastavení je `seznamwebmaster` (`SeznamWebmasterSettingsDisplayDriver.GroupId`).

| Vlastnost | Výchozí | Význam |
| --- | --- | --- |
| `VerificationCode` | `null` | obsah meta tagu `seznam-wmt` |
| `ApiKey` | `null` | API klíč Seznam Reporter, zašifrovaný (`SeznamApiKeyProtector`). V editoru se nevypisuje, prázdné pole ponechá uložený klíč, `ClearApiKey` ho smaže. |
| `IndexNowKey` | `null` | klíč IndexNow, validace `^[a-zA-Z0-9-]{8,128}$` |
| `AutoIndexEnabled` | `true` | ohlašovat do IndexNow publikaci, zrušení publikace a smazání obsahu s adresou |

Starší verze modulu měla v nastavení pole `SiteId` (nikde nepoužité). Už se nečte a v site settings může zůstat bez vlivu.

**Šifrování API klíče:** `SeznamApiKeyProtector` používá Data Protection tenantu s purpose
`PV.SeznamWebmaster.ApiKey`. Driver ukládá nový klíč zašifrovaný, služba ho dešifruje jen pro volání API. Hodnota,
kterou nejde dešifrovat (prostý text ze starší verze), se použije beze změny a zašifruje se při příštím zadání klíče.
Zašifrovaný klíč nejde přenést exportem nastavení (Deployment, recept) na jiný server nebo tenant. Při ztrátě klíčů
Data Protection (`App_Data/Sites/{tenant}/DataProtection-Keys`) Seznam klíč odmítne (401) a je potřeba ho zadat znovu.

## 4. Služby a chování

### `ISeznamWebmasterService` (`SeznamWebmasterService`)

- Registrace `AddHttpClient<ISeznamWebmasterService, SeznamWebmasterService>` s timeoutem 30 s (`RequestTimeout`).
- **IndexNow:** `POST https://search.seznam.cz/indexnow` s JSON `{ host, key, keyLocation, urlList }`.
  `keyLocation` je `{základní adresa webu}/{klíč}.txt` (včetně PathBase tenantu), `host` je hostitel základní
  adresy. Adresy se normalizují (`SiteBaseUrl.TryNormalize`, diakritika jako `%XX`). Neplatné adresy a adresy,
  které nepatří k webu (`SiteBaseUrl.BelongsTo`), se vyřadí a jejich počet se zaloguje jako varování. Více než
  10 000 URL (`MaxUrlsPerRequest`) se posílá po dávkách, při první odmítnuté dávce se odesílání zastaví.
- **Výsledek (`IndexNowResult`):** `Status` (`IndexNowStatus`: `Success`, `NoKey`, `NoValidUrls`, `BadRequest` 400,
  `KeyNotVerified` 403, `UrlsNotAllowed` 422, `TooManyRequests` 429, `HttpError`, `NetworkError`, `SitemapError`),
  `SubmittedCount` (adresy skutečně přijaté Seznamem, při selhání pozdější dávky počet z dřívějších dávek),
  `HttpStatusCode` a `KeyLocation`.
- **Sitemapy:** `SubmitSitemapToIndexNowAsync` stáhne sitemapu přes HTTP a čte ji proudově přes `XmlReader`
  (`DtdProcessing.Prohibit`, bez `XmlResolver`, nejvýše 50 000 000 znaků = `MaxSitemapCharacters`). Přečte `<loc>`
  v jmenném prostoru `http://www.sitemaps.org/schemas/sitemap/0.9` a odešle je. Index sitemap (`<sitemapindex>`)
  přeskočí (`Success` s počtem 0), chyba stažení, XML nebo překročení limitu vrací `SitemapError`.
- **Seznam Reporter API:** `GET https://reporter.seznam.cz/wm-api/web?key=…` (souhrn) a
  `…/wm-api/web/documents-history?key=…` (historie). Klíč jde podle dokumentace Seznamu v query, adresa s klíčem se
  proto neloguje. Výsledek je `ReporterApiResult`: `Status` (`ReporterApiStatus`: `Success`, `NoKey`, `NoData` = 204,
  `Unauthorized` = 401/403, `HttpError`, `NetworkError`, `InvalidResponse`), `Data` (`JsonElement`, samostatná
  kopie přes `Clone()`: `JsonDocument` se hned uvolní a data nevyžadují `Dispose`),
  `HttpStatusCode` a `Detail` (pole `detail` nebo `title` z chybové odpovědi, nejvýše 300 znaků). Tělo chybové
  odpovědi jde do logu zkrácené na 1 000 znaků.
- **`GetReporterDataAsync(forceRefresh)`:** nastavení a API klíč přečte jednou, pak obě volání pustí souběžně
  (`Task.WhenAll`; souběžně se nesahá na `ISiteService`, scoped YesSql session není bezpečná pro více vláken).
  Vrací `ReporterData` (`Summary`, `History`, `RetrievedAtUtc`, `FromCache`, odvozené `Error` a `NoData`).
  Výsledek se ukládá do `IMemoryCache` na 1 hodinu (`ReporterCacheDuration`) pod klíčem
  `PV.SeznamWebmaster.Reporter:{tenant}:{prvních 16 hex SHA-256 API klíče}`, takže změna klíče cache obejde. Ukládá
  se jen, když jsou obě volání `Success` nebo `NoData` (`ReporterApiResult.IsCacheable`); chyby se neukládají a
  předchozí záznam smažou. `forceRefresh` cache přeskočí. Cache je v paměti procesu (na více serverech má každý svou).
- **Čtení odpovědí (`Services/ReporterCounts`):** aktuální stav je v souhrnu v `documents.{kategorie}.count`
  (`doc_count`, `content`, `index`, `redirect`, `error`), když chybí, použije se poslední záznam historie. Graf čte
  z každého záznamu historie `date` a vnořený objekt `counts` (`doc_count`, `content`, `indexed`, `redirected`,
  `error`; `downloaded` je zastaralý název pro `doc_count`). Chybějící hodnota se zobrazí jako „–“, ne jako 0.
  Karta „Stránky s chybou“ vypisuje `documents.error.urls` ze souhrnu (vzorek od Seznamu, jen adresy http/https).
  Popis API: `https://reporter.seznam.cz/wm-api/swagger.json`.
- User-Agent je `OrchardCore-PV.SeznamWebmaster/{verze}`, verze se bere z `InformationalVersion` sestavení.
- Síťové chyby a neplatný JSON se logují a služba vrací chybový `IndexNowResult` nebo `ReporterApiResult`, výjimky
  nepropouští.

### `SeznamWebmasterFilter`

Globální `IAsyncResultFilter` (`options.Filters.AddService`). U `ViewResult` a `PageResult` mimo administraci
(`AdminAttribute.IsApplied`) zaregistruje přes `IResourceManager.RegisterMeta` meta tag `seznam-wmt`. Téma musí
vykreslovat `<resources type="Meta" />`.

### `SeznamIndexNowHandler`

Když je zapnuté `AutoIndexEnabled`, vyplněný klíč IndexNow a položka má `AutoroutePart` s cestou (nebo
`SetHomepage`), sestaví normalizovanou absolutní URL a přidá ji do `IndexNowUrlCollector`:

- `PublishedAsync`: adresa publikované verze a adresa předchozí publikované verze (`PreviousItem`), aby se po změně
  cesty ohlásila i původní adresa,
- `UnpublishedAsync`: adresa zrušené stránky,
- `RemovedAsync`: adresa smazané položky, jen když `NoActiveVersionLeft` (smazání konceptu adresu nemění).

Položky bez Autoroute (widgety, menu) se neodesílají. Mimo HTTP požadavek (plánovaná publikace) bez vyplněné
`BaseUrl` adresu sestavit nelze, handler to zaloguje jako varování.

### `IndexNowUrlCollector`

Scoped služba. Adresy drží v `HashSet` (bez duplicit) a při první adrese zaregistruje jedinou odloženou úlohu
`ShellScope.AddDeferredTask`. Ta na konci požadavku pošle všechny adresy jedním voláním `SubmitUrlsToIndexNowAsync`
(hromadná publikace = jeden POST, chyba Seznamu publikaci neblokuje) a selhání zaloguje. Úloha drží odkaz na
instanci kolektoru, protože OrchardCore spouští odložené úlohy v novém scope.

### Základní adresa webu (`SiteBaseUrl`)

`BaseUrl` z obecného nastavení webu, jinak schéma, hostitel a `PathBase` aktuálního požadavku. Za reverzní proxy bez
forwarded headers je proto vhodné `BaseUrl` vyplnit.

- `TryNormalize(url, out uri)`: absolutní http(s) adresa v kódovaném tvaru (`Uri.AbsoluteUri`).
- `BelongsTo(uri, baseUri)`: stejný hostitel (bez ohledu na velikost písmen) a cesta rovna cestě základní adresy
  nebo pod ní. Schéma se neporovnává, protože za proxy bez forwarded headers může sitemapa obsahovat `http` místo
  `https`.

## 5. Controllery a routy

| Routa | Akce | Popis |
| --- | --- | --- |
| `/Admin/PV.SeznamWebmaster/Admin/Index` | `AdminController.Index(demo, refresh)` | přehled: aktuální stav, graf vývoje, chyba Reporter API, nástroje IndexNow; `?refresh=true` načte data bez cache |
| `POST …/Admin/ForceIndex` | `AdminController.ForceIndex(url)` | odeslání jedné absolutní http(s) URL tohoto webu (adresu cizího webu odmítne s hláškou) |
| `POST …/Admin/SubmitAllSitemaps` | `AdminController.SubmitAllSitemaps` | odeslání adres ze všech zapnutých sitemap `ISitemapManager` kromě indexů sitemap |
| `/{key}.txt` | `IndexNowController.Verify(key)` | ověřovací soubor IndexNow, vrací klíč jako `text/plain`, jinak 404 |

Routa `/{key}.txt` (`MapAreaControllerRoute`, název `PV.SeznamWebmaster.IndexNowKey`) má omezení
`regex(^[a-zA-Z0-9-]{8,128}$)`, aby nezachytávala `robots.txt`, `llms.txt` a podobné soubory. Statické soubory
z `wwwroot` se obslouží dřív než routing.

Všechny akce `AdminController` vyžadují přihlášení a oprávnění `ManageSeznamWebmaster`. POST akce mají
`[ValidateAntiForgeryToken]`.

Přehled zobrazí chybu Reporter API (`ReporterApiResult.IsError`: odmítnutý klíč s odkazem do nastavení, jiná chyba,
nedostupnost, neplatná odpověď) jako červené upozornění včetně textu odpovědi Seznamu. Chybějící klíč a stav 204
(bez dat) se za chybu nepovažují. Při 204 u obou volání (`ReporterData.NoData`) zobrazí modré upozornění, že je klíč
platný, ale Seznam zatím data nemá. Pod upozorněními je čas načtení dat (převedený `ILocalClock` do časového pásma
webu), u dat z cache poznámka „z mezipaměti“ a odkaz **Obnovit** (`?refresh=true`).

Ukázková data jsou jen ve vývojovém prostředí (`IHostEnvironment.IsDevelopment()`) a jen na vyžádání
(`?demo=true`, odkaz „Zobrazit ukázková data“ pod upozorněními, když nejsou data). Reporter API se při nich nevolá.
Nadpis nastavuje view přes `ViewData["Title"]` a `<h1>` (zónu `Title` administrace OC 3 nevykresluje).

## 6. Oprávnění a menu

- `ManageSeznamWebmaster` („Spravovat Seznam Webmaster“), výchozí stereotyp Administrator. Chrání editor nastavení,
  přehled i odesílání URL.
- Menu (`AdminMenu`): **Nástroje → Analytika → Seznam Webmaster → Přehled** a **Nastavení → Seznam Webmaster**.

## 7. Prostředky

| Název | Soubor | Poznámka |
| --- | --- | --- |
| `PV.SeznamWebmaster.ChartJs` | `~/PV.SeznamWebmaster/lib/chart.js/chart.umd.min.js` | Chart.js 4.4.7, CDN jsDelivr s SRI (jen při zapnutém „Use CDN“) |
| `PV.SeznamWebmaster.Dashboard` | `~/PV.SeznamWebmaster/js/dashboard.js` | graf vývoje, závisí na Chart.js, verze 3.0.1 |
| `PV.SeznamWebmaster.Settings` | `~/PV.SeznamWebmaster/js/settings.js` | tlačítko **Vygenerovat** u klíče IndexNow v editoru nastavení, verze 3.0.1 |

Tlačítko **Vygenerovat** (`data-pv-generate-key` = id pole, `data-pv-confirm` = lokalizovaný dotaz) vyplní
32 hexadecimálních znaků ze `crypto.getRandomValues` (128 bitů), což splňuje validaci klíče. Klíč se generuje jen
v prohlížeči a ukládá se běžným uložením nastavení. Přepsání vyplněného klíče se potvrzuje modálním oknem
administrace přes globální `confirmDialog` tématu TheAdmin (texty v `data-pv-confirm-title`, `-ok`, `-cancel`;
skript je escapuje, protože `confirmDialog` vkládá texty jako HTML). Bez `confirmDialog` (jiné téma administrace)
se použije `window.confirm`. Při upgradu OC ověřit, že `confirmDialog` stále existuje.

Data grafu vkládá view do `<script type="application/json" id="pv-seznam-history-data">`.

## 8. Známá omezení a rozhodnutí

- `SeznamWebmasterSettingsViewModel` nesmí být `sealed`: `Initialize<T>()` z něj vytváří shape jako dynamickou proxy
  (Castle). U zapečetěné třídy driver spadne a `/Admin/Settings/seznamwebmaster` vrátí 404.
- Hromadné odeslání sitemap stahuje sitemapy přes HTTP z vlastního webu: web musí být dostupný sám ze sebe na
  `BaseUrl` (nebo adrese aktuálního požadavku).
- Typ `SitemapIndex` je v sestavení modulu OrchardCore.Sitemaps, ne v Abstractions. `AdminController` ho proto
  vyřazuje podle názvu typu a služba navíc přeskakuje XML s kořenem `<sitemapindex>`.
- Starší verze měla widget dashboardu (`SeznamDashboardWidget`), který se nikde nezobrazoval. Byl odstraněn.

## 9. Lokalizace

Český překlad je `Localization/cs/PV.SeznamWebmaster.cs.po`. Pro použití ho zkopírujte do složky `Localization/cs/`
hostitelské aplikace (po každé změně znovu). Texty v kódu a views jsou anglické `msgid` s kontextem (`msgctxt`) podle
typu nebo view. Validační hláška klíče IndexNow, název oprávnění a popis modulu jsou zatím jen česky přímo v kódu.

## 10. Sestavení a ověření

```powershell
dotnet build PV.SeznamWebmaster.csproj
```

Testovací projekty nejsou, změny se ověřují ručně v běžící aplikaci:

1. V nastavení vyplnit ověřovací kód: zdrojový kód stránky webu obsahuje `<meta name="seznam-wmt" content="…">`,
   administrace ne.
2. Vyplnit klíč IndexNow: `/{klíč}.txt` vrací klíč, jiný název souboru 404, `/robots.txt` beze změny.
3. Na přehledu odeslat URL: oznámení o úspěchu (Seznam vrací 200/202).
4. Publikovat stránku s Autoroute: v logu není chyba IndexNow.
5. Vyplnit API klíč: přehled ukazuje data, nebo informaci, že Seznam zatím data nemá.
