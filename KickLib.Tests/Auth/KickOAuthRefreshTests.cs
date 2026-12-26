using System.Net;
using FluentAssertions;
using KickLib.Api;
using KickLib.Auth;
using KickLib.Core;
using KickLib.Exceptions;
using KickLib.Models.Errors;
using KickLib.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace KickLib.Tests.Auth;

public class KickOAuthRefreshTests
{
    private const string Html = "<html><body>Just a moment...</body></html>";

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"error":"invalid_grant"}""", RefreshFailureReason.TokenRejected)]
    [InlineData(HttpStatusCode.BadRequest, """{"error":"Invalid request"}""", RefreshFailureReason.TokenRejected)]
    [InlineData(HttpStatusCode.Unauthorized, "", RefreshFailureReason.TokenRejected)]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":"invalid_client"}""", RefreshFailureReason.ClientRejected)]
    [InlineData(HttpStatusCode.BadRequest, """{"error":"unauthorized_client"}""", RefreshFailureReason.ClientRejected)]
    [InlineData(HttpStatusCode.TooManyRequests, "", RefreshFailureReason.Unavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, Html, RefreshFailureReason.Unavailable)]
    [InlineData(HttpStatusCode.Forbidden, Html, RefreshFailureReason.UnexpectedResponse)]
    [InlineData(HttpStatusCode.OK, Html, RefreshFailureReason.UnexpectedResponse)]
    [InlineData(HttpStatusCode.OK, "[]", RefreshFailureReason.UnexpectedResponse)]
    [InlineData(HttpStatusCode.OK, "{}", RefreshFailureReason.UnexpectedResponse)]
    public async Task RefreshAccessTokenAsync_ReportsReason(HttpStatusCode status, string body, RefreshFailureReason expected)
    {
        var result = await RefreshAsync(status, body);

        result.IsFailed.Should().BeTrue();
        result.Errors.OfType<KickLibRefreshTokenError>().Single().Reason.Should().Be(expected);
    }

    [Fact]
    public async Task RefreshAccessTokenAsync_CarriesTheOAuthError()
    {
        var result = await RefreshAsync(
            HttpStatusCode.BadRequest,
            """{"error":"invalid_grant","error_description":"The token was revoked."}""");

        var error = result.Errors.OfType<KickLibRefreshTokenError>().Single();
        error.ErrorCode.Should().Be("invalid_grant");
        error.ErrorDescription.Should().Be("The token was revoked.");
    }

    [Theory]
    [InlineData("""{"access_token":"a","refresh_token":"r","refresh_expires_in":2592000}""", 2592000)]
    [InlineData("""{"access_token":"a","refresh_token":"r"}""", null)]
    public async Task RefreshAccessTokenAsync_ReadsRefreshExpiresIn(string body, int? expected)
    {
        var result = await RefreshAsync(HttpStatusCode.OK, body);

        result.Value.RefreshExpiresIn.Should().Be(expected);
    }

    [Fact]
    public async Task ApiCall_ThrowsWithTheReason_WhenTheRefreshFails()
    {
        var factory = new FakeHttpClientFactory(new FakeHttpMessageHandler(request =>
            request.RequestUri!.Host == "id.kick.com"
                ? new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent("""{"error":"invalid_grant"}""") }
                : new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("{}") }));
        var channels = new Channels(
            new ApiSettings { AccessToken = "old", RefreshToken = "refresh", ClientId = "id", ClientSecret = "secret" },
            new KickOAuthGenerator(factory),
            factory,
            NullLogger<Channels>.Instance);

        var act = () => channels.GetMyChannelAsync();

        var thrown = await act.Should().ThrowAsync<KickLibRefreshTokenException>();
        thrown.Which.Reason.Should().Be(RefreshFailureReason.TokenRejected);
        thrown.Which.ErrorCode.Should().Be("invalid_grant");
    }

    private static Task<FluentResults.Result<KickTokenResponse>> RefreshAsync(HttpStatusCode status, string body)
    {
        var generator = new KickOAuthGenerator(new FakeHttpClientFactory(new FakeHttpMessageHandler(status, body)));

        return generator.RefreshAccessTokenAsync("refresh", "id", "secret");
    }
}

public class KickOAuthRefreshResponseTests
{
    [Theory]
    [InlineData("2592000.0", 2592000)]
    [InlineData("\"2592000\"", 2592000)]
    [InlineData("\"30d\"", null)]
    [InlineData("3000000000", null)]
    [InlineData("{}", null)]
    public async Task OddRefreshExpiresIn_DoesNotFailTheRefresh(string value, int? expected)
    {
        var body = $$"""{"access_token":"a","refresh_token":"r","refresh_expires_in":{{value}}}""";
        var generator = new KickOAuthGenerator(new FakeHttpClientFactory(new FakeHttpMessageHandler(HttpStatusCode.OK, body)));

        var result = await generator.RefreshAccessTokenAsync("refresh", "id", "secret");

        result.IsSuccess.Should().BeTrue();
        result.Value.RefreshExpiresIn.Should().Be(expected);
    }

    [Theory]
    [InlineData("""{"refresh_token":"secret-refresh"}""")]
    [InlineData("""{"access_token":"a","refresh_token":"secret-refresh","expires_in":"soon"}""")]
    public async Task UnusableSuccessResponse_KeepsTokensOutOfTheErrorText(string body)
    {
        var generator = new KickOAuthGenerator(new FakeHttpClientFactory(new FakeHttpMessageHandler(HttpStatusCode.OK, body)));

        var result = await generator.RefreshAccessTokenAsync("refresh", "id", "secret");

        result.Errors.Should().NotBeEmpty();
        result.Errors.Select(x => x.Message).Should().NotContain(x => x.Contains("secret-refresh"));
    }
}
