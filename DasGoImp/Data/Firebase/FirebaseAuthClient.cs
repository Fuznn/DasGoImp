using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DasGoImp.Data.Firebase;

public sealed record FirebaseAuthSession(
    string UserId,
    string Email,
    string FullName,
    string IdToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    DateTime CreatedAtUtc);

public sealed record FirebaseTokenRefreshResult(
    string UserId,
    string IdToken,
    string RefreshToken,
    DateTime ExpiresAtUtc);

public sealed record FirebaseAccountInfo(
    string UserId,
    string Email,
    string FullName,
    DateTime CreatedAtUtc);

/// <summary>
/// Thin REST client for Firebase Authentication Identity Toolkit and Secure Token endpoints.
/// </summary>
public static class FirebaseAuthClient
{
    private const string IdentityToolkitBaseUrl = "https://identitytoolkit.googleapis.com/v1";
    private const string SecureTokenBaseUrl = "https://securetoken.googleapis.com/v1";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    public static async Task<FirebaseAuthSession> SignUpAsync(
        string fullName,
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var signUpUrl = $"{IdentityToolkitBaseUrl}/accounts:signUp?key={Uri.EscapeDataString(settings.ApiKey)}";

        using var signUpDoc = await PostJsonAsync(
            signUpUrl,
            new { email, password, returnSecureToken = true },
            cancellationToken);

        var root = signUpDoc.RootElement;
        var userId = GetString(root, "localId");
        var resolvedEmail = GetString(root, "email", email);
        var idToken = GetString(root, "idToken");
        var refreshToken = GetString(root, "refreshToken");
        var expiresAtUtc = ParseExpiresAtUtc(root);

        if (!string.IsNullOrWhiteSpace(fullName) && !string.IsNullOrWhiteSpace(idToken))
        {
            var updateUrl = $"{IdentityToolkitBaseUrl}/accounts:update?key={Uri.EscapeDataString(settings.ApiKey)}";
            using var updateDoc = await PostJsonAsync(
                updateUrl,
                new { idToken, displayName = fullName.Trim(), returnSecureToken = true },
                cancellationToken);

            var updateRoot = updateDoc.RootElement;
            var updatedIdToken = GetString(updateRoot, "idToken");
            var updatedRefreshToken = GetString(updateRoot, "refreshToken");
            if (!string.IsNullOrWhiteSpace(updatedIdToken))
            {
                idToken = updatedIdToken;
                expiresAtUtc = ParseExpiresAtUtc(updateRoot);
            }

            if (!string.IsNullOrWhiteSpace(updatedRefreshToken))
                refreshToken = updatedRefreshToken;
        }

        return new FirebaseAuthSession(
            userId,
            resolvedEmail,
            fullName.Trim(),
            idToken,
            refreshToken,
            expiresAtUtc,
            DateTime.UtcNow);
    }

    public static async Task<FirebaseAuthSession> SignInAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var url = $"{IdentityToolkitBaseUrl}/accounts:signInWithPassword?key={Uri.EscapeDataString(settings.ApiKey)}";

        using var doc = await PostJsonAsync(
            url,
            new { email, password, returnSecureToken = true },
            cancellationToken);

        var root = doc.RootElement;
        return new FirebaseAuthSession(
            GetString(root, "localId"),
            GetString(root, "email", email),
            GetString(root, "displayName"),
            GetString(root, "idToken"),
            GetString(root, "refreshToken"),
            ParseExpiresAtUtc(root),
            DateTime.UtcNow);
    }

    public static async Task SendPasswordResetEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var url = $"{IdentityToolkitBaseUrl}/accounts:sendOobCode?key={Uri.EscapeDataString(settings.ApiKey)}";

        using var _ = await PostJsonAsync(
            url,
            new { requestType = "PASSWORD_RESET", email },
            cancellationToken);
    }

    public static async Task<FirebaseTokenRefreshResult> RefreshIdTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var url = $"{SecureTokenBaseUrl}/token?key={Uri.EscapeDataString(settings.ApiKey)}";
        using var form = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("grant_type", "refresh_token"),
            new KeyValuePair<string, string>("refresh_token", refreshToken)
        ]);

        using var doc = await SendRequestAsync(() => Http.PostAsync(url, form, cancellationToken), cancellationToken);
        var root = doc.RootElement;

        var expiresSeconds = ParseLong(root, "expires_in", 3600);
        return new FirebaseTokenRefreshResult(
            GetString(root, "user_id"),
            GetString(root, "id_token"),
            GetString(root, "refresh_token", refreshToken),
            DateTime.UtcNow.AddSeconds(Math.Max(60, expiresSeconds)));
    }

    public static async Task<FirebaseAccountInfo?> LookupUserAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var url = $"{IdentityToolkitBaseUrl}/accounts:lookup?key={Uri.EscapeDataString(settings.ApiKey)}";

        using var doc = await PostJsonAsync(url, new { idToken }, cancellationToken);
        if (!doc.RootElement.TryGetProperty("users", out var users) ||
            users.ValueKind != JsonValueKind.Array ||
            users.GetArrayLength() == 0)
        {
            return null;
        }

        var userElement = users[0];
        var createdMs = ParseLong(userElement, "createdAt", 0);
        var createdAtUtc = createdMs > 0
            ? DateTimeOffset.FromUnixTimeMilliseconds(createdMs).UtcDateTime
            : DateTime.UtcNow;

        return new FirebaseAccountInfo(
            GetString(userElement, "localId"),
            GetString(userElement, "email"),
            GetString(userElement, "displayName"),
            createdAtUtc);
    }

    private static Task<JsonDocument> PostJsonAsync(string url, object payload, CancellationToken cancellationToken)
        => SendRequestAsync(() => Http.PostAsJsonAsync(url, payload, cancellationToken), cancellationToken);

    private static async Task<JsonDocument> SendRequestAsync(
        Func<Task<HttpResponseMessage>> sendAsync,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await sendAsync();
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FirebaseException("Request to Firebase timed out. Please check your internet connection.", "NETWORK_TIMEOUT", innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new FirebaseException("Unable to reach Firebase. Please check your internet connection.", "NETWORK_ERROR", innerException: ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var (code, message) = ParseAuthError(body, response.StatusCode);
                throw new FirebaseException(message, code, response.StatusCode);
            }

            if (string.IsNullOrWhiteSpace(body))
                return JsonDocument.Parse("{}");

            return JsonDocument.Parse(body);
        }
    }

    private static (string Code, string Message) ParseAuthError(string body, HttpStatusCode statusCode)
    {
        var rawCode = string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var errorObj) &&
                errorObj.TryGetProperty("message", out var messageProp))
            {
                rawCode = messageProp.GetString() ?? string.Empty;
            }
        }
        catch
        {
            // Fall back to status-based error mapping when body is not JSON.
        }

        var normalizedCode = rawCode.Split(':')[0].Trim();
        var friendly = normalizedCode switch
        {
            "EMAIL_EXISTS" => "An account with this email already exists.",
            "INVALID_EMAIL" => "Please enter a valid email address.",
            "INVALID_LOGIN_CREDENTIALS" => "Invalid email or password.",
            "EMAIL_NOT_FOUND" => "No account found with that email address.",
            "INVALID_PASSWORD" => "Invalid email or password.",
            "USER_DISABLED" => "This account has been disabled.",
            "TOO_MANY_ATTEMPTS_TRY_LATER" => "Too many attempts. Please wait a moment and try again.",
            "OPERATION_NOT_ALLOWED" => "Email/Password sign-in is not enabled in Firebase Authentication.",
            "CONFIGURATION_NOT_FOUND" => "Firebase Authentication is not initialized for this project yet.",
            "TOKEN_EXPIRED" or "INVALID_REFRESH_TOKEN" => "Your session expired. Please sign in again.",
            _ when normalizedCode.StartsWith("WEAK_PASSWORD", StringComparison.Ordinal)
                => "Password is too weak. Please use at least 6 characters.",
            _ => string.IsNullOrWhiteSpace(rawCode)
                ? $"Firebase authentication failed ({(int)statusCode})."
                : $"Authentication error: {rawCode}"
        };

        return (normalizedCode, friendly);
    }

    private static DateTime ParseExpiresAtUtc(JsonElement root)
    {
        var expiresSeconds = ParseLong(root, "expiresIn", 3600);
        return DateTime.UtcNow.AddSeconds(Math.Max(60, expiresSeconds));
    }

    private static string GetString(JsonElement root, string name, string fallback = "")
    {
        return root.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? fallback
            : fallback;
    }

    private static long ParseLong(JsonElement root, string name, long fallback)
    {
        if (!root.TryGetProperty(name, out var prop))
            return fallback;

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out var numericValue))
            return numericValue;

        if (prop.ValueKind == JsonValueKind.String &&
            long.TryParse(prop.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return fallback;
    }
}

