using System.Text.Json;

namespace DasGoImp.Routing;

public static class MapRouteBridge
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string BuildRenderScript(RouteSelection route, RideRecommendationOption? option)
    {
        var legs = new List<object>();
        var stops = new List<object>();
        var seenStopKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (option?.Legs is not null)
        {
            foreach (var leg in option.Legs)
            {
                var coords = BuildLegCoordinates(leg, route);
                if (coords.Count >= 2)
                {
                    legs.Add(new
                    {
                        isWalk = leg.IsWalk,
                        color = leg.ColorHex,
                        name = leg.RouteName,
                        coordinates = coords
                    });
                }

                if (!leg.IsWalk && leg.Coordinates.Count >= 2)
                {
                    AddStopMarker(stops, seenStopKeys, leg.Coordinates[0], leg.FromStopName, "board", leg.ColorHex);
                    AddStopMarker(stops, seenStopKeys, leg.Coordinates[^1], leg.ToStopName, "alight", leg.ColorHex);
                }
            }
        }

        var payload = new
        {
            start = new
            {
                lat = route.StartingPoint.Latitude,
                lon = route.StartingPoint.Longitude,
                name = route.StartingPoint.Name
            },
            dest = new
            {
                lat = route.Destination.Latitude,
                lon = route.Destination.Longitude,
                name = route.Destination.Name
            },
            legs,
            stops
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        return $"window.renderTransitRoute({json});";
    }

    private static void AddStopMarker(
        List<object> stops,
        HashSet<string> seenStopKeys,
        GeoPoint point,
        string stopName,
        string kind,
        string colorHex)
    {
        var key = $"{stopName}:{point.Latitude:0.0000},{point.Longitude:0.0000}";
        if (!seenStopKeys.Add(key))
            return;

        stops.Add(new
        {
            lat = point.Latitude,
            lon = point.Longitude,
            name = stopName,
            kind,
            color = colorHex
        });
    }

    private static List<double[]> BuildLegCoordinates(TransitLeg leg, RouteSelection route)
    {
        if (!leg.IsWalk || leg.Coordinates.Count >= 2)
            return leg.Coordinates.Select(c => new[] { c.Longitude, c.Latitude }).ToList();

        if (leg.RouteId == "walk-access" && leg.Coordinates.Count == 1)
        {
            var pt = leg.Coordinates[0];
            return
            [
                [route.StartingPoint.Longitude, route.StartingPoint.Latitude],
                [pt.Longitude, pt.Latitude]
            ];
        }

        if (leg.RouteId == "walk-egress" && leg.Coordinates.Count == 1)
        {
            var pt = leg.Coordinates[0];
            return
            [
                [pt.Longitude, pt.Latitude],
                [route.Destination.Longitude, route.Destination.Latitude]
            ];
        }

        return leg.Coordinates.Select(c => new[] { c.Longitude, c.Latitude }).ToList();
    }
}

