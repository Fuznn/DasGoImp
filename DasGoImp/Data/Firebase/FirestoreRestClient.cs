using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DasGoImp.Data.Firebase;

/// <summary>
/// Thin authenticated HTTP client for Cloud Firestore v1 REST document operations.
/// </summary>
public sealed class FirestoreRestClient
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private readonly Func<CancellationToken, Task<string?>> _idTokenProvider;

    public FirestoreRestClient(Func<CancellationToken, Task<string?>> idTokenProvider)
    {
        _idTokenProvider = idTokenProvider ?? throw new ArgumentNullException(nameof(idTokenProvider));
    }

    public async Task<JsonDocument?> GetDocumentAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var url = await BuildDocumentUrlAsync(relativePath, cancellationToken);
        using var response = await SendAsync(HttpMethod.Get, url, content: null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        var body = await ReadBodyOrThrowAsync(response, cancellationToken);
        return JsonDocument.Parse(body);
    }

    public async Task<List<JsonElement>> ListDocumentsAsync(
        string collectionPath,
        int pageSize = 200,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = await BuildDocumentUrlAsync(collectionPath, cancellationToken);
        var separator = baseUrl.Contains('?') ? '&' : '?';
        var url = $"{baseUrl}{separator}pageSize={pageSize}";

        using var response = await SendAsync(HttpMethod.Get, url, content: null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return [];

        var body = await ReadBodyOrThrowAsync(response, cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
            return [];

        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("documents", out var docsProp) ||
            docsProp.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var results = new List<JsonElement>(docsProp.GetArrayLength());
        foreach (var item in docsProp.EnumerateArray())
            results.Add(item.Clone());

        return results;
    }

    public async Task<JsonDocument> UpsertDocumentAsync(
        string relativePath,
        Dictionary<string, object> fields,
        IReadOnlyList<string>? updateMaskPaths = null,
        CancellationToken cancellationToken = default)
    {
        var url = await BuildDocumentUrlAsync(relativePath, cancellationToken);
        if (updateMaskPaths is { Count: > 0 })
        {
            var maskParams = string.Join(
                "&",
                updateMaskPaths.Select(p => $"updateMask.fieldPaths={Uri.EscapeDataString(p)}"));
            url = $"{url}?{maskParams}";
        }

        using var content = JsonContent.Create(new { fields });
        using var response = await SendAsync(HttpMethod.Patch, url, content, cancellationToken);
        var body = await ReadBodyOrThrowAsync(response, cancellationToken);
        return string.IsNullOrWhiteSpace(body) ? JsonDocument.Parse("{}") : JsonDocument.Parse(body);
    }

    public async Task<bool> DeleteDocumentAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var url = await BuildDocumentUrlAsync(relativePath, cancellationToken);
        using var response = await SendAsync(HttpMethod.Delete, url, content: null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        await ReadBodyOrThrowAsync(response, cancellationToken);
        return true;
    }

    private async Task<string> BuildDocumentUrlAsync(string relativePath, CancellationToken cancellationToken)
    {
        var settings = await FirebaseConfig.GetSettingsAsync(cancellationToken);
        var trimmed = relativePath.TrimStart('/');
        return $"{settings.FirestoreBaseUrl}/{trimmed}";
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        var token = await _idTokenProvider(cancellationToken);
        using var request = new HttpRequestMessage(method, url);
        if (content is not null)
            request.Content = content;

        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            return await Http.SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FirebaseException("Request to Cloud Firestore timed out. Please check your connection.", "NETWORK_TIMEOUT", innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new FirebaseException("Unable to reach Cloud Firestore. Please check your connection.", "NETWORK_ERROR", innerException: ex);
        }
    }

    private static async Task<string> ReadBodyOrThrowAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.IsSuccessStatusCode)
            return body;

        var (statusText, message) = ParseFirestoreError(body, response.StatusCode);
        throw new FirebaseException(message, statusText, response.StatusCode);
    }

    private static (string Code, string Message) ParseFirestoreError(string body, HttpStatusCode statusCode)
    {
        var status = string.Empty;
        var rawMessage = string.Empty;

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var errorObj))
            {
                if (errorObj.TryGetProperty("status", out var statusProp))
                    status = statusProp.GetString() ?? string.Empty;
                if (errorObj.TryGetProperty("message", out var msgProp))
                    rawMessage = msgProp.GetString() ?? string.Empty;
            }
        }
        catch
        {
            // Ignore malformed error body and fall back to status code message.
        }

        var friendly = status switch
        {
            "PERMISSION_DENIED" => "Firestore permission denied. Please verify you are signed in and have published firestore.rules in Firebase Console.",
            "UNAUTHENTICATED" => "Your session has expired or is unauthenticated. Please sign in again.",
            "NOT_FOUND" when rawMessage.Contains("database", StringComparison.OrdinalIgnoreCase)
                => "Cloud Firestore database was not found. Please create the (default) Firestore database in Firebase Console.",
            _ => string.IsNullOrWhiteSpace(rawMessage)
                ? $"Firestore request failed ({(int)statusCode})."
                : rawMessage
        };

        return (status, friendly);
    }
}

