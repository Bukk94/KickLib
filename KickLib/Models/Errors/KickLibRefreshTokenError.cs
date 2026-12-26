using KickLib.Exceptions;

namespace KickLib.Models.Errors;

/// <summary>
///     Error of a failed access token refresh.
/// </summary>
public class KickLibRefreshTokenError : KickLibHttpResponseError
{
    /// <summary>
    ///     Why the refresh failed.
    /// </summary>
    public RefreshFailureReason Reason { get; }

    /// <summary>
    ///     OAuth <c>error</c> value from the response body, if there was one.
    /// </summary>
    public string? ErrorCode { get; }

    /// <summary>
    ///     OAuth <c>error_description</c> value from the response body, if there was one.
    /// </summary>
    public string? ErrorDescription { get; }

    /// <summary>
    ///     Constructs the error of a failed refresh.
    /// </summary>
    public KickLibRefreshTokenError(
        string message,
        HttpResponseMessage responseMessage,
        RefreshFailureReason reason,
        string? errorCode,
        string? errorDescription)
        : base(message, responseMessage)
    {
        Reason = reason;
        ErrorCode = errorCode;
        ErrorDescription = errorDescription;
    }
}
