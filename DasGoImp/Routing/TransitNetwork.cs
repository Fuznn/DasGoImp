namespace DasGoImp.Routing;

public sealed record CandidateStopAccess(int StopIdx, int WalkMeters, double WalkMinutes);

public sealed class TransitNetwork
{
    private const int MaxFootpathMeters = 500;
    private const int MaxFootpathsPerStop = 6;
    private const int MaxAccessRadiusMeters = 1800;

    private static readonly Lazy<TransitNetwork> Instance = new(() => new TransitNetwork());

    public static TransitNetwork Dasmarinas => Instance.Value;

    public IReadOnlyList<TransitStop> Stops { get; }
    public IReadOnlyDictionary<string, int> StopIndexById { get; }
    public IReadOnlyList<TransitRoute> Routes { get; }
    public IReadOnlyList<(int RouteIdx, int StopSeqIdx)>[] RoutesAtStop { get; }
    public IReadOnlyList<TransitFootpath>[] Footpaths { get; }

    private TransitNetwork()
    {
        var stops = DasmarinasStopsData.GetAllStops();
        Stops = stops;

        var stopIndexById = new Dictionary<string, int>(stops.Count, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < stops.Count; i++)
            stopIndexById[stops[i].Id] = i;
        StopIndexById = stopIndexById;

        var routes = DasmarinasRoutesData.GetAllRoutes();
        Routes = routes;

        var routesAtStop = new List<(int RouteIdx, int StopSeqIdx)>[stops.Count];
        for (var i = 0; i < stops.Count; i++)
            routesAtStop[i] = [];

        for (var rIdx = 0; rIdx < routes.Count; rIdx++)
        {
            var route = routes[rIdx];
            double cumKm = 0.0;
            double cumMin = 0.0;

            for (var sSeq = 0; sSeq < route.StopIds.Count; sSeq++)
            {
                if (!stopIndexById.TryGetValue(route.StopIds[sSeq], out var stopIdx))
                    throw new InvalidOperationException($"Unknown stop ID '{route.StopIds[sSeq]}' in route '{route.Id}'.");

                routesAtStop[stopIdx].Add((rIdx, sSeq));

                if (sSeq > 0)
                {
                    var prevIdx = stopIndexById[route.StopIds[sSeq - 1]];
                    var prev = stops[prevIdx];
                    var curr = stops[stopIdx];
                    var straightKm = GeoMath.HaversineKm(prev.Latitude, prev.Longitude, curr.Latitude, curr.Longitude);
                    var roadKm = GeoMath.EstimateRoadKm(straightKm);
                    var segMin = (roadKm / route.AverageSpeedKmh) * 60.0 + 0.5;
                    cumKm += roadKm;
                    cumMin += segMin;
                }

                route.CumulativeKm[sSeq] = cumKm;
                route.CumulativeMinutes[sSeq] = cumMin;
            }
        }

        RoutesAtStop = routesAtStop;
        Footpaths = BuildFootpaths(stops);
    }

    private static IReadOnlyList<TransitFootpath>[] BuildFootpaths(IReadOnlyList<TransitStop> stops)
    {
        var footpaths = new IReadOnlyList<TransitFootpath>[stops.Count];
        for (var i = 0; i < stops.Count; i++)
        {
            var neighbors = new List<TransitFootpath>();
            for (var j = 0; j < stops.Count; j++)
            {
                if (i == j)
                    continue;

                var distM = GeoMath.HaversineMeters(
                    stops[i].Latitude, stops[i].Longitude,
                    stops[j].Latitude, stops[j].Longitude);

                if (distM <= MaxFootpathMeters)
                {
                    neighbors.Add(new TransitFootpath(i, j, distM, GeoMath.EstimateWalkMinutes(distM)));
                }
            }

            neighbors.Sort((a, b) => a.DistanceMeters.CompareTo(b.DistanceMeters));
            if (neighbors.Count > MaxFootpathsPerStop)
                neighbors.RemoveRange(MaxFootpathsPerStop, neighbors.Count - MaxFootpathsPerStop);

            footpaths[i] = neighbors;
        }

        return footpaths;
    }

    public IReadOnlyList<CandidateStopAccess> ResolveCandidateStops(string placeName, double latitude, double longitude)
    {
        var results = new Dictionary<int, CandidateStopAccess>();
        var trimmed = placeName?.Trim() ?? string.Empty;

        // 1. Name/alias match boosts nearby stop selection without hiding actual walk distance
        if (!string.IsNullOrEmpty(trimmed))
        {
            for (var i = 0; i < Stops.Count; i++)
            {
                var stop = Stops[i];
                if (IsNameMatch(stop, trimmed))
                {
                    var actualM = GeoMath.HaversineMeters(latitude, longitude, stop.Latitude, stop.Longitude);
                    if (actualM <= 650)
                    {
                        var walkM = actualM <= 25 ? 0 : actualM;
                        results[i] = new CandidateStopAccess(i, walkM, GeoMath.EstimateWalkMinutes(walkM));
                    }
                }
            }
        }

        // 2. Nearby stops within 1800m by coordinates (up to 6 closest)
        var byDistance = new List<(int StopIdx, int DistanceM)>(Stops.Count);
        for (var i = 0; i < Stops.Count; i++)
        {
            var distM = GeoMath.HaversineMeters(latitude, longitude, Stops[i].Latitude, Stops[i].Longitude);
            byDistance.Add((i, distM));
        }

        byDistance.Sort((a, b) => a.DistanceM.CompareTo(b.DistanceM));

        var addedNearby = 0;
        foreach (var (stopIdx, distM) in byDistance)
        {
            if (distM > MaxAccessRadiusMeters || addedNearby >= 6)
                break;

            if (!results.ContainsKey(stopIdx))
            {
                var walkM = distM <= 25 ? 0 : distM;
                results[stopIdx] = new CandidateStopAccess(stopIdx, walkM, GeoMath.EstimateWalkMinutes(walkM));
            }
            addedNearby++;
        }

        // 3. Fallback to 4 nearest stops with TRUE walk distance when origin/destination is off-corridor
        if (results.Count == 0)
        {
            for (var k = 0; k < Math.Min(4, byDistance.Count); k++)
            {
                var (stopIdx, distM) = byDistance[k];
                var walkM = distM <= 25 ? 0 : distM;
                results[stopIdx] = new CandidateStopAccess(stopIdx, walkM, GeoMath.EstimateWalkMinutes(walkM));
            }
        }

        return results.Values.OrderBy(c => c.WalkMeters).ToList();
    }

    private static bool IsNameMatch(TransitStop stop, string query)
    {
        if (string.Equals(stop.Name, query, StringComparison.OrdinalIgnoreCase) ||
            stop.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            query.Contains(stop.Name, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var alias in stop.Aliases)
        {
            if (string.Equals(alias, query, StringComparison.OrdinalIgnoreCase) ||
                alias.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                query.Contains(alias, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

