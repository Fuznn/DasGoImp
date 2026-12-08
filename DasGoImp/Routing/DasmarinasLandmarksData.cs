using DasGoImp;

namespace DasGoImp.Routing;

public static class DasmarinasLandmarksData
{
    private const int StaleCoordinateThresholdMeters = 30;

    public static IReadOnlyList<PlaceItem> Landmarks { get; } =
    [
        new("STI Dasmarinas", "Narciso Guevarra Street, Zone I (Pob.), Dasmariñas City, Cavite", 14.330610, 120.936481),
        new("SM City Dasmarinas", "Governor's Drive, Sampaloc I, Dasmariñas City, Cavite", 14.301848, 120.956761),
        new("WalterMart Dasmarinas", "Aguinaldo Highway, Zone IV (Pob.), Dasmariñas City, Cavite", 14.325610, 120.940798),
        new("De La Salle University", "Congressional Avenue, Bagong Bayan, Dasmariñas City, Cavite", 14.324180, 120.958555),
        new("Jollibee Paliparan", "Paliparan Road, Paliparan III, Dasmariñas City, Cavite", 14.320521, 120.985000),
        new("Volets Hotel & Resort", "Aguinaldo Highway, Zone IV (Pob.), Dasmariñas City, Cavite", 14.324800, 120.940500),
        new("Robinsons Place Dasmariñas", "Aguinaldo Highway cor. Governor's Drive, Sampaloc I, Dasmariñas City, Cavite", 14.300918, 120.954297),
        new("Vista Mall Dasmariñas", "Aguinaldo Highway, San Agustin II, Dasmariñas City, Cavite", 14.317633, 120.944785),
        new("Dasmariñas Central Market", "Central Market Square, Zone IV (Pob.), Dasmariñas City, Cavite", 14.322600, 120.944369),
        new("De La Salle University Medical Center", "Gov. D. Mangubat Blvd, Zone IV (Pob.), Dasmariñas City, Cavite", 14.327815, 120.943252),
        new("Emilio Aguinaldo College Dasmariñas", "Gov. D. Mangubat Blvd, Burol, Dasmariñas City, Cavite", 14.324658, 120.946165),
        new("Philippine Christian University", "Aguinaldo Highway, Sampaloc I, Dasmariñas City, Cavite", 14.291720, 120.963417),
        new("Pagamutan ng Dasmariñas", "Pagamutan Circle, Burol II, Dasmariñas City, Cavite", 14.322823, 120.961556),
        new("Dasmariñas City Hall", "Malihan Street, Zone IV (Pob.), Dasmariñas City, Cavite", 14.326598, 120.936394),
        new("Dasmariñas Integrated High School", "Congressional Avenue, Burol I, Dasmariñas City, Cavite", 14.324508, 120.960661),
        new("Unitop Mall Dasmariñas", "Governor's Drive, Paliparan I, Dasmariñas City, Cavite", 14.286618, 120.987566),
        new("The District Dasmariñas", "Molino-Paliparan Road, Salawag, Dasmariñas City, Cavite", 14.359585, 120.982263),
        new("Manila Memorial Park Dasmariñas", "Governor's Drive, Sampaloc, Dasmariñas City, Cavite", 14.296715, 120.974348),
        new("First Cavite Industrial Estate", "Langkaan II, Dasmariñas City, Cavite", 14.278248, 120.935990),
        new("LTO Dasmariñas", "Don Placido Campos Avenue, Sabang, Dasmariñas City, Cavite", 14.349423, 120.923181),
        new("Emmanuel Public Market", "Francisco Barzaga Road, Emmanuel Bergado I, Dasmariñas City, Cavite", 14.315377, 120.958091),
        new("Luzviminda Public Market", "Teodorico Sarosario Street, Luzviminda II, Dasmariñas City, Cavite", 14.310073, 120.969644)
    ];

    public static PlaceItem? FindByName(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return null;

        foreach (var landmark in Landmarks)
        {
            if (string.Equals(landmark.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                return landmark;
        }

        foreach (var stop in TransitNetwork.Dasmarinas.Stops)
        {
            if (string.Equals(stop.Name, trimmed, StringComparison.OrdinalIgnoreCase) ||
                stop.Aliases.Any(a => string.Equals(a, trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                return new PlaceItem(
                    stop.Name,
                    $"{stop.Area}, Dasmariñas City, Cavite",
                    stop.Latitude,
                    stop.Longitude);
            }
        }

        return null;
    }

    public static PlaceItem Correct(PlaceItem place)
    {
        var match = FindByName(place.Name);
        if (match is null)
            return place;

        var driftMeters = GeoMath.HaversineMeters(
            place.Latitude,
            place.Longitude,
            match.Latitude,
            match.Longitude);

        return driftMeters > StaleCoordinateThresholdMeters
            ? new PlaceItem(place.Name, place.Address, match.Latitude, match.Longitude, place.IsSaved)
            : place;
    }
}

