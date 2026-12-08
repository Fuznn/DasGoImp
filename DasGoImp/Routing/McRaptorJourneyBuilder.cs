namespace DasGoImp.Routing;

internal static class McRaptorJourneyBuilder
{
    public static List<McRaptorJourney> ExtractRankedJourneys(
        TransitNetwork net,
        List<RaptorLabel>[][] bags,
        IReadOnlyList<CandidateStopAccess> destAccess,
        string originName,
        double originLat,
        double originLon,
        string destName,
        double destLat,
        double destLon,
        int maxRounds,
        int maxResults)
    {
        var directMeters = GeoMath.HaversineMeters(originLat, originLon, destLat, destLon);
        var directRoadKm = directMeters <= 25 ? 0.0 : GeoMath.EstimateRoadKm(directMeters / 1000.0);
        var directWalkMin = Math.Max(1.0, GeoMath.EstimateWalkMinutes(directRoadKm * 1000.0));

        var candidates = new List<CandidateJourney>();
        foreach (var egress in destAccess)
        {
            for (var r = 1; r <= maxRounds; r++)
            {
                foreach (var label in bags[r][egress.StopIdx])
                {
                    if (label.IsFootpath)
                        continue;

                    var totalWalkM = label.TotalWalkMeters + egress.WalkMeters;
                    var totalMin = label.ArrivalMinutes + egress.WalkMinutes;

                    // If transit requires walking as far as (or farther than) walking directly, it's unreachable/useless by transit
                    if (directMeters > 0 && totalWalkM >= directMeters)
                        continue;
                    if (directMeters <= 800 && totalMin > directWalkMin + 10.0)
                        continue;

                    candidates.Add(new CandidateJourney(label, egress, totalMin, label.TotalFare, totalWalkM, r - 1));
                }
            }
        }

        if (candidates.Count == 0)
            return [BuildDirectWalkJourney(originName, originLat, originLon, destName, destLat, destLon, directMeters, directRoadKm, directWalkMin)];

        var bestMin = candidates.Min(c => c.TotalMinutes);
        var bestFare = candidates.Min(c => c.TotalFare);
        var minTransfers = candidates.Min(c => c.TransferCount);

        var selected = new Dictionary<string, McRaptorJourney>();
        foreach (var c in candidates
            .OrderBy(c => c.TransferCount)
            .ThenBy(c => c.TotalMinutes)
            .ThenBy(c => c.TotalWalkMeters)
            .ThenBy(c => c.TotalFare))
        {
            var isPareto = !candidates.Any(other =>
                other.TotalMinutes <= c.TotalMinutes &&
                other.TotalFare <= c.TotalFare &&
                other.TransferCount <= c.TransferCount &&
                other.TotalWalkMeters <= c.TotalWalkMeters &&
                (other.TotalMinutes < c.TotalMinutes || other.TotalFare < c.TotalFare ||
                 other.TransferCount < c.TransferCount || other.TotalWalkMeters < c.TotalWalkMeters));

            var isNearOptimal = c.TotalMinutes <= bestMin + 12.0 &&
                                c.TotalFare <= bestFare + 8.0m &&
                                c.TransferCount <= minTransfers + 1;

            if (!isPareto && !isNearOptimal)
                continue;

            var journey = ReconstructJourney(net, c, originName, originLat, originLon, destName, destLat, destLon);
            if (journey.Legs.Count == 0)
                continue;

            var signature = string.Join("|", journey.Legs.Where(l => !l.IsWalk)
                .Select(l => net.Routes.First(rt => rt.Id == l.RouteId).BaseRouteKey));

            if (string.IsNullOrEmpty(signature))
                continue;

            if (!selected.TryGetValue(signature, out var existing) || IsBetterVariant(journey, existing))
                selected[signature] = journey;
        }

        var list = TagAndRankJourneys(selected.Values.ToList(), maxResults);
        if (list.Count == 0)
            return [BuildDirectWalkJourney(originName, originLat, originLon, destName, destLat, destLon, directMeters, directRoadKm, directWalkMin)];

        if (directMeters <= 900 && list.Count < maxResults)
        {
            var walkOpt = BuildDirectWalkJourney(originName, originLat, originLon, destName, destLat, destLon, directMeters, directRoadKm, directWalkMin);
            if (walkOpt.TotalMinutes <= list[0].TotalMinutes + 10)
                list.Add(walkOpt);
        }

        return list;
    }

    private static McRaptorJourney BuildDirectWalkJourney(
        string originName, double originLat, double originLon,
        string destName, double destLat, double destLon,
        int directMeters, double directRoadKm, double directWalkMin)
    {
        var walkM = Math.Max(25, directMeters);
        var km = Math.Max(0.05, Math.Round(directRoadKm, 2));
        var mins = Math.Max(1, (int)Math.Round(directWalkMin));
        var leg = new TransitLeg(
            true, "walk-direct", $"Walk to {destName}", string.Empty, "WALK", "#4B6CB7",
            originName, destName, string.Empty, string.Empty, km, mins, 0m,
            [new GeoPoint(originLat, originLon), new GeoPoint(destLat, destLon)],
            [originName, destName]);

        return new McRaptorJourney([leg], mins, 0.00m, Math.Round(km, 1), walkM, 0, "WALK");
    }

    private static bool IsBetterVariant(McRaptorJourney candidate, McRaptorJourney existing)
    {
        if (candidate.TotalMinutes != existing.TotalMinutes)
            return candidate.TotalMinutes < existing.TotalMinutes;
        if (candidate.TotalWalkMeters != existing.TotalWalkMeters)
            return candidate.TotalWalkMeters < existing.TotalWalkMeters;
        return candidate.TotalFare < existing.TotalFare;
    }

    private static McRaptorJourney ReconstructJourney(
        TransitNetwork net, CandidateJourney candidate,
        string originName, double originLat, double originLon,
        string destName, double destLat, double destLon)
    {
        var chain = new List<RaptorLabel>();
        for (var cur = candidate.FinalLabel; cur is not null; cur = cur.Parent)
            chain.Add(cur);
        chain.Reverse();

        var legs = new List<TransitLeg>();
        var accessLabel = chain[0];
        if (accessLabel.TotalWalkMeters > 25)
        {
            var stop = net.Stops[accessLabel.StopIdx];
            legs.Add(new TransitLeg(
                true, "walk-access", $"Walk to {stop.Name}", string.Empty, "WALK", "#4B6CB7",
                originName, stop.Name, string.Empty, stop.Id,
                Math.Round(accessLabel.TotalWalkMeters / 1000.0, 2),
                Math.Max(1, (int)Math.Round(accessLabel.ArrivalMinutes)),
                0m,
                [new GeoPoint(originLat, originLon), new GeoPoint(stop.Latitude, stop.Longitude)],
                [originName, stop.Name]));
        }

        for (var i = 1; i < chain.Count; i++)
        {
            var step = chain[i];
            if (step.IsFootpath)
            {
                if ((int)Math.Round(step.LegDistanceKm * 1000) > 20 && step.Parent is not null)
                {
                    var fromStop = net.Stops[step.Parent.StopIdx];
                    var toStop = net.Stops[step.StopIdx];
                    legs.Add(new TransitLeg(
                        true, "walk-transfer", $"Walk from {fromStop.Name} to {toStop.Name}", string.Empty,
                        "TRANSFER WALK", "#4B6CB7", fromStop.Name, toStop.Name, fromStop.Id, toStop.Id,
                        Math.Round(step.LegDistanceKm, 2), Math.Max(1, (int)Math.Round(step.LegDurationMinutes)),
                        0m, [new GeoPoint(fromStop.Latitude, fromStop.Longitude), new GeoPoint(toStop.Latitude, toStop.Longitude)],
                        [fromStop.Name, toStop.Name]));
                }
                continue;
            }

            var route = net.Routes[step.RouteIdx];
            var coords = new List<GeoPoint>();
            var stopNames = new List<string>();
            for (var s = step.BoardStopSeqIdx; s <= step.AlightStopSeqIdx; s++)
            {
                var st = net.Stops[net.StopIndexById[route.StopIds[s]]];
                coords.Add(new GeoPoint(st.Latitude, st.Longitude));
                stopNames.Add(st.Name);
            }

            var boardStop = net.Stops[net.StopIndexById[route.StopIds[step.BoardStopSeqIdx]]];
            var alightStop = net.Stops[net.StopIndexById[route.StopIds[step.AlightStopSeqIdx]]];
            legs.Add(new TransitLeg(
                false, route.Id, route.Name, route.Signage,
                FareCalculator.GetVehicleBadgeText(route.VehicleType), route.ColorHex,
                boardStop.Name, alightStop.Name, boardStop.Id, alightStop.Id,
                Math.Round(step.LegDistanceKm, 2), Math.Max(2, (int)Math.Round(step.LegDurationMinutes)),
                step.LegFare, coords, stopNames));
        }

        if (candidate.Egress.WalkMeters > 25)
        {
            var lastStop = net.Stops[candidate.Egress.StopIdx];
            legs.Add(new TransitLeg(
                true, "walk-egress", $"Walk from {lastStop.Name}", string.Empty, "WALK", "#4B6CB7",
                lastStop.Name, destName, lastStop.Id, string.Empty,
                Math.Round(candidate.Egress.WalkMeters / 1000.0, 2),
                Math.Max(1, (int)Math.Round(candidate.Egress.WalkMinutes)),
                0m,
                [new GeoPoint(lastStop.Latitude, lastStop.Longitude), new GeoPoint(destLat, destLon)],
                [lastStop.Name, destName]));
        }

        var totalDist = Math.Max(0.3, Math.Round(legs.Sum(l => l.DistanceKm), 1));
        var transitCount = legs.Count(l => !l.IsWalk);
        return new McRaptorJourney(
            legs,
            Math.Max(2, (int)Math.Round(candidate.TotalMinutes)),
            candidate.TotalFare,
            totalDist,
            candidate.TotalWalkMeters,
            Math.Max(0, transitCount - 1),
            string.Empty);
    }

    private static List<McRaptorJourney> TagAndRankJourneys(List<McRaptorJourney> journeys, int maxResults)
    {
        if (journeys.Count == 0)
            return [];

        var fastestMin = journeys.Min(j => j.TotalMinutes);
        var cheapestFare = journeys.Min(j => j.TotalFare);
        var minWalk = journeys.Min(j => j.TotalWalkMeters);

        var sorted = journeys
            .OrderBy(j => j.TransferCount * 6.0 + j.TotalMinutes + (double)j.TotalFare * 0.25)
            .Take(maxResults)
            .ToList();

        var tagged = new List<McRaptorJourney>(sorted.Count);
        foreach (var j in sorted)
        {
            var tag = j.TotalMinutes == fastestMin ? "FASTEST"
                : j.TotalFare == cheapestFare ? "CHEAPEST"
                : j.TransferCount == 0 ? "DIRECT"
                : j.TotalWalkMeters == minWalk ? "FEWEST WALKS"
                : "ALTERNATIVE";

            tagged.Add(j with { OptimizationTag = tag });
        }

        return tagged;
    }
}
