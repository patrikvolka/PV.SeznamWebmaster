using System.Text.Json;

namespace PV.SeznamWebmaster.Services;

/// <summary>
/// Počty stránek webu podle kategorií Seznam Reporter API. Hodnota <c>null</c> znamená, že ji API nevrátilo
/// (na rozdíl od skutečné nuly).
/// </summary>
/// <param name="Discovered">Stránky, o jejichž existenci robot ví (<c>doc_count</c>, dříve <c>downloaded</c>).</param>
/// <param name="Stored">Stránky, které robot stahuje a zná jejich obsah (<c>content</c>).</param>
/// <param name="Indexed">Stránky v indexu (v historii <c>indexed</c>, v souhrnu <c>index</c>).</param>
/// <param name="Redirected">Přesměrované stránky (v historii <c>redirected</c>, v souhrnu <c>redirect</c>).</param>
/// <param name="Error">Chybové stránky (<c>error</c>).</param>
public sealed record ReporterCounts(int? Discovered, int? Stored, int? Indexed, int? Redirected, int? Error)
{
    /// <summary>
    /// Přečte aktuální počty ze souhrnu webu (<c>/wm-api/web</c>): <c>{ "documents": { "index": { "count": 48 } } }</c>.
    /// </summary>
    /// <param name="summary">Kořen odpovědi, nebo <c>null</c>.</param>
    /// <returns>Počty, nebo <c>null</c>, když je odpověď neobsahuje.</returns>
    public static ReporterCounts? FromSummary(JsonElement? summary)
    {
        if (summary is not { } root || !TryGetObject(root, "documents", out var documents))
        {
            return null;
        }

        int? Read(string name) => TryGetObject(documents, name, out var category) ? ReadInt(category, "count") : null;

        return NullIfEmpty(new ReporterCounts(Read("doc_count"), Read("content"), Read("index"), Read("redirect"), Read("error")));
    }

    /// <summary>
    /// Přečte historii (<c>/wm-api/web/documents-history</c>): <c>[{ "date": "2026-12-27", "counts": { "indexed": 48 } }]</c>.
    /// Záznamy bez data nebo bez počtů se přeskočí.
    /// </summary>
    /// <param name="history">Kořen odpovědi, nebo <c>null</c>.</param>
    /// <returns>Záznamy seřazené podle data.</returns>
    public static IReadOnlyList<ReporterHistoryEntry> FromHistory(JsonElement? history)
    {
        var entries = new List<ReporterHistoryEntry>();

        if (history is not { ValueKind: JsonValueKind.Array } items)
        {
            return entries;
        }

        foreach (var item in items.EnumerateArray())
        {
            if (!TryGetObject(item, "counts", out var counts)
                || !item.TryGetProperty("date", out var date)
                || date.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var values = NullIfEmpty(new ReporterCounts(
                ReadInt(counts, "doc_count") ?? ReadInt(counts, "downloaded"),
                ReadInt(counts, "content"),
                ReadInt(counts, "indexed"),
                ReadInt(counts, "redirected"),
                ReadInt(counts, "error")));

            if (values is not null)
            {
                entries.Add(new ReporterHistoryEntry(date.GetString()!, values));
            }
        }

        // Datum je ve tvaru yyyy-MM-dd, pořadí textu tedy odpovídá pořadí v čase
        return entries.OrderBy(e => e.Date, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// Přečte ze souhrnu webu adresy chybových stránek (<c>documents.error.urls</c>). Seznam vrací jen vzorek,
    /// adres proto může být méně než <see cref="Error"/>. Jiné než absolutní adresy http(s) se vynechají,
    /// protože se v administraci zobrazují jako odkazy.
    /// </summary>
    /// <param name="summary">Kořen odpovědi, nebo <c>null</c>.</param>
    /// <returns>Adresy bez duplicit v pořadí od Seznamu (prázdné, když je odpověď neobsahuje).</returns>
    public static IReadOnlyList<string> ErrorUrlsFromSummary(JsonElement? summary)
    {
        if (summary is not { } root
            || !TryGetObject(root, "documents", out var documents)
            || !TryGetObject(documents, "error", out var category)
            || !category.TryGetProperty("urls", out var urls)
            || urls.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return urls.EnumerateArray()
            .Where(u => u.ValueKind == JsonValueKind.String)
            .Select(u => u.GetString()!)
            .Where(u => Uri.TryCreate(u, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static ReporterCounts? NullIfEmpty(ReporterCounts counts)
        => counts == new ReporterCounts(null, null, null, null, null) ? null : counts;

    private static bool TryGetObject(JsonElement element, string name, out JsonElement value)
    {
        value = default;

        return element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out value)
            && value.ValueKind == JsonValueKind.Object;
    }

    private static int? ReadInt(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : null;
}

/// <summary>
/// Počty stránek webu k jednomu dni.
/// </summary>
/// <param name="Date">Datum ve tvaru <c>yyyy-MM-dd</c>.</param>
/// <param name="Counts">Počty podle kategorií.</param>
public sealed record ReporterHistoryEntry(string Date, ReporterCounts Counts);
