namespace DasGoImp.Routing;

public static class JourneyRecommendationMapper
{
    public static List<RideRecommendationOption> MapToOptions(
        IReadOnlyList<McRaptorJourney> journeys,
        string originName,
        string destinationName,
        double originLat,
        double originLon,
        double destLat,
        double destLon)
    {
        if (journeys.Count == 0)
            return [CreateWalkFallback(originName, destinationName, originLat, originLon, destLat, destLon)];

        var options = new List<RideRecommendationOption>(journeys.Count);
        foreach (var journey in journeys)
            options.Add(MapSingle(journey, destinationName));

        return options;
    }

    private static RideRecommendationOption MapSingle(McRaptorJourney journey, string destinationName)
    {
        var transitLegs = journey.Legs.Where(l => !l.IsWalk).ToList();
        var walkLegs = journey.Legs.Where(l => l.IsWalk).ToList();

        if (transitLegs.Count == 0)
        {
            return new RideRecommendationOption(
                name: "Walk Direct",
                durationText: $"{journey.TotalMinutes} mins",
                rideSummaryText: "Walk only - No jeepney needed",
                baseFare: 0.00m,
                vehicleBadgeText: "WALK",
                viaText: $"Walk directly to {destinationName}",
                boardAtText: "Current location",
                placardsInstruction: "No jeepney ride required; destination is within walking distance.",
                dropOffInstruction: $"Follow the pedestrian path to {destinationName}.",
                walkInstruction: $"Walk {journey.TotalWalkMeters} meters to reach {destinationName}.",
                fareBreakdownLabel: "WALK DIRECT:",
                totalDistanceKm: journey.TotalDistanceKm,
                totalMinutes: journey.TotalMinutes,
                transferCount: 0,
                optimizationTag: "WALK",
                legs: journey.Legs);
        }

        var firstTransit = transitLegs[0];
        var lastTransit = transitLegs[^1];
        var hasEgressWalk = walkLegs.Any(w => w.RouteId == "walk-egress");

        var rideSummaryText = transitLegs.Count == 1
            ? (hasEgressWalk ? "1 Ride - Walk after drop-off" : "1 Ride - No transfer")
            : $"{transitLegs.Count} Rides - {journey.TransferCount} transfer";

        var displayName = transitLegs.Count == 1
            ? firstTransit.RouteName
            : $"{firstTransit.RouteName} → {lastTransit.RouteName}";

        var viaText = transitLegs.Count == 1
            ? $"Via {firstTransit.FromStopName} to {firstTransit.ToStopName}"
            : $"Via {string.Join(" → ", transitLegs.Select(t => t.ToStopName))}";

        var placardText = transitLegs.Count == 1
            ? $"Check the placard and para the vehicle with signage \"{firstTransit.Signage}\"."
            : $"Board \"{firstTransit.Signage}\", alight at {firstTransit.ToStopName}, then transfer to \"{lastTransit.Signage}\".";

        var dropOffText = transitLegs.Count == 1
            ? $"Alight at {lastTransit.ToStopName} ({lastTransit.StopNames.Count - 1} stops, ~{lastTransit.DurationMinutes} mins)."
            : $"Complete final leg and alight at {lastTransit.ToStopName}.";

        var egressWalk = walkLegs.LastOrDefault(w => w.RouteId == "walk-egress");
        var walkText = egressWalk is not null
            ? $"Walk about {(int)Math.Round(egressWalk.DistanceKm * 1000)} meters ({egressWalk.DurationMinutes} min) to reach {destinationName}."
            : $"Short walk from {lastTransit.ToStopName} stop to {destinationName}.";

        var fareLabel = transitLegs.Count == 1
            ? $"{firstTransit.RouteName.ToUpperInvariant()}:"
            : $"TOTAL ({transitLegs.Count} RIDES):";

        return new RideRecommendationOption(
            name: displayName,
            durationText: $"{journey.TotalMinutes} mins",
            rideSummaryText: rideSummaryText,
            baseFare: journey.TotalFare,
            vehicleBadgeText: firstTransit.VehicleBadgeText,
            viaText: viaText,
            boardAtText: firstTransit.FromStopName,
            placardsInstruction: placardText,
            dropOffInstruction: dropOffText,
            walkInstruction: walkText,
            fareBreakdownLabel: fareLabel,
            totalDistanceKm: journey.TotalDistanceKm,
            totalMinutes: journey.TotalMinutes,
            transferCount: journey.TransferCount,
            optimizationTag: journey.OptimizationTag,
            legs: journey.Legs);
    }

    private static RideRecommendationOption CreateWalkFallback(
        string originName,
        string destinationName,
        double originLat,
        double originLon,
        double destLat,
        double destLon)
    {
        var meters = Math.Max(50, GeoMath.HaversineMeters(originLat, originLon, destLat, destLon));
        var mins = Math.Max(1, (int)Math.Round(GeoMath.EstimateWalkMinutes(meters)));
        var km = Math.Round(meters / 1000.0, 2);

        var leg = new TransitLeg(
            IsWalk: true,
            RouteId: "walk-direct",
            RouteName: $"Walk to {destinationName}",
            Signage: string.Empty,
            VehicleBadgeText: "WALK",
            ColorHex: "#4B6CB7",
            FromStopName: originName,
            ToStopName: destinationName,
            BoardStopId: string.Empty,
            AlightStopId: string.Empty,
            DistanceKm: km,
            DurationMinutes: mins,
            Fare: 0.00m,
            Coordinates: [new GeoPoint(originLat, originLon), new GeoPoint(destLat, destLon)],
            StopNames: [originName, destinationName]);

        return new RideRecommendationOption(
            name: "Walk Direct",
            durationText: $"{mins} mins",
            rideSummaryText: "Walk only - Nearby destination",
            baseFare: 0.00m,
            vehicleBadgeText: "WALK",
            viaText: $"Walk from {originName} to {destinationName}",
            boardAtText: originName,
            placardsInstruction: "No jeepney ride needed for this short distance.",
            dropOffInstruction: $"Proceed directly toward {destinationName}.",
            walkInstruction: $"Walk {meters} meters ({mins} mins) to reach your destination.",
            fareBreakdownLabel: "WALK DIRECT:",
            totalDistanceKm: Math.Max(0.1, km),
            totalMinutes: mins,
            transferCount: 0,
            optimizationTag: "DIRECT",
            legs: [leg]);
    }
}

