using DasGoImp.Data.Firebase;

namespace DasGoImp.Services;

/// <summary>
/// Handles authenticated profile updates (display name and password) across Firebase Auth and Firestore.
/// </summary>
public static class ProfileService
{
    private const int MinimumPasswordLength = 6;

    public static async Task<AuthResult> UpdateFullNameAsync(
        string? fullName,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = fullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedName))
            return new AuthResult(false, "Please enter your full name.");

        var session = AuthService.GetCurrentSessionSnapshot();
        if (session is null)
            return new AuthResult(false, "Please sign in to edit your profile.");

        try
        {
            var idToken = await AuthService.GetValidIdTokenAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(idToken))
                return new AuthResult(false, "Your session expired. Please sign in again.");

            var result = await FirebaseProfileClient.UpdateDisplayNameAsync(
                idToken,
                normalizedName,
                cancellationToken);

            var updatedSession = session with
            {
                FullName = string.IsNullOrWhiteSpace(result.DisplayName) ? normalizedName : result.DisplayName,
                IdToken = string.IsNullOrWhiteSpace(result.IdToken) ? idToken : result.IdToken,
                RefreshToken = string.IsNullOrWhiteSpace(result.RefreshToken) ? session.RefreshToken : result.RefreshToken,
                ExpiresAtUtc = result.ExpiresAtUtc ?? session.ExpiresAtUtc
            };

            var account = AuthService.ApplyUpdatedSession(updatedSession);
            await AuthSessionStore.TryUpsertUserProfileAsync(account, updatedSession.IdToken, cancellationToken);
            return new AuthResult(true, string.Empty, account);
        }
        catch (FirebaseException ex)
        {
            return new AuthResult(false, ex.Message);
        }
    }

    public static async Task<AuthResult> ChangePasswordAsync(
        string? currentPassword,
        string? newPassword,
        string? confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var session = AuthService.GetCurrentSessionSnapshot();
        var user = AuthService.CurrentUser;
        if (session is null || user is null || string.IsNullOrWhiteSpace(user.Email))
            return new AuthResult(false, "Please sign in to change your password.");

        var rawCurrent = currentPassword ?? string.Empty;
        var rawNew = newPassword ?? string.Empty;
        var rawConfirm = confirmPassword ?? string.Empty;

        if (string.IsNullOrEmpty(rawCurrent))
            return new AuthResult(false, "Please enter your current password.");

        if (rawNew.Length < MinimumPasswordLength)
            return new AuthResult(false, $"New password must be at least {MinimumPasswordLength} characters.");

        if (!string.Equals(rawNew, rawConfirm, StringComparison.Ordinal))
            return new AuthResult(false, "New passwords do not match.");

        if (string.Equals(rawCurrent, rawNew, StringComparison.Ordinal))
            return new AuthResult(false, "New password must be different from your current password.");

        try
        {
            var reauthenticated = await FirebaseAuthClient.SignInAsync(
                user.Email,
                rawCurrent,
                cancellationToken);

            var updateResult = await FirebaseProfileClient.UpdatePasswordAsync(
                reauthenticated.IdToken,
                rawNew,
                cancellationToken);

            var updatedSession = session with
            {
                IdToken = string.IsNullOrWhiteSpace(updateResult.IdToken) ? reauthenticated.IdToken : updateResult.IdToken,
                RefreshToken = string.IsNullOrWhiteSpace(updateResult.RefreshToken) ? reauthenticated.RefreshToken : updateResult.RefreshToken,
                ExpiresAtUtc = updateResult.ExpiresAtUtc ?? reauthenticated.ExpiresAtUtc
            };

            var account = AuthService.ApplyUpdatedSession(updatedSession);
            return new AuthResult(true, string.Empty, account);
        }
        catch (FirebaseException ex)
        {
            var message = ex.ErrorCode == "INVALID_LOGIN_CREDENTIALS" || ex.ErrorCode == "INVALID_PASSWORD"
                ? "Current password is incorrect."
                : ex.Message;
            return new AuthResult(false, message);
        }
    }

    public static async Task<UserAccount?> RefreshCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var session = AuthService.GetCurrentSessionSnapshot();
        if (session is null)
            return AuthService.CurrentUser;

        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(6));

            var idToken = await AuthService.GetValidIdTokenAsync(timeoutCts.Token);
            if (string.IsNullOrWhiteSpace(idToken))
                return AuthService.CurrentUser;

            var info = await FirebaseAuthClient.LookupUserAsync(idToken, timeoutCts.Token);
            var currentSession = AuthService.GetCurrentSessionSnapshot() ?? session;
            var fullName = info?.FullName;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                var profileName = await AuthSessionStore.TryFetchProfileNameAsync(
                    currentSession.UserId,
                    idToken,
                    timeoutCts.Token);
                if (!string.IsNullOrWhiteSpace(profileName))
                    fullName = profileName;
            }

            var resolvedName = string.IsNullOrWhiteSpace(fullName) ? currentSession.FullName : fullName;
            var resolvedEmail = string.IsNullOrWhiteSpace(info?.Email) ? currentSession.Email : info.Email;
            var resolvedCreated = info is null || info.CreatedAtUtc == default
                ? currentSession.CreatedAtUtc
                : info.CreatedAtUtc;

            var updatedSession = currentSession with
            {
                FullName = resolvedName,
                Email = resolvedEmail,
                CreatedAtUtc = resolvedCreated
            };

            return updatedSession != currentSession
                ? AuthService.ApplyUpdatedSession(updatedSession)
                : AuthService.CurrentUser;
        }
        catch
        {
            return AuthService.CurrentUser;
        }
    }
}

