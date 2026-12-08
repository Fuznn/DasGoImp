using System.Net;

namespace DasGoImp.Data.Firebase;

/// <summary>
/// Exception thrown for Firebase configuration, authentication, or Firestore REST failures.
/// </summary>
public sealed class FirebaseException : Exception
{
    public FirebaseException(
        string message,
        string? errorCode = null,
        HttpStatusCode? statusCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    public string? ErrorCode { get; }
    public HttpStatusCode? StatusCode { get; }
}

