using System.Text.Json;
using DasGoImp.Data.Firebase;
using Microsoft.Maui.Storage;

namespace DasGoImp.Services;

/// <summary>
/// Persists Firebase Auth session tokens locally and syncs user profile metadata with Firestore.
/// </summary>
internal static class AuthSessionStore
{
    private const string SessionPreferenceKey = "dasgo_firebase_session_v1";

    public static FirebaseAuthSession? Load()
    {
        try
        {
            var json = Preferences.Default.Get(SessionPreferenceKey, string.Empty);
            return string.IsNullOrWhiteSpace(json)
                ? null
                : JsonSerializer.Deserialize<FirebaseAuthSession>(json);
        }
        catch
        {
            return null;
        }
    }

    public static void Save(FirebaseAuthSession session)
    {
        try
        {
            Preferences.Default.Set(SessionPreferenceKey, JsonSerializer.Serialize(session));
        }
        catch
        {
            // Keep in-memory session even if Preferences write fails.
        }
    }

    public static void Clear()
    {
        try
        {
            Preferences.Default.Remove(SessionPreferenceKey);
        }
        catch
        {
            // Ignore Preferences removal failures.
        }
    }

    public static async Task TryUpsertUserProfileAsync(
        UserAccount account,
        string idToken,
        CancellationToken cancellationToken)
    {
        try
        {
            var firestore = new FirestoreRestClient(_ => Task.FromResult<string?>(idToken));
            var docPath = $"users/{Uri.EscapeDataString(account.Id)}";
            var fields = FirestoreDocumentMapper.ToUserProfileFields(account);
            await firestore.UpsertDocumentAsync(docPath, fields, cancellationToken: cancellationToken);
        }
        catch
        {
            // Best-effort profile write so sign-up still succeeds before Firestore rules are published.
        }
    }

    public static async Task<string> TryFetchProfileNameAsync(
        string userId,
        string idToken,
        CancellationToken cancellationToken)
    {
        try
        {
            var firestore = new FirestoreRestClient(_ => Task.FromResult<string?>(idToken));
            using var doc = await firestore.GetDocumentAsync($"users/{Uri.EscapeDataString(userId)}", cancellationToken);
            if (doc is null)
                return string.Empty;

            var fields = FirestoreDocumentMapper.GetFieldsElement(doc.RootElement);
            return FirestoreDocumentMapper.GetString(fields, "fullName");
        }
        catch
        {
            return string.Empty;
        }
    }
}

