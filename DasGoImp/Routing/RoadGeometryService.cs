using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace DasGoImp.Routing;

public static class RoadGeometryService
{
    private static readonly HttpClient Http = CreateHttpClient();
    private static readonly ConcurrentDictionary<string, IReadOnlyList<GeoPoint>> Cache = new();

    private static readonly HashSet<string> JunctionStopNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Salitran", "Guevarra St.", "Dasmariñas Central (WalterMart)", "Vista Mall Dasmariñas",
        "Pala-Pala", "Robinsons Place Dasmariñas", "SM City Dasmariñas", "Dasma Bayan",
        "Malihan", "Congressional Ave.", "Salawag Crossing", "Paliparan Crossing",
        "Molino-Paliparan South", "Unitop Paliparan", "Burol Main", "DLSU-D",
        "Kadiwa", "St. Peter", "Arena", "Fatima", "Helping / DBB-D"
    };

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DasGoImp/1.0");
        return client;
    }

    public static int CachedRouteCount => Cache.Count;

    public static void ClearCache() => Cache.Clear();

    public static async Task<RideRecommendationOption?> SnapOptionAsync(
        RouteSelection route,
        RideRecommendationOption? option,
        CancellationToken ct = default)
    {
        if (option is null || option.Legs.Count == 0 || !Services.UserSettingsService.SnapRoutesToRoads)
            return option;

        var tasks = option.Legs.Select(leg => SnapLegAsync(leg, route, ct)).ToArray();
        var snappedLegs = await Task.WhenAll(tasks).ConfigureAwait(false);

        return new RideRecommendationOption(
            name: option.Name,
            durationText: option.DurationText,
            rideSummaryText: option.RideSummaryText,
            baseFare: option.BaseFare,
            vehicleBadgeText: option.VehicleBadgeText,
            viaText: option.ViaText,
            boardAtText: option.BoardAtText,
            placardsInstruction: option.PlacardsInstruction,
            dropOffInstruction: option.DropOffInstruction,
            walkInstruction: option.WalkInstruction,
            fareBreakdownLabel: option.FareBreakdownLabel,
            totalDistanceKm: option.TotalDistanceKm,
            totalMinutes: option.TotalMinutes,
            transferCount: option.TransferCount,
            optimizationTag: option.OptimizationTag,
            legs: snappedLegs);
    }

    private static async Task<TransitLeg> SnapLegAsync(TransitLeg leg, RouteSelection route, CancellationToken ct)
    {
        var waypoints = ResolveLegWaypoints(leg, route);
        if (waypoints.Count < 2)
            return leg;

        // Route both transit and walk legs along public streets to avoid cutting through building interiors
        var coordStr = string.Join(";", waypoints.Select(p =>
            $"{p.Longitude.ToString("0.00000", CultureInfo.InvariantCulture)},{p.Latitude.ToString("0.00000", CultureInfo.InvariantCulture)}"));
        var cacheKey = $"street:{coordStr}";

        if (Cache.TryGetValue(cacheKey, out var cached))
            return leg with { Coordinates = cached };

        var snapped = await FetchDrivingRouteAsync(coordStr, ct).ConfigureAwait(false);
        if (snapped is { Count: >= 2 })
        {
            Cache.TryAdd(cacheKey, snapped);
            return leg with { Coordinates = snapped };
        }

        return leg;
    }

    private static List<GeoPoint> ResolveLegWaypoints(TransitLeg leg, RouteSelection route)
    {
        if (leg.IsWalk)
        {
            if (leg.RouteId == "walk-access" && leg.Coordinates.Count >= 1)
                return [new GeoPoint(route.StartingPoint.Latitude, route.StartingPoint.Longitude), leg.Coordinates[^1]];

            if (leg.RouteId == "walk-egress" && leg.Coordinates.Count >= 1)
                return [leg.Coordinates[0], new GeoPoint(route.Destination.Latitude, route.Destination.Longitude)];

            return leg.Coordinates.Count >= 2
                ? [leg.Coordinates[0], leg.Coordinates[^1]]
                : leg.Coordinates.ToList();
        }

        return SelectJunctionAndTurnWaypoints(leg.Coordinates, leg.StopNames, maxPoints: 12);
    }

    private static List<GeoPoint> SelectJunctionAndTurnWaypoints(
        IReadOnlyList<GeoPoint> coords,
        IReadOnlyList<string> stopNames,
        int maxPoints)
    {
        if (coords.Count <= 2)
            return coords.ToList();

        var kept = new List<GeoPoint> { coords[0] };
        for (var i = 1; i < coords.Count - 1; i++)
        {
            var isJunction = i < stopNames.Count && JunctionStopNames.Contains(stopNames[i]);
            var turnDegrees = ComputeTurnDegrees(coords[i - 1], coords[i], coords[i + 1]);
            if (isJunction || turnDegrees > 35.0)
                kept.Add(coords[i]);
        }
        kept.Add(coords[^1]);

        if (kept.Count <= maxPoints)
            return kept;

        var thinned = new List<GeoPoint>(maxPoints) { kept[0] };
        var step = (kept.Count - 1) / (double)(maxPoints - 1);
        for (var i = 1; i < maxPoints - 1; i++)
            thinned.Add(kept[(int)Math.Round(i * step)]);
        thinned.Add(kept[^1]);
        return thinned;
    }

    private static double ComputeTurnDegrees(GeoPoint a, GeoPoint b, GeoPoint c)
    {
        var v1x = b.Longitude - a.Longitude;
        var v1y = b.Latitude - a.Latitude;
        var v2x = c.Longitude - b.Longitude;
        var v2y = c.Latitude - b.Latitude;

        var len1 = Math.Sqrt(v1x * v1x + v1y * v1y);
        var len2 = Math.Sqrt(v2x * v2x + v2y * v2y);
        if (len1 < 1e-7 || len2 < 1e-7)
            return 0.0;

        var cosTheta = Math.Clamp((v1x * v2x + v1y * v2y) / (len1 * len2), -1.0, 1.0);
        return Math.Acos(cosTheta) * (180.0 / Math.PI);
    }

    private static async Task<IReadOnlyList<GeoPoint>?> FetchDrivingRouteAsync(string coordStr, CancellationToken ct)
    {
        var primary = $"https://router.project-osrm.org/route/v1/driving/{coordStr}?overview=full&geometries=geojson&continue_straight=true";
        var pts = await TryFetchOsrmGeometryAsync(primary, ct).ConfigureAwait(false);
        if (pts is { Count: >= 2 })
            return pts;

        var fallback = $"https://routing.openstreetmap.de/routed-car/route/v1/driving/{coordStr}?overview=full&geometries=geojson&continue_straight=true";
        return await TryFetchOsrmGeometryAsync(fallback, ct).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<GeoPoint>?> TryFetchOsrmGeometryAsync(string url, CancellationToken ct)
    {
        try
        {
            var response = await Http.GetFromJsonAsync<OsrmRouteResponse>(url, ct).ConfigureAwait(false);
            var coords = response?.Routes?.FirstOrDefault()?.Geometry?.Coordinates;
            if (coords is null || coords.Count < 2)
                return null;

            var points = new List<GeoPoint>(coords.Count);
            foreach (var pair in coords)
            {
                if (pair.Length >= 2)
                    points.Add(new GeoPoint(pair[1], pair[0]));
            }
            return points.Count >= 2 ? points : null;
        }
        catch
        {
            return null;
        }
    }

    private sealed class OsrmRouteResponse
    {
        [JsonPropertyName("routes")]
        public List<OsrmRoute>? Routes { get; set; }
    }

    private sealed class OsrmRoute
    {
        [JsonPropertyName("geometry")]
        public OsrmGeometry? Geometry { get; set; }
    }

    private sealed class OsrmGeometry
    {
        [JsonPropertyName("coordinates")]
        public List<double[]>? Coordinates { get; set; }
    }
}
