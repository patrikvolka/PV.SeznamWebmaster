using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;
using PV.SeznamWebmaster.Models;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Komunikace se Seznamem: odesílání URL přes IndexNow a čtení statistik ze Seznam Reporter API.
/// </summary>
public interface ISeznamWebmasterService
{
    /// <summary>
    /// Odešle jednu URL do IndexNow.
    /// </summary>
    /// <param name="url">Absolutní URL stránky webu.</param>
    /// <returns>Výsledek odeslání.</returns>
    Task<IndexNowResult> SubmitUrlToIndexNowAsync(string url);

    /// <summary>
    /// Odešle více URL do IndexNow (po dávkách nejvýše <see cref="SeznamWebmasterService.MaxUrlsPerRequest"/>).
    /// Adresy se normalizují (kódování diakritiky); neplatné adresy a adresy, které nepatří k webu
    /// (jiný hostitel nebo cesta mimo PathBase tenantu), se vyřadí a zalogují.
    /// </summary>
    /// <param name="urls">Absolutní URL stránek webu.</param>
    /// <returns>Výsledek odeslání. Při selhání pozdější dávky obsahuje počet adres přijatých v dřívějších dávkách.</returns>
    Task<IndexNowResult> SubmitUrlsToIndexNowAsync(IEnumerable<string> urls);

    /// <summary>
    /// Stáhne sitemapu, přečte z ní adresy (<c>&lt;loc&gt;</c>) a odešle je do IndexNow.
    /// Index sitemap (<c>&lt;sitemapindex&gt;</c>) se přeskočí s výsledkem <see cref="IndexNowStatus.Success"/> a počtem 0.
    /// </summary>
    /// <param name="sitemapUrl">Absolutní URL sitemapy.</param>
    /// <returns>Výsledek odeslání.</returns>
    Task<IndexNowResult> SubmitSitemapToIndexNowAsync(string sitemapUrl);

    /// <summary>
    /// Získá souhrn a historii počtu dokumentů webu ze Seznam Reporter API. Obě volání běží souběžně;
    /// výsledek se ukládá do mezipaměti na <see cref="SeznamWebmasterService.ReporterCacheDuration"/>
    /// (jen data a stav „bez dat“, chyby ne).
    /// </summary>
    /// <param name="forceRefresh">Ignorovat mezipaměť a načíst data ze Seznamu znovu.</param>
    /// <returns>Výsledky obou volání (data, nebo důvod, proč nejsou).</returns>
    Task<ReporterData> GetReporterDataAsync(bool forceRefresh = false);
}

/// <summary>
/// Výchozí implementace <see cref="ISeznamWebmasterService"/> nad typovaným <see cref="HttpClient"/>.
/// </summary>
public sealed class SeznamWebmasterService : ISeznamWebmasterService
{
    /// <summary>
    /// Timeout jednoho požadavku na Seznam (nebo na stažení sitemapy).
    /// </summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Nejvyšší počet URL v jednom požadavku IndexNow (limit protokolu).
    /// </summary>
    public const int MaxUrlsPerRequest = 10_000;

    private const string IndexNowEndpoint = "https://search.seznam.cz/indexnow";
    private const string ReporterApiBase = "https://reporter.seznam.cz/wm-api/web";

    /// <summary>
    /// Doba, po kterou se data ze Seznam Reporter API drží v mezipaměti (Seznam je aktualizuje nejvýš denně).
    /// </summary>
    public static readonly TimeSpan ReporterCacheDuration = TimeSpan.FromHours(1);

    /// <summary>
    /// Nejvyšší počet znaků sitemapy (limit protokolu Sitemaps je 50 MB na soubor).
    /// </summary>
    public const long MaxSitemapCharacters = 50_000_000;

    /// <summary>
    /// Nejvyšší počet znaků těla chybové odpovědi zapsaných do logu.
    /// </summary>
    private const int MaxLoggedContentLength = 1_000;

    /// <summary>
    /// User-Agent požadavků na Seznam. Verze se bere ze sestavení (= verze OrchardCore), bez hashe commitu.
    /// </summary>
    private static readonly string _userAgent = "OrchardCore-PV.SeznamWebmaster/" +
        (typeof(SeznamWebmasterService).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
            ?? "0.0.0");

    private static readonly XNamespace _sitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    /// <summary>
    /// Bezpečné čtení sitemapy: bez DTD a externích entit, s omezenou velikostí dokumentu.
    /// </summary>
    private static readonly XmlReaderSettings _sitemapReaderSettings = new()
    {
        Async = true,
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = MaxSitemapCharacters,
        IgnoreWhitespace = true,
    };

    private readonly HttpClient _httpClient;
    private readonly ISiteService _siteService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly SeznamApiKeyProtector _apiKeyProtector;
    private readonly IMemoryCache _memoryCache;
    private readonly ShellSettings _shellSettings;
    private readonly ILogger _logger;

    /// <summary>
    /// Vytvoří službu.
    /// </summary>
    /// <param name="httpClient">Typovaný HTTP klient.</param>
    /// <param name="siteService">Přístup k nastavení webu.</param>
    /// <param name="httpContextAccessor">Přístup k aktuálnímu požadavku (základní adresa webu, když není vyplněná Základní URL).</param>
    /// <param name="apiKeyProtector">Dešifrování uloženého API klíče.</param>
    /// <param name="memoryCache">Mezipaměť dat ze Seznam Reporter API.</param>
    /// <param name="shellSettings">Nastavení tenantu (název do klíče mezipaměti).</param>
    /// <param name="logger">Logování.</param>
    public SeznamWebmasterService(
        HttpClient httpClient,
        ISiteService siteService,
        IHttpContextAccessor httpContextAccessor,
        SeznamApiKeyProtector apiKeyProtector,
        IMemoryCache memoryCache,
        ShellSettings shellSettings,
        ILogger<SeznamWebmasterService> logger)
    {
        _httpClient = httpClient;
        _siteService = siteService;
        _httpContextAccessor = httpContextAccessor;
        _apiKeyProtector = apiKeyProtector;
        _memoryCache = memoryCache;
        _shellSettings = shellSettings;
        _logger = logger;
    }

    /// <inheritdoc/>
    public Task<IndexNowResult> SubmitUrlToIndexNowAsync(string url) => SubmitUrlsToIndexNowAsync([url]);

    /// <inheritdoc/>
    public async Task<IndexNowResult> SubmitUrlsToIndexNowAsync(IEnumerable<string> urls)
    {
        var settings = await GetSettingsAsync();

        if (string.IsNullOrWhiteSpace(settings.IndexNowKey))
        {
            return new IndexNowResult(IndexNowStatus.NoKey);
        }

        var normalizedUrls = new List<Uri>();
        var invalidCount = 0;

        foreach (var url in urls)
        {
            if (SiteBaseUrl.TryNormalize(url, out var uri))
            {
                normalizedUrls.Add(uri);
            }
            else if (!string.IsNullOrWhiteSpace(url))
            {
                invalidCount++;
            }
        }

        if (normalizedUrls.Count == 0)
        {
            return new IndexNowResult(IndexNowStatus.NoValidUrls);
        }

        // Ověřovací soubor leží pod základní adresou webu (včetně PathBase tenantu), ne nutně v kořeni domény.
        // Bez Základní URL a mimo požadavek se použije schéma a autorita první adresy (výchozí tenant bez prefixu).
        var baseUrl = await SiteBaseUrl.GetAsync(_siteService, _httpContextAccessor.HttpContext?.Request)
            ?? normalizedUrls[0].GetLeftPart(UriPartial.Authority);
        var baseUri = new Uri(baseUrl);

        var ownUrls = normalizedUrls.Where(u => SiteBaseUrl.BelongsTo(u, baseUri)).ToList();
        var foreignCount = normalizedUrls.Count - ownUrls.Count;
        var urlList = ownUrls.Select(u => u.AbsoluteUri).Distinct(StringComparer.Ordinal).ToList();

        if (invalidCount > 0 || foreignCount > 0)
        {
            _logger.LogWarning(
                "IndexNow: vyřazeno {InvalidCount} neplatných adres a {ForeignCount} adres, které nepatří k webu {BaseUrl}.",
                invalidCount, foreignCount, baseUrl);
        }

        if (urlList.Count == 0)
        {
            return new IndexNowResult(IndexNowStatus.NoValidUrls);
        }

        var keyLocation = SiteBaseUrl.Combine(baseUrl, $"{settings.IndexNowKey}.txt");
        var submittedCount = 0;

        try
        {
            foreach (var chunk in urlList.Chunk(MaxUrlsPerRequest))
            {
                var payload = new
                {
                    host = baseUri.Host,
                    key = settings.IndexNowKey,
                    keyLocation,
                    urlList = chunk,
                };

                using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(IndexNowEndpoint, content);

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    _logger.LogWarning(
                        "IndexNow Seznam odmítl {Count} URL se stavem {StatusCode} (dříve přijato {SubmittedCount} URL, keyLocation {KeyLocation}).",
                        chunk.Length, statusCode, submittedCount, keyLocation);

                    return new IndexNowResult(IndexNowResult.FromHttpStatus(response.StatusCode), submittedCount, statusCode, keyLocation);
                }

                submittedCount += chunk.Length;
            }

            return new IndexNowResult(IndexNowStatus.Success, submittedCount, KeyLocation: keyLocation);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Chyba při odesílání URL do IndexNow Seznam (dříve přijato {SubmittedCount} URL).", submittedCount);
            return new IndexNowResult(IndexNowStatus.NetworkError, submittedCount, KeyLocation: keyLocation);
        }
    }

    /// <inheritdoc/>
    public async Task<IndexNowResult> SubmitSitemapToIndexNowAsync(string sitemapUrl)
    {
        List<string> urls;

        try
        {
            using var response = await _httpClient.GetAsync(sitemapUrl, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = XmlReader.Create(stream, _sitemapReaderSettings);
            var doc = await XDocument.LoadAsync(reader, LoadOptions.None, CancellationToken.None);

            // Index sitemap obsahuje adresy dalších sitemap, ne stránek: ty se odesílají samostatně
            if (doc.Root?.Name == _sitemapNamespace + "sitemapindex")
            {
                return new IndexNowResult(IndexNowStatus.Success);
            }

            urls = doc.Descendants(_sitemapNamespace + "loc").Select(x => x.Value.Trim()).ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or XmlException)
        {
            _logger.LogError(ex, "Chyba při zpracování sitemapy {Url}.", sitemapUrl);
            return new IndexNowResult(IndexNowStatus.SitemapError);
        }

        // Počet ve výsledku je počet adres skutečně přijatých Seznamem (po vyřazení duplicit, neplatných a cizích adres)
        return await SubmitUrlsToIndexNowAsync(urls);
    }

    /// <inheritdoc/>
    public async Task<ReporterData> GetReporterDataAsync(bool forceRefresh = false)
    {
        // Nastavení se čte jednou a před souběžnými voláními: scoped YesSql session není bezpečná pro více vláken
        var settings = await GetSettingsAsync();
        var apiKey = _apiKeyProtector.Unprotect(settings.ApiKey)?.Trim();

        if (string.IsNullOrEmpty(apiKey))
        {
            var noKey = new ReporterApiResult(ReporterApiStatus.NoKey);
            return new ReporterData(noKey, noKey, DateTimeOffset.UtcNow, FromCache: false);
        }

        // Klíč mezipaměti obsahuje tenant a otisk API klíče: po změně klíče se data načtou znovu
        var cacheKey = $"PV.SeznamWebmaster.Reporter:{_shellSettings.Name}:{GetKeyFingerprint(apiKey)}";

        if (!forceRefresh && _memoryCache.TryGetValue(cacheKey, out ReporterData? cached) && cached is not null)
        {
            return cached with { FromCache = true };
        }

        var summaryTask = CallReporterApiAsync(ReporterApiBase, apiKey);
        var historyTask = CallReporterApiAsync($"{ReporterApiBase}/documents-history", apiKey);
        await Task.WhenAll(summaryTask, historyTask);

        var data = new ReporterData(summaryTask.Result, historyTask.Result, DateTimeOffset.UtcNow, FromCache: false);

        if (data.Summary.IsCacheable && data.History.IsCacheable)
        {
            _memoryCache.Set(cacheKey, data, ReporterCacheDuration);
        }
        else
        {
            _memoryCache.Remove(cacheKey);
        }

        return data;
    }

    /// <summary>
    /// Vrátí krátký otisk API klíče pro klíč mezipaměti (samotný klíč se do mezipaměti neukládá).
    /// </summary>
    /// <param name="apiKey">API klíč.</param>
    /// <returns>Prvních 16 hexadecimálních znaků SHA-256.</returns>
    private static string GetKeyFingerprint(string apiKey)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey)))[..16];

    /// <summary>
    /// Zavolá jeden endpoint Seznam Reporter API. Nesahá na nastavení webu, smí proto běžet souběžně.
    /// </summary>
    /// <param name="endpoint">Adresa endpointu bez parametru <c>key</c>.</param>
    /// <param name="apiKey">Dešifrovaný API klíč.</param>
    /// <returns>Výsledek volání: data, nebo důvod, proč nejsou (204 bez dat, odmítnutý klíč, chyba).</returns>
    private async Task<ReporterApiResult> CallReporterApiAsync(string endpoint, string apiKey)
    {
        try
        {
            // Klíč jde podle dokumentace Seznamu v query; adresa s klíčem se proto nikdy neloguje
            var requestUri = $"{endpoint}?key={Uri.EscapeDataString(apiKey)}";

            using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.UserAgent.ParseAdd(_userAgent);

            using var response = await _httpClient.SendAsync(request);
            var statusCode = (int)response.StatusCode;

            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                _logger.LogInformation("Seznam Reporter API ({Endpoint}): klíč je platný, ale Seznam pro web zatím nemá data.", endpoint);
                return new ReporterApiResult(ReporterApiStatus.NoData, HttpStatusCode: statusCode);
            }

            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Seznam Reporter API ({Endpoint}) vrátilo chybu {StatusCode}: {Content}",
                    endpoint, statusCode, content.Length <= MaxLoggedContentLength ? content : content[..MaxLoggedContentLength] + "…");

                var status = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? ReporterApiStatus.Unauthorized
                    : ReporterApiStatus.HttpError;

                return new ReporterApiResult(status, HttpStatusCode: statusCode, Detail: ReporterApiResult.ExtractDetail(content));
            }

            // JsonDocument používá pronajatou paměť: hned se uvolní a dál se drží jen samostatná kopie kořene
            using var document = JsonDocument.Parse(content);
            return new ReporterApiResult(ReporterApiStatus.Success, document.RootElement.Clone(), statusCode);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Neplatný JSON ze Seznam Reporter API ({Endpoint}).", endpoint);
            return new ReporterApiResult(ReporterApiStatus.InvalidResponse);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Chyba při komunikaci se Seznam Reporter API ({Endpoint}).", endpoint);
            return new ReporterApiResult(ReporterApiStatus.NetworkError);
        }
    }

    /// <summary>
    /// Načte nastavení modulu ze site settings.
    /// </summary>
    private async Task<SeznamWebmasterSettings> GetSettingsAsync()
        => (await _siteService.GetSiteSettingsAsync()).GetOrCreate<SeznamWebmasterSettings>();
}
