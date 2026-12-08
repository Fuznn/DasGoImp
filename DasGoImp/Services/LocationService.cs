using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DasGoImp.Routing;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace DasGoImp.Services;

public sealed record LocationFetchResult(
    bool IsSuccess,
    Location? Location,
    string? ErrorTitle,
    string? ErrorMessage);

public static class LocationService
{
    private static readonly HttpClient ReverseGeocodeClient = CreateReverseGeocodeClient();

    public static Location? LastResolvedLocation { get; private set; }

    private static HttpClient CreateReverseGeocodeClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DasGoImp", "1.0"));
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        return client;
    }

    public static async Task<LocationFetchResult> GetCurrentLocationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var permission = await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                return status;
            });

            if (permission != PermissionStatus.Granted)
            {
                return new LocationFetchResult(
                    false,
                    null,
                    "Location access needed",
                    "Allow location access to use your current position.");
            }

            Location? location = null;
            try
            {
                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(8));
                location = await Geolocation.Default.GetLocationAsync(request, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Fall back to last known location when the active fix times out
            }

            location ??= await Geolocation.Default.GetLastKnownLocationAsync();
            if (location is null)
            {
                return new LocationFetchResult(
                    false,
                    null,
                    "Location unavailable",
                    "Your current location could not be determined right now.");
            }

            LastResolvedLocation = location;
            return new LocationFetchResult(true, location, null, null);
        }
        catch (FeatureNotSupportedException)
        {
            return new LocationFetchResult(
                false,
                null,
                "Location not supported",
                "This device does not support location services.");
        }
        catch (FeatureNotEnabledException)
        {
            return new LocationFetchResult(
                false,
                null,
                "Location is turned off",
                "Turn on Location / GPS in your device settings and try again.");
        }
        catch (PermissionException)
        {
            return new LocationFetchResult(
                false,
                null,
                "Location access needed",
                "Allow location access to use your current position.");
        }
        catch (OperationCanceledException)
        {
            return new LocationFetchResult(false, null, null, null);
        }
        catch (Exception)
        {
            return new LocationFetchResult(
                false,
                null,
                "Location unavailable",
                "Your current location could not be determined.");
        }
    }

    public static async Task<PlaceItem> BuildPlaceFromLocationAsync(
        Location location,
        CancellationToken cancellationToken = default)
    {
        var nearest = FindNearestTransitStop(location.Latitude, location.Longitude, out var nearestKm);
        var address = await TryReverseGeocodeAsync(location.Latitude, location.Longitude, cancellationToken);

        if (string.IsNullOrWhiteSpace(address))
        {
            address = nearest is not null && nearestKm <= 0.5
                ? $"Near {nearest.Name}, {nearest.Area}, Dasmariñas, Cavite"
                : $"{location.Latitude:0.00000}, {location.Longitude:0.00000} (Current GPS)";
        }

        return new PlaceItem("Current Location", address, location.Latitude, location.Longitude);
    }

    public static string BuildUserLocationScript(Location location)
    {
        var lat = location.Latitude.ToString(CultureInfo.InvariantCulture);
        var lon = location.Longitude.ToString(CultureInfo.InvariantCulture);
        return $"window.setUserLocation({lat}, {lon});";
    }

    private static TransitStop? FindNearestTransitStop(double latitude, double longitude, out double nearestKm)
    {
        TransitStop? best = null;
        nearestKm = double.MaxValue;

        foreach (var stop in TransitNetwork.Dasmarinas.Stops)
        {
            var km = GeoMath.HaversineKm(latitude, longitude, stop.Latitude, stop.Longitude);
            if (km < nearestKm)
            {
                nearestKm = km;
                best = stop;
            }
        }

        return best;
    }

    private static async Task<string?> TryReverseGeocodeAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(3500));

            var lat = latitude.ToString(CultureInfo.InvariantCulture);
            var lon = longitude.ToString(CultureInfo.InvariantCulture);
            var url = $"https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat={lat}&lon={lon}";
            var result = await ReverseGeocodeClient.GetFromJsonAsync<ReverseGeocodeResponse>(url, timeoutCts.Token);

            if (string.IsNullOrWhiteSpace(result?.DisplayName))
                return null;

            var parts = result.DisplayName
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? string.Join(", ", parts.Take(3)) : result.DisplayName;
        }
        catch
        {
            return null;
        }
    }

    private sealed class ReverseGeocodeResponse
    {
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;
    }
}
