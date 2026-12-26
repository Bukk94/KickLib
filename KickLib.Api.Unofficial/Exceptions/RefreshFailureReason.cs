namespace KickLib.Exceptions;

/// <summary>
///     Why an access token could not be refreshed.
/// </summary>
public enum RefreshFailureReason
{
    /// <summary>
    ///     Kick rejected the refresh token. The user has to authorize the application again.
    /// </summary>
    TokenRejected,

    /// <summary>
    ///     Kick rejected the application itself (client id or client secret).
    /// </summary>
    ClientRejected,

    /// <summary>
    ///     The token endpoint is down or rate limiting. Try again later.
    /// </summary>
    Unavailable,

    /// <summary>
    ///     Any other answer, including a successful one without a usable token. It says nothing about the refresh token.
    /// </summary>
    UnexpectedResponse
}
