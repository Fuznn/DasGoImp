namespace DasGoImp.Routing;

public static class GeoMath
{
    private const double EarthRadiusKm = 6371.0;
    private const double RoadCircuityFactor = 1.18;
    private const double WalkMetersPerMinute = 75.0; // ~4.5 km/h

    public static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2.0) * Math.Sin(dLat / 2.0)
              + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2))
              * Math.Sin(dLon / 2.0) * Math.Sin(dLon / 2.0);

        var c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        return EarthRadiusKm * c;
    }

    public static int HaversineMeters(double lat1, double lon1, double lat2, double lon2)
    {
        return (int)Math.Round(HaversineKm(lat1, lon1, lat2, lon2) * 1000.0);
    }

    public static double EstimateRoadKm(double straightKm)
    {
        return Math.Max(0.15, straightKm * RoadCircuityFactor);
    }

    public static double EstimateWalkMinutes(double meters)
    {
        if (meters < 30.0)
            return 0.0;

        return Math.Max(1.0, meters / WalkMetersPerMinute);
    }

    private static double ToRadians(double degrees) => degrees * (Math.PI / 180.0);
}

public static class FareCalculator
{
    // LTFRB 2026 authorized fare matrix (Region IV-A / Cavite)
    private const decimal TraditionalBaseFare = 13.00m;
    private const decimal TraditionalPerKm = 1.80m;

    private const decimal ModernBaseFare = 15.00m;
    private const decimal ModernPerKm = 2.20m;

    private const double BaseDistanceKm = 4.0;

    public static decimal CalculateLegFare(TransitVehicleType vehicleType, double distanceKm)
    {
        var (baseFare, ratePerKm) = vehicleType switch
        {
            TransitVehicleType.ModernJeepney => (ModernBaseFare, ModernPerKm),
            TransitVehicleType.CityBus => (ModernBaseFare, ModernPerKm),
            _ => (TraditionalBaseFare, TraditionalPerKm)
        };

        if (distanceKm <= BaseDistanceKm)
            return baseFare;

        var extraKm = (decimal)(distanceKm - BaseDistanceKm);
        var rawFare = baseFare + (extraKm * ratePerKm);
        return Math.Round(rawFare * 4m, MidpointRounding.AwayFromZero) / 4m;
    }

    public static decimal ApplyPassengerDiscount(decimal regularFare, bool isDiscounted)
    {
        return isDiscounted ? Math.Round(regularFare * 0.80m, 2) : regularFare;
    }

    public static string GetVehicleBadgeText(TransitVehicleType vehicleType) => vehicleType switch
    {
        TransitVehicleType.ModernJeepney => "MODERN JEEPNEY",
        TransitVehicleType.CityBus => "CITY BUS",
        _ => "TRADITIONAL JEEPNEY"
    };
}

