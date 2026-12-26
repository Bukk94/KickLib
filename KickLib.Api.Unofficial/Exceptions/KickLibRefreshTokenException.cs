#nullable enable

namespace KickLib.Exceptions;

/// <summary>
///     Exception thrown when the access token could not be refreshed. See <see cref="Reason" /> for why.
///     Contains original HTTP response message for further inspection.
/// </summary>
public class KickLibRefreshTokenException : KickLibException
{
    public HttpResponseMessage HttpResponseMessage { get; }

    /// <summary>
    ///     Why the refresh failed. Only <see cref="RefreshFailureReason.TokenRejected" /> means the refresh token is no
    ///     longer usable.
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
    
    public KickLibRefreshTokenException(string message, HttpResponseMessage httpResponseMessage)
        : this(message, httpResponseMessage, RefreshFailureReason.UnexpectedResponse, null, null)
    {
    }

    public KickLibRefreshTokenException(
        string message,
        HttpResponseMessage httpResponseMessage,
        RefreshFailureReason reason,
        string? errorCode,
        string? errorDescription)
        : base(message)
    {
        HttpResponseMessage = httpResponseMessage ?? throw new ArgumentNullException(nameof(httpResponseMessage));
        Reason = reason;
        ErrorCode = errorCode;
        ErrorDescription = errorDescription;
    }
}