namespace DasGoImp.Services;

/// <summary>
/// Represents an authenticated commuter account.
/// </summary>
public sealed class UserAccount
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string DisplayUsername
    {
        get
        {
            var baseName = !string.IsNullOrWhiteSpace(FullName) ? FullName.Trim() : Email.Trim();
            if (string.IsNullOrWhiteSpace(baseName))
            {
                return "u/Guest";
            }

            return baseName.StartsWith("u/", StringComparison.OrdinalIgnoreCase)
                ? baseName
                : $"u/{baseName}";
        }
    }
}

/// <summary>
/// Result returned by authentication operations.
/// </summary>
public sealed record AuthResult(
    bool Success,
    string ErrorMessage,
    UserAccount? User = null);
