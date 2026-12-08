using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DasGoImp.Routing;

namespace DasGoImp.Services;

public static class PlaceSearchService
{
    private const int DuplicateRadiusMeters = 75;

    private static readonly HttpClient HttpClient = CreateHttpClient();
    private static readonly ConcurrentDictionary<string, IReadOnlyList<PlaceItem>> Cache =
        new(StringComparer.OrdinalIgnoreCase);

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DasGoImp/1.0 (MAUI commuter app)");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        return client;
    }

    public static async Task<IReadOnlyList<PlaceItem>> SearchOnlineAsync(
        string query,
        CancellationToken ct = default)
    {
        var trimmed = query?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed))
            return [];

        var cacheKey = trimmed.ToLowerInvariant();
        if (Cache.TryGetValue(cacheKey, out var cached))
            return cached;

        try
        {
            var url = "https://nominatim.openstreetmap.org/search" +
                      "?format=jsonv2&limit=8&countrycodes=ph" +
                      "&viewbox=120.90,14.38,121.01,14.26&bounded=1" +
                      $"&q={Uri.EscapeDataString(trimmed)}";

            var results = await HttpClient.GetFromJsonAsync<List<NominatimPlaceDto>>(url, ct);
            if (results is null || results.Count == 0)
            {
                Cache[cacheKey] = [];
                return [];
            }

            var mapped = new List<PlaceItem>(results.Count);
            foreach (var dto in results)
            {
                if (!double.TryParse(dto.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                    !double.TryParse(dto.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
                {
                    continue;
                }

                var (name, address) = ParseNameAndAddress(dto.Name, dto.DisplayName, trimmed);
                mapped.Add(new PlaceItem(name, address, lat, lon));
            }

            Cache[cacheKey] = mapped;
            return mapped;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return [];
        }
    }

    public static async Task<PlaceItem?> ResolveAsync(string? text, CancellationToken ct = default)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return null;

        var exact = DasmarinasLandmarksData.FindByName(trimmed);
        if (exact is not null)
            return exact;

        var partial = RouteDataStore.AllSearchablePlaces.FirstOrDefault(p =>
            p.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
        if (partial is not null)
            return partial;

        var online = await SearchOnlineAsync(trimmed, ct);
        return online.Count > 0 ? online[0] : null;
    }

    public static List<PlaceItem> FilterLocal(string? query, bool savedOnly)
    {
        var trimmed = query?.Trim();
        IEnumerable<PlaceItem> source = savedOnly
            ? RouteDataStore.RecentPlaces.Where(p => p.IsSaved)
            : (!string.IsNullOrWhiteSpace(trimmed) ? RouteDataStore.AllSearchablePlaces : RouteDataStore.RecentPlaces);

        if (!string.IsNullOrWhiteSpace(trimmed))
        {
            source = source.Where(p =>
                p.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                p.Address.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
        }

        return source.ToList();
    }

    public static async Task<List<PlaceItem>> SearchDebouncedOnlineAsync(
        string query,
        IReadOnlyList<PlaceItem> local,
        CancellationToken ct)
    {
        await Task.Delay(450, ct);
        var online = await SearchOnlineAsync(query, ct);
        if (ct.IsCancellationRequested || online.Count == 0)
            return [];

        return FilterUniqueOnlineResults(online, local);
    }

    public static List<PlaceItem> FilterUniqueOnlineResults(
        IReadOnlyList<PlaceItem> online,
        IReadOnlyList<PlaceItem> local)
    {
        var filtered = new List<PlaceItem>();
        foreach (var item in online)
        {
            var isDuplicate = local.Any(existing =>
                string.Equals(existing.Name, item.Name, StringComparison.OrdinalIgnoreCase) ||
                GeoMath.HaversineMeters(existing.Latitude, existing.Longitude, item.Latitude, item.Longitude) <= DuplicateRadiusMeters);

            if (!isDuplicate)
                filtered.Add(item);
        }
        return filtered;
    }

    private static (string Name, string Address) ParseNameAndAddress(
        string? rawName,
        string? displayName,
        string fallbackName)
    {
        var full = displayName?.Trim() ?? string.Empty;
        var commaIndex = full.IndexOf(',');

        var name = !string.IsNullOrWhiteSpace(rawName)
            ? rawName.Trim()
            : commaIndex > 0
                ? full[..commaIndex].Trim()
                : (!string.IsNullOrWhiteSpace(full) ? full : fallbackName);

        var address = commaIndex >= 0 && commaIndex + 1 < full.Length
            ? full[(commaIndex + 1)..].Trim()
            : "Dasmariñas City, Cavite";

        return (name, address);
    }

    private sealed class NominatimPlaceDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }

        [JsonPropertyName("lat")]
        public string? Lat { get; set; }

        [JsonPropertyName("lon")]
        public string? Lon { get; set; }
    }
}
