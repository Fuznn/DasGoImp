namespace DasGoImp.Routing;

public enum TransitVehicleType
{
    TraditionalJeepney,
    ModernJeepney,
    CityBus
}

public readonly record struct GeoPoint(double Latitude, double Longitude);

public sealed record TransitStop(
    string Id,
    string Name,
    string Area,
    double Latitude,
    double Longitude,
    IReadOnlyList<string> Aliases);

public sealed class TransitRoute
{
    public TransitRoute(
        string id,
        string baseRouteKey,
        string name,
        string signage,
        string corridorSummary,
        string colorHex,
        TransitVehicleType vehicleType,
        double averageWaitMinutes,
        double averageSpeedKmh,
        IReadOnlyList<string> stopIds)
    {
        Id = id;
        BaseRouteKey = baseRouteKey;
        Name = name;
        Signage = signage;
        CorridorSummary = corridorSummary;
        ColorHex = colorHex;
        VehicleType = vehicleType;
        AverageWaitMinutes = averageWaitMinutes;
        AverageSpeedKmh = averageSpeedKmh;
        StopIds = stopIds;
        CumulativeKm = new double[stopIds.Count];
        CumulativeMinutes = new double[stopIds.Count];
    }

    public string Id { get; }
    public string BaseRouteKey { get; }
    public string Name { get; }
    public string Signage { get; }
    public string CorridorSummary { get; }
    public string ColorHex { get; }
    public TransitVehicleType VehicleType { get; }
    public double AverageWaitMinutes { get; }
    public double AverageSpeedKmh { get; }
    public IReadOnlyList<string> StopIds { get; }
    public double[] CumulativeKm { get; }
    public double[] CumulativeMinutes { get; }
}

public readonly record struct TransitFootpath(
    int FromStopIdx,
    int ToStopIdx,
    int DistanceMeters,
    double WalkMinutes);

public sealed record TransitLeg(
    bool IsWalk,
    string RouteId,
    string RouteName,
    string Signage,
    string VehicleBadgeText,
    string ColorHex,
    string FromStopName,
    string ToStopName,
    string BoardStopId,
    string AlightStopId,
    double DistanceKm,
    int DurationMinutes,
    decimal Fare,
    IReadOnlyList<GeoPoint> Coordinates,
    IReadOnlyList<string> StopNames);

public sealed record McRaptorJourney(
    IReadOnlyList<TransitLeg> Legs,
    int TotalMinutes,
    decimal TotalFare,
    double TotalDistanceKm,
    int TotalWalkMeters,
    int TransferCount,
    string OptimizationTag);

