namespace DasGoImp.Routing;

public static class McRaptorRouter
{
    private const int DefaultMaxRounds = 3;
    private const double TransferSlackMinutes = 2.0;

    public static List<McRaptorJourney> FindJourneys(
        string originName,
        double originLat,
        double originLon,
        string destName,
        double destLat,
        double destLon,
        int maxRounds = DefaultMaxRounds,
        int maxResults = 5)
    {
        var net = TransitNetwork.Dasmarinas;
        var originAccess = net.ResolveCandidateStops(originName, originLat, originLon);
        var destAccess = net.ResolveCandidateStops(destName, destLat, destLon);
        if (originAccess.Count == 0 || destAccess.Count == 0)
            return [];

        var stopCount = net.Stops.Count;
        var bags = new List<RaptorLabel>[maxRounds + 1][];
        for (var r = 0; r <= maxRounds; r++)
        {
            bags[r] = new List<RaptorLabel>[stopCount];
            for (var s = 0; s < stopCount; s++)
                bags[r][s] = [];
        }

        var bestAtStop = new List<RaptorLabel>[stopCount];
        for (var s = 0; s < stopCount; s++)
            bestAtStop[s] = [];

        var marked = SeedOriginStops(originAccess, bags[0], bestAtStop);

        for (var round = 1; round <= maxRounds; round++)
        {
            var queue = BuildRouteQueue(net, marked);
            var nextMarked = ScanRoutes(net, round, queue, bags, bestAtStop);
            RelaxFootpaths(net, round, nextMarked, bags, bestAtStop);

            if (nextMarked.Count == 0)
                break;

            marked = nextMarked;
        }

        return McRaptorJourneyBuilder.ExtractRankedJourneys(
            net, bags, destAccess,
            originName, originLat, originLon,
            destName, destLat, destLon,
            maxRounds, maxResults);
    }

    private static HashSet<int> SeedOriginStops(
        IReadOnlyList<CandidateStopAccess> originAccess,
        List<RaptorLabel>[] roundZeroBags,
        List<RaptorLabel>[] bestAtStop)
    {
        var marked = new HashSet<int>();
        foreach (var access in originAccess)
        {
            var seed = new RaptorLabel
            {
                ArrivalMinutes = access.WalkMinutes,
                TotalFare = 0m,
                TotalWalkMeters = access.WalkMeters,
                Round = 0,
                StopIdx = access.StopIdx,
                IsFootpath = true
            };

            if (ParetoBagHelper.TryInsertIntoBag(roundZeroBags[access.StopIdx], seed) &&
                ParetoBagHelper.TryInsertIntoBag(bestAtStop[access.StopIdx], seed))
            {
                marked.Add(access.StopIdx);
            }
        }
        return marked;
    }

    private static Dictionary<int, int> BuildRouteQueue(TransitNetwork net, HashSet<int> markedStops)
    {
        var queue = new Dictionary<int, int>();
        foreach (var stopIdx in markedStops)
        {
            foreach (var (routeIdx, seq) in net.RoutesAtStop[stopIdx])
            {
                if (!queue.TryGetValue(routeIdx, out var existingSeq) || seq < existingSeq)
                    queue[routeIdx] = seq;
            }
        }
        return queue;
    }

    private static HashSet<int> ScanRoutes(
        TransitNetwork net,
        int round,
        Dictionary<int, int> queue,
        List<RaptorLabel>[][] bags,
        List<RaptorLabel>[] bestAtStop)
    {
        var nextMarked = new HashSet<int>();
        foreach (var (routeIdx, startSeq) in queue)
        {
            var route = net.Routes[routeIdx];
            var routeBag = new List<RouteBoardEntry>();

            for (var seq = startSeq; seq < route.StopIds.Count; seq++)
            {
                var stopIdx = net.StopIndexById[route.StopIds[seq]];

                foreach (var entry in routeBag)
                {
                    if (entry.BoardSeq >= seq)
                        continue;

                    var legKm = Math.Max(0.15, route.CumulativeKm[seq] - route.CumulativeKm[entry.BoardSeq]);
                    var rideMin = route.CumulativeMinutes[seq] - route.CumulativeMinutes[entry.BoardSeq];
                    var legFare = FareCalculator.CalculateLegFare(route.VehicleType, legKm);

                    var candidate = new RaptorLabel
                    {
                        ArrivalMinutes = entry.BoardTime + rideMin,
                        TotalFare = entry.BaseLabel.TotalFare + legFare,
                        TotalWalkMeters = entry.BaseLabel.TotalWalkMeters,
                        Round = round,
                        StopIdx = stopIdx,
                        IsFootpath = false,
                        RouteIdx = routeIdx,
                        BoardStopSeqIdx = entry.BoardSeq,
                        AlightStopSeqIdx = seq,
                        LegDistanceKm = legKm,
                        LegDurationMinutes = rideMin + (entry.BoardTime - entry.BaseLabel.ArrivalMinutes),
                        LegFare = legFare,
                        Parent = entry.BaseLabel
                    };

                    if (!ParetoBagHelper.IsDominatedByBag(bestAtStop[stopIdx], candidate) &&
                        ParetoBagHelper.TryInsertIntoBag(bags[round][stopIdx], candidate))
                    {
                        ParetoBagHelper.TryInsertIntoBag(bestAtStop[stopIdx], candidate);
                        nextMarked.Add(stopIdx);
                    }
                }

                var waitPenalty = route.AverageWaitMinutes + (round > 1 ? TransferSlackMinutes : 0.0);
                foreach (var prevLabel in bags[round - 1][stopIdx])
                {
                    if (prevLabel.RouteIdx == routeIdx)
                        continue;

                    var boardEntry = new RouteBoardEntry(seq, prevLabel, prevLabel.ArrivalMinutes + waitPenalty);
                    ParetoBagHelper.InsertIntoRouteBag(routeBag, boardEntry, route);
                }
            }
        }
        return nextMarked;
    }

    private static void RelaxFootpaths(
        TransitNetwork net,
        int round,
        HashSet<int> nextMarked,
        List<RaptorLabel>[][] bags,
        List<RaptorLabel>[] bestAtStop)
    {
        var footpathMarked = new List<int>();
        foreach (var stopIdx in nextMarked)
        {
            var nonWalkLabels = bags[round][stopIdx].Where(l => !l.IsFootpath).ToList();
            if (nonWalkLabels.Count == 0)
                continue;

            foreach (var fp in net.Footpaths[stopIdx])
            {
                foreach (var src in nonWalkLabels)
                {
                    var fpLabel = new RaptorLabel
                    {
                        ArrivalMinutes = src.ArrivalMinutes + fp.WalkMinutes,
                        TotalFare = src.TotalFare,
                        TotalWalkMeters = src.TotalWalkMeters + fp.DistanceMeters,
                        Round = round,
                        StopIdx = fp.ToStopIdx,
                        IsFootpath = true,
                        LegDistanceKm = fp.DistanceMeters / 1000.0,
                        LegDurationMinutes = fp.WalkMinutes,
                        Parent = src
                    };

                    if (!ParetoBagHelper.IsDominatedByBag(bestAtStop[fp.ToStopIdx], fpLabel) &&
                        ParetoBagHelper.TryInsertIntoBag(bags[round][fp.ToStopIdx], fpLabel))
                    {
                        ParetoBagHelper.TryInsertIntoBag(bestAtStop[fp.ToStopIdx], fpLabel);
                        footpathMarked.Add(fp.ToStopIdx);
                    }
                }
            }
        }

        foreach (var fpStop in footpathMarked)
            nextMarked.Add(fpStop);
    }
}
