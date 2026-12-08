using DasGoImp.Data.Firebase;

namespace DasGoImp.Services;

/// <summary>
/// Firebase Authentication and session management service.
/// </summary>
public static class AuthService
{
    private const int MinimumPasswordLength = 6;
    public const string DemoUserId = "demo-commuter-id";

    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static readonly object StateLock = new();
    private static FirebaseAuthSession? _session;

    public static event Action<UserAccount?>? CurrentUserChanged;
    public static UserAccount? CurrentUser { get; private set; }
    public static bool IsSignedIn => CurrentUser is not null;
    public static string CurrentDisplayUsername => CurrentUser?.DisplayUsername ?? "u/Guest";

    public static async Task<AuthResult> SignUpAsync(
        string? fullName,
        string? email,
        string? password,
        string? confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = fullName?.Trim() ?? string.Empty;
        var normalizedEmail = email?.Trim() ?? string.Empty;
        var rawPassword = password ?? string.Empty;
        var rawConfirm = confirmPassword ?? string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedName))
            return new AuthResult(false, "Please enter your full name.");

        if (!IsValidEmail(normalizedEmail))
            return new AuthResult(false, "Please enter a valid email address.");

        if (rawPassword.Length < MinimumPasswordLength)
            return new AuthResult(false, $"Password must be at least {MinimumPasswordLength} characters.");

        if (!string.Equals(rawPassword, rawConfirm, StringComparison.Ordinal))
            return new AuthResult(false, "Passwords do not match.");

        try
        {
            var session = await FirebaseAuthClient.SignUpAsync(
                normalizedName,
                normalizedEmail,
                rawPassword,
                cancellationToken);

            var account = SetActiveSession(session);
            await AuthSessionStore.TryUpsertUserProfileAsync(account, session.IdToken, cancellationToken);
            CurrentUserChanged?.Invoke(account);
            return new AuthResult(true, string.Empty, account);
        }
        catch (FirebaseException ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public static async Task<AuthResult> LoginAsync(
        string? email,
        string? password,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email?.Trim() ?? string.Empty;
        var rawPassword = password ?? string.Empty;

        if (!IsValidEmail(normalizedEmail))
            return new AuthResult(false, "Please enter a valid email address.");

        if (string.IsNullOrEmpty(rawPassword))
            return new AuthResult(false, "Please enter your password.");

        try
        {
            var session = await FirebaseAuthClient.SignInAsync(normalizedEmail, rawPassword, cancellationToken);
            if (string.IsNullOrWhiteSpace(session.FullName))
            {
                var hydratedName = await AuthSessionStore.TryFetchProfileNameAsync(
                    session.UserId,
                    session.IdToken,
                    cancellationToken);
                if (!string.IsNullOrWhiteSpace(hydratedName))
                    session = session with { FullName = hydratedName };
            }

            var account = SetActiveSession(session);
            CurrentUserChanged?.Invoke(account);
            return new AuthResult(true, string.Empty, account);
        }
        catch (FirebaseException ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public static async Task<AuthResult> SendPasswordResetEmailAsync(
        string? email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email?.Trim() ?? string.Empty;
        if (!IsValidEmail(normalizedEmail))
            return new AuthResult(false, "Please enter a valid email address.");

        try
        {
            await FirebaseAuthClient.SendPasswordResetEmailAsync(normalizedEmail, cancellationToken);
            return new AuthResult(true, string.Empty);
        }
        catch (FirebaseException ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public static async Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        var saved = AuthSessionStore.Load();
        if (saved is null || string.IsNullOrWhiteSpace(saved.RefreshToken))
            return false;

        try
        {
            var refreshed = await FirebaseAuthClient.RefreshIdTokenAsync(saved.RefreshToken, cancellationToken);
            var updatedSession = saved with
            {
                UserId = string.IsNullOrWhiteSpace(refreshed.UserId) ? saved.UserId : refreshed.UserId,
                IdToken = refreshed.IdToken,
                RefreshToken = refreshed.RefreshToken,
                ExpiresAtUtc = refreshed.ExpiresAtUtc
            };

            try
            {
                var info = await FirebaseAuthClient.LookupUserAsync(updatedSession.IdToken, cancellationToken);
                if (info is not null)
                {
                    updatedSession = updatedSession with
                    {
                        Email = string.IsNullOrWhiteSpace(info.Email) ? updatedSession.Email : info.Email,
                        FullName = string.IsNullOrWhiteSpace(info.FullName) ? updatedSession.FullName : info.FullName,
                        CreatedAtUtc = info.CreatedAtUtc
                    };
                }
            }
            catch
            {
                // Keep cached display metadata if lookup fails transiently.
            }

            var account = SetActiveSession(updatedSession);
            CurrentUserChanged?.Invoke(account);
            return true;
        }
        catch (FirebaseException ex) when (ex.ErrorCode is not ("NETWORK_TIMEOUT" or "NETWORK_ERROR"))
        {
            AuthSessionStore.Clear();
            return false;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<string?> GetValidIdTokenAsync(CancellationToken cancellationToken = default)
    {
        FirebaseAuthSession? current;
        lock (StateLock)
        {
            current = _session;
        }

        if (current is null)
            return null;

        if (!string.IsNullOrWhiteSpace(current.IdToken) &&
            current.ExpiresAtUtc > DateTime.UtcNow.AddMinutes(2))
        {
            return current.IdToken;
        }

        await TokenLock.WaitAsync(cancellationToken);
        try
        {
            lock (StateLock)
            {
                current = _session;
            }

            if (current is null)
                return null;

            if (!string.IsNullOrWhiteSpace(current.IdToken) &&
                current.ExpiresAtUtc > DateTime.UtcNow.AddMinutes(2))
            {
                return current.IdToken;
            }

            if (string.IsNullOrWhiteSpace(current.RefreshToken))
                return current.IdToken;

            var refreshed = await FirebaseAuthClient.RefreshIdTokenAsync(current.RefreshToken, cancellationToken);
            var updated = current with
            {
                IdToken = refreshed.IdToken,
                RefreshToken = refreshed.RefreshToken,
                ExpiresAtUtc = refreshed.ExpiresAtUtc
            };

            SetActiveSession(updated);
            return updated.IdToken;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    public static void SignOut()
    {
        lock (StateLock)
        {
            _session = null;
            CurrentUser = null;
        }

        AuthSessionStore.Clear();
        CurrentUserChanged?.Invoke(null);
    }

    internal static FirebaseAuthSession? GetCurrentSessionSnapshot()
    {
        lock (StateLock)
        {
            return _session;
        }
    }

    internal static UserAccount ApplyUpdatedSession(FirebaseAuthSession session)
    {
        var account = SetActiveSession(session);
        CurrentUserChanged?.Invoke(account);
        return account;
    }

    private static UserAccount SetActiveSession(FirebaseAuthSession session)
    {
        var account = new UserAccount
        {
            Id = session.UserId,
            FullName = session.FullName,
            Email = session.Email,
            CreatedAtUtc = session.CreatedAtUtc == default ? DateTime.UtcNow : session.CreatedAtUtc
        };

        lock (StateLock)
        {
            _session = session;
            CurrentUser = account;
        }

        AuthSessionStore.Save(session);
        return account;
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Contains(' '))
            return false;

        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@'))
            return false;

        var domain = email[(atIndex + 1)..];
        var dotIndex = domain.IndexOf('.');
        return dotIndex > 0 && dotIndex < domain.Length - 1;
    }
}
