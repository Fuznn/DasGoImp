using System.Text.Json;
using Microsoft.Maui.Storage;

namespace DasGoImp.Data.Firebase;

/// <summary>
/// Immutable Firebase project configuration loaded from the bundled app asset.
/// </summary>
public sealed record FirebaseSettings(string ProjectId, string ApiKey)
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ProjectId) &&
        !string.IsNullOrWhiteSpace(ApiKey);

    public string FirestoreBaseUrl =>
        $"https://firestore.googleapis.com/v1/projects/{Uri.EscapeDataString(ProjectId)}/databases/(default)/documents";
}

/// <summary>
/// Loads and caches <see cref="FirebaseSettings"/> from Resources/Raw/firebase-config.json.
/// </summary>
public static class FirebaseConfig
{
    private const string ConfigAssetName = "firebase-config.json";
    private static readonly SemaphoreSlim LoadLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static FirebaseSettings? _cachedSettings;

    public static async Task<FirebaseSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedSettings is not null)
        {
            return _cachedSettings;
        }

        await LoadLock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedSettings is not null)
            {
                return _cachedSettings;
            }

            FirebaseSettings? parsed;
            try
            {
                await using var stream = await FileSystem.OpenAppPackageFileAsync(ConfigAssetName);
                parsed = await JsonSerializer.DeserializeAsync<FirebaseSettings>(stream, JsonOptions, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new FirebaseException(
                    "Firebase configuration file (firebase-config.json) could not be loaded.",
                    "CONFIG_LOAD_FAILED",
                    innerException: ex);
            }

            if (parsed is null || !parsed.IsConfigured)
            {
                throw new FirebaseException(
                    "Firebase configuration is missing ProjectId or ApiKey.",
                    "CONFIG_INVALID");
            }

            _cachedSettings = new FirebaseSettings(parsed.ProjectId.Trim(), parsed.ApiKey.Trim());
            return _cachedSettings;
        }
        finally
        {
            LoadLock.Release();
        }
    }
}

