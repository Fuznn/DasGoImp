using System.Collections.ObjectModel;
using DasGoImp.Data;
using DasGoImp.Routing;
using DasGoImp.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace DasGoImp;

public sealed class PlaceItem
{
    public PlaceItem(string name, string address, double latitude, double longitude, bool isSaved = false)
    {
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
        IsSaved = isSaved;
    }

    public string Name { get; }
    public string Address { get; }
    public double Latitude { get; }
    public double Longitude { get; }
    public bool IsSaved { get; set; }
}

public sealed class RideRecommendationOption
{
    public RideRecommendationOption(
        string name,
        string durationText,
        string rideSummaryText,
        decimal baseFare,
        string vehicleBadgeText,
        string viaText,
        string boardAtText,
        string placardsInstruction,
        string dropOffInstruction,
        string walkInstruction,
        string fareBreakdownLabel,
        double totalDistanceKm = 1.0,
        int totalMinutes = 10,
        int transferCount = 0,
        string optimizationTag = "",
        IReadOnlyList<TransitLeg>? legs = null)
    {
        Name = name;
        DurationText = durationText;
        RideSummaryText = rideSummaryText;
        BaseFare = baseFare;
        VehicleBadgeText = vehicleBadgeText;
        ViaText = viaText;
        BoardAtText = boardAtText;
        PlacardsInstruction = placardsInstruction;
        DropOffInstruction = dropOffInstruction;
        WalkInstruction = walkInstruction;
        FareBreakdownLabel = fareBreakdownLabel;
        TotalDistanceKm = totalDistanceKm;
        TotalMinutes = totalMinutes;
        TransferCount = transferCount;
        OptimizationTag = optimizationTag;
        Legs = legs ?? [];
    }

    public string Name { get; }
    public string DurationText { get; }
    public string RideSummaryText { get; }
    public decimal BaseFare { get; }
    public string VehicleBadgeText { get; }
    public string ViaText { get; }
    public string BoardAtText { get; }
    public string PlacardsInstruction { get; }
    public string DropOffInstruction { get; }
    public string WalkInstruction { get; }
    public string FareBreakdownLabel { get; }
    public double TotalDistanceKm { get; }
    public int TotalMinutes { get; }
    public int TransferCount { get; }
    public string OptimizationTag { get; }
    public IReadOnlyList<TransitLeg> Legs { get; }
    public string FormattedFare => $"₱{BaseFare:0.00}";

    public string SummaryStatsText
    {
        get
        {
            var transitCount = Legs.Count(l => !l.IsWalk);
            if (transitCount == 0)
                return $"{TotalDistanceKm:0.#} km - {TotalMinutes} mins - Walk only";

            var rideLabel = transitCount == 1 ? "1 Ride" : $"{transitCount} Rides";
            var transferLabel = TransferCount == 0
                ? "No transfer"
                : TransferCount == 1 ? "1 transfer" : $"{TransferCount} transfers";

            return $"{TotalDistanceKm:0.#} km - {TotalMinutes} mins - {rideLabel} - {transferLabel}";
        }
    }
}

public sealed class RouteSelection
{
    public RouteSelection(PlaceItem startingPoint, PlaceItem destination, string? savedRouteId = null)
    {
        StartingPoint = startingPoint;
        Destination = destination;
        SavedRouteId = savedRouteId;
    }

    public string? SavedRouteId { get; }
    public PlaceItem StartingPoint { get; }
    public PlaceItem Destination { get; }

    public string RouteTitle => $"{StartingPoint.Name} - {Destination.Name}";

    public double DistanceKm
    {
        get
        {
            var distance = Location.CalculateDistance(
                StartingPoint.Latitude,
                StartingPoint.Longitude,
                Destination.Latitude,
                Destination.Longitude,
                DistanceUnits.Kilometers);
            return Math.Max(0.5, Math.Round(distance, 1));
        }
    }

    public string DestinationSubtitleWithDistance => $"{DistanceKm:0.#}km - {Destination.Address}";

    public string SummaryStatsText
    {
        get
        {
            var displayKm = Math.Max(1, (int)Math.Round(DistanceKm));
            var estMinutes = DistanceKm <= 1.2 ? 16 : Math.Max(10, (int)Math.Round(DistanceKm * 12));
            return $"{displayKm} km - {estMinutes} mins - 1 Ride - No transfer";
        }
    }
}

public static class RouteDataStore
{
    static RouteDataStore()
    {
        AuthService.CurrentUserChanged += _ => ClearSavedRoutes();
    }

    private static PlaceItem Landmark(string name, bool isSaved)
    {
        var item = DasmarinasLandmarksData.FindByName(name)
            ?? throw new InvalidOperationException($"Unknown landmark '{name}'.");
        return new PlaceItem(item.Name, item.Address, item.Latitude, item.Longitude, isSaved);
    }

    public static List<PlaceItem> RecentPlaces { get; } =
    [
        Landmark("De La Salle University", isSaved: false),
        Landmark("WalterMart Dasmarinas", isSaved: true),
        Landmark("Volets Hotel & Resort", isSaved: false),
        Landmark("STI Dasmarinas", isSaved: true),
        Landmark("Jollibee Paliparan", isSaved: false),
        Landmark("SM City Dasmarinas", isSaved: true)
    ];

    public static ObservableCollection<RouteSelection> SavedRoutes { get; } = [];

    private static readonly Lazy<List<PlaceItem>> LazySearchablePlaces = new(() =>
    {
        var list = new List<PlaceItem>(RecentPlaces);
        var seen = new HashSet<string>(RecentPlaces.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);

        foreach (var landmark in DasmarinasLandmarksData.Landmarks)
        {
            if (seen.Add(landmark.Name))
                list.Add(landmark);
        }

        foreach (var stop in TransitNetwork.Dasmarinas.Stops)
        {
            var isDuplicateAlias = stop.Aliases.Any(seen.Contains) || seen.Contains(stop.Name);
            if (isDuplicateAlias)
                continue;

            seen.Add(stop.Name);
            list.Add(new PlaceItem(stop.Name, $"{stop.Area}, Dasmariñas City, Cavite", stop.Latitude, stop.Longitude));
        }

        return list;
    });

    public static IReadOnlyList<PlaceItem> AllSearchablePlaces => LazySearchablePlaces.Value;

    public static PlaceItem DefaultStartingPoint => RecentPlaces[3];

    public static PlaceItem DefaultDestination => RecentPlaces[5];

    public static void ClearSavedRoutes()
    {
        if (MainThread.IsMainThread)
        {
            SavedRoutes.Clear();
            return;
        }

        MainThread.BeginInvokeOnMainThread(() => SavedRoutes.Clear());
    }

    public static async Task RefreshSavedRoutesForCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var user = AuthService.CurrentUser;
        if (user is null)
        {
            ClearSavedRoutes();
            return;
        }

        var entities = await AppDataServices.SavedRoutes.GetByUserAsync(user.Id, cancellationToken);
        var mapped = entities.Select(entity => entity.ToRouteSelection()).ToList();

        void Apply()
        {
            SavedRoutes.Clear();
            foreach (var item in mapped)
                SavedRoutes.Add(item);
        }

        if (MainThread.IsMainThread)
            Apply();
        else
            await MainThread.InvokeOnMainThreadAsync(Apply);
    }

    public static async Task<bool> IsRouteSavedForCurrentUserAsync(
        RouteSelection route,
        CancellationToken cancellationToken = default)
    {
        var user = AuthService.CurrentUser;
        if (user is null)
            return false;

        return await AppDataServices.SavedRoutes.ExistsAsync(
            user.Id,
            route.StartingPoint.Name,
            route.Destination.Name,
            cancellationToken);
    }

    public static async Task<bool> TrySaveRouteAsync(
        RouteSelection route,
        CancellationToken cancellationToken = default)
    {
        var user = AuthService.CurrentUser;
        if (user is null)
            return false;

        var addedEntity = await AppDataServices.SavedRoutes.AddAsync(user.Id, route, cancellationToken);
        if (addedEntity is null)
            return false;

        var mapped = addedEntity.ToRouteSelection();
        if (MainThread.IsMainThread)
            SavedRoutes.Insert(0, mapped);
        else
            await MainThread.InvokeOnMainThreadAsync(() => SavedRoutes.Insert(0, mapped));

        return true;
    }

    public static List<RideRecommendationOption> GetRecommendationsForRoute(RouteSelection route)
    {
        var journeys = McRaptorRouter.FindJourneys(
            route.StartingPoint.Name,
            route.StartingPoint.Latitude,
            route.StartingPoint.Longitude,
            route.Destination.Name,
            route.Destination.Latitude,
            route.Destination.Longitude);

        return JourneyRecommendationMapper.MapToOptions(
            journeys,
            route.StartingPoint.Name,
            route.Destination.Name,
            route.StartingPoint.Latitude,
            route.StartingPoint.Longitude,
            route.Destination.Latitude,
            route.Destination.Longitude);
    }
}
