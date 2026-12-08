using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DasGoImp.Data.Firebase;

public sealed record FirebaseProfileUpdateResult(
    string DisplayName,
    string? IdToken,
    string? RefreshToken,
    DateTime? ExpiresAtUtc);

/// <summary>
/// REST client for updating Firebase Authentication profile display name and password.
/// </summary>
public static class FirebaseProfileClient
{
    private const string IdentityToolkitBaseUrl = "https://identitytoolkit.googleapis.com/v1";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    public static Task<FirebaseProfileUpdateResult> UpdateDisplayNameAsync(
        string idToken,
        string fullName,
        CancellationToken cancellationToken = default)
    {
        var trimmed = fullName.Trim();
        return UpdateAccountAsync(
            new { idToken, displayName = trimmed, returnSecureToken = true },
            trimmed,
            cancellationToken);
    }

    public static Task<FirebaseProfileUpdateResult> UpdatePasswordAsync(
        string idToken,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        return UpdateAccountAsync(
            new { idToken, password = newPassword, returnSecureToken = true },
            string.Empty,
            cancellationToken);
    }

    private static async Task<FirebaseProfileUpdateResult> UpdateAccountAsync(
        object payload,
        string fallbackDisplayName,
        CancellationToken cancellationToken)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var url = $"{IdentityToolkitBaseUrl}/accounts:update?key={Uri.EscapeDataString(settings.ApiKey)}";

        HttpResponseMessage response;
        try
        {
            response = await Http.PostAsJsonAsync(url, payload, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FirebaseException("Request to Firebase timed out. Please check your connection.", "NETWORK_TIMEOUT", innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new FirebaseException("Unable to reach Firebase. Please check your connection.", "NETWORK_ERROR", innerException: ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var (code, message) = ParseUpdateError(body, response.StatusCode);
                throw new FirebaseException(message, code, response.StatusCode);
            }

            using var doc = string.IsNullOrWhiteSpace(body) ? JsonDocument.Parse("{}") : JsonDocument.Parse(body);
            var root = doc.RootElement;

            var displayName = GetOptionalString(root, "displayName") ?? fallbackDisplayName;
            var newIdToken = GetOptionalString(root, "idToken");
            var newRefreshToken = GetOptionalString(root, "refreshToken");
            var expiresAtUtc = ParseOptionalExpiresAtUtc(root);

            return new FirebaseProfileUpdateResult(displayName, newIdToken, newRefreshToken, expiresAtUtc);
        }
    }

    private static (string Code, string Message) ParseUpdateError(string body, HttpStatusCode statusCode)
    {
        var rawCode = string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var errorObj) &&
                errorObj.TryGetProperty("message", out var msgProp))
            {
                rawCode = msgProp.GetString() ?? string.Empty;
            }
        }
        catch
        {
            // Fall back to HTTP status message.
        }

        var normalized = rawCode.Split(':')[0].Trim();
        var friendly = normalized switch
        {
            "CREDENTIAL_TOO_OLD_LOGIN_AGAIN" => "For your security, please sign in again before changing your password.",
            "INVALID_ID_TOKEN" or "TOKEN_EXPIRED" => "Your session expired. Please sign in again.",
            _ when normalized.StartsWith("WEAK_PASSWORD", StringComparison.Ordinal)
                => "Password is too weak. Please use at least 6 characters.",
            _ => string.IsNullOrWhiteSpace(rawCode)
                ? $"Profile update failed ({(int)statusCode})."
                : $"Profile update failed: {rawCode}"
        };

        return (normalized, friendly);
    }

    private static string? GetOptionalString(JsonElement root, string name)
        => root.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static DateTime? ParseOptionalExpiresAtUtc(JsonElement root)
    {
        if (!root.TryGetProperty("expiresIn", out var prop))
            return null;

        long seconds = 0;
        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out var num))
            seconds = num;
        else if (prop.ValueKind == JsonValueKind.String &&
                 long.TryParse(prop.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            seconds = parsed;

        return seconds > 0 ? DateTime.UtcNow.AddSeconds(Math.Max(60, seconds)) : null;
    }
}

