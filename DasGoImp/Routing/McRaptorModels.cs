namespace DasGoImp.Routing;

internal sealed class RaptorLabel
{
    public double ArrivalMinutes { get; init; }
    public decimal TotalFare { get; init; }
    public int TotalWalkMeters { get; init; }
    public int Round { get; init; }
    public int StopIdx { get; init; }
    public bool IsFootpath { get; init; }
    public int RouteIdx { get; init; } = -1;
    public int BoardStopSeqIdx { get; init; } = -1;
    public int AlightStopSeqIdx { get; init; } = -1;
    public double LegDistanceKm { get; init; }
    public double LegDurationMinutes { get; init; }
    public decimal LegFare { get; init; }
    public RaptorLabel? Parent { get; init; }
}

internal sealed record RouteBoardEntry(int BoardSeq, RaptorLabel BaseLabel, double BoardTime);

internal sealed record CandidateJourney(
    RaptorLabel FinalLabel,
    CandidateStopAccess Egress,
    double TotalMinutes,
    decimal TotalFare,
    int TotalWalkMeters,
    int TransferCount);

internal static class ParetoBagHelper
{
    private const int MaxBagSizePerStop = 24;

    public static bool Dominates(RaptorLabel a, RaptorLabel b)
    {
        return a.ArrivalMinutes <= b.ArrivalMinutes &&
               a.TotalFare <= b.TotalFare &&
               a.TotalWalkMeters <= b.TotalWalkMeters &&
               (a.ArrivalMinutes < b.ArrivalMinutes || a.TotalFare < b.TotalFare || a.TotalWalkMeters < b.TotalWalkMeters);
    }

    public static bool IsDominatedByBag(List<RaptorLabel> bag, RaptorLabel candidate)
    {
        foreach (var existing in bag)
        {
            if (Dominates(existing, candidate))
                return true;
        }
        return false;
    }

    public static bool TryInsertIntoBag(List<RaptorLabel> bag, RaptorLabel candidate)
    {
        if (IsDominatedByBag(bag, candidate))
            return false;

        for (var i = bag.Count - 1; i >= 0; i--)
        {
            if (Dominates(candidate, bag[i]))
                bag.RemoveAt(i);
        }

        if (bag.Count >= MaxBagSizePerStop)
        {
            var worstIdx = 0;
            var worstScore = bag[0].ArrivalMinutes + (double)bag[0].TotalFare;
            for (var i = 1; i < bag.Count; i++)
            {
                var score = bag[i].ArrivalMinutes + (double)bag[i].TotalFare;
                if (score > worstScore)
                {
                    worstScore = score;
                    worstIdx = i;
                }
            }
            if (candidate.ArrivalMinutes + (double)candidate.TotalFare >= worstScore)
                return false;
            bag.RemoveAt(worstIdx);
        }

        bag.Add(candidate);
        return true;
    }

    public static void InsertIntoRouteBag(List<RouteBoardEntry> routeBag, RouteBoardEntry candidate, TransitRoute route)
    {
        var candOffset = candidate.BoardTime - route.CumulativeMinutes[candidate.BoardSeq];
        foreach (var existing in routeBag)
        {
            var exOffset = existing.BoardTime - route.CumulativeMinutes[existing.BoardSeq];
            if (existing.BoardSeq <= candidate.BoardSeq &&
                exOffset <= candOffset &&
                existing.BaseLabel.TotalFare <= candidate.BaseLabel.TotalFare &&
                existing.BaseLabel.TotalWalkMeters <= candidate.BaseLabel.TotalWalkMeters)
            {
                return;
            }
        }

        for (var i = routeBag.Count - 1; i >= 0; i--)
        {
            var existing = routeBag[i];
            var exOffset = existing.BoardTime - route.CumulativeMinutes[existing.BoardSeq];
            if (candidate.BoardSeq <= existing.BoardSeq &&
                candOffset <= exOffset &&
                candidate.BaseLabel.TotalFare <= existing.BaseLabel.TotalFare &&
                candidate.BaseLabel.TotalWalkMeters <= existing.BaseLabel.TotalWalkMeters)
            {
                routeBag.RemoveAt(i);
            }
        }

        routeBag.Add(candidate);
    }
}

