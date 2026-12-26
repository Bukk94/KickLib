using System.Net;
using FluentAssertions;
using KickLib.Api;
using KickLib.Auth;
using KickLib.Core;
using KickLib.Exceptions;
using KickLib.Models.v1.Channels;
using KickLib.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace KickLib.Tests.Api;

public class TokenRefreshTests
{
    private const string AdBreakStatus =
        """{"data":{"opted_in":true,"ads_blocked":false,"remaining_ad_breaks":2,"ad_breaks":[],"limits":{"max":3,"period_seconds":3600}},"message":"OK"}""";

    private const string NewTokens = """{"access_token":"new","refresh_token":"new-refresh"}""";

    [Fact]
    public async Task ConcurrentUnauthorizedCalls_RefreshOnce()
    {
        var handler = new ExpiredTokenHandler(HttpStatusCode.OK, NewTokens, concurrentCalls: 2);
        var settings = CreateSettings();

        var results = await Task.WhenAll(
            CreateAds(settings, handler).GetAdBreakStatusAsync(),
            CreateAds(settings, handler).GetAdBreakStatusAsync());

        results.Should().OnlyContain(x => x.IsSuccess);
        handler.TokenRequests.Should().Be(1);
    }

    [Fact]
    public async Task FailedRefresh_DoesNotHandWaitersAToken()
    {
        var handler = new ExpiredTokenHandler(HttpStatusCode.ServiceUnavailable, "", concurrentCalls: 2);
        var settings = CreateSettings();

        var calls = new[]
        {
            CreateAds(settings, handler).GetAdBreakStatusAsync(),
            CreateAds(settings, handler).GetAdBreakStatusAsync()
        };

        foreach (var call in calls)
        {
            var act = () => call;
            await act.Should().ThrowAsync<KickLibRefreshTokenException>();
        }

        handler.TokenRequests.Should().Be(2);
    }

    [Fact]
    public async Task Refresh_KeepsTheRefreshToken_WhenTheResponseHasNone()
    {
        var handler = new ExpiredTokenHandler(HttpStatusCode.OK, """{"access_token":"new"}""", concurrentCalls: 1);
        var settings = CreateSettings();
        var changes = 0;
        settings.RefreshTokenChanged += (_, _) => changes++;

        await CreateAds(settings, handler).GetAdBreakStatusAsync();

        settings.RefreshToken.Should().Be("refresh");
        changes.Should().Be(0);
    }

    private static ApiSettings CreateSettings()
    {
        return new ApiSettings { AccessToken = "old", RefreshToken = "refresh", ClientId = "id", ClientSecret = "secret" };
    }

    private static Ads CreateAds(ApiSettings settings, HttpMessageHandler handler)
    {
        var factory = new FakeHttpClientFactory(handler);

        return new Ads(settings, new KickOAuthGenerator(factory), factory, NullLogger<Ads>.Instance);
    }

    /// <summary>
    ///     Refuses the "old" access token. The refusals are held back until all expected calls have arrived, so they
    ///     all try to refresh at the same time.
    /// </summary>
    private sealed class ExpiredTokenHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _tokenStatus;
        private readonly string _tokenBody;
        private readonly int _concurrentCalls;
        private readonly TaskCompletionSource _allArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _refused;
        private int _tokenRequests;

        public ExpiredTokenHandler(HttpStatusCode tokenStatus, string tokenBody, int concurrentCalls)
        {
            _tokenStatus = tokenStatus;
            _tokenBody = tokenBody;
            _concurrentCalls = concurrentCalls;
        }

        public int TokenRequests => _tokenRequests;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.Host == "id.kick.com")
            {
                Interlocked.Increment(ref _tokenRequests);
                await Task.Delay(50, cancellationToken);

                return new HttpResponseMessage(_tokenStatus) { Content = new StringContent(_tokenBody) };
            }

            if (request.Headers.Authorization?.Parameter != "old")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(AdBreakStatus) };
            }

            if (Interlocked.Increment(ref _refused) == _concurrentCalls)
            {
                _allArrived.SetResult();
            }

            await _allArrived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("{}") };
        }
    }
}

public class TokenRefreshEdgeCaseTests
{
    [Fact]
    public async Task HtmlSuccessResponse_LeavesTheTokensUntouched()
    {
        var settings = CreateSettings("old");
        var changes = 0;
        settings.AccessTokenChanged += (_, _) => changes++;
        settings.RefreshTokenChanged += (_, _) => changes++;
        var channels = CreateChannels(settings, _ => Task.FromResult(Respond(HttpStatusCode.OK, "<html></html>")));

        var act = () => channels.GetMyChannelAsync();

        await act.Should().ThrowAsync<KickLibRefreshTokenException>();
        settings.AccessToken.Should().Be("old");
        settings.RefreshToken.Should().Be("refresh");
        changes.Should().Be(0);
    }

    [Fact]
    public async Task ThrowingAccessTokenHandler_DoesNotLoseTheNewRefreshToken()
    {
        var settings = CreateSettings("old");
        settings.AccessTokenChanged += (_, _) => throw new InvalidOperationException();
        var channels = CreateChannels(settings, _ => Task.FromResult(
            Respond(HttpStatusCode.OK, """{"access_token":"new","refresh_token":"new-refresh"}""")));

        var act = () => channels.GetMyChannelAsync();

        await act.Should().ThrowAsync<InvalidOperationException>();
        settings.RefreshToken.Should().Be("new-refresh");
    }

    [Theory]
    [InlineData("old")]
    [InlineData(null)]
    public async Task WaitingForAnotherRefresh_CanBeCancelled(string? accessToken)
    {
        var tokenRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokenResponse = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = CreateSettings(accessToken);
        var channels = CreateChannels(settings, _ =>
        {
            tokenRequested.TrySetResult();
            return tokenResponse.Task;
        });
        var first = channels.GetMyChannelAsync();
        await tokenRequested.Task;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        var read = await channels.GetMyChannelAsync(cancellationToken: cancellation.Token).WaitAsync(TimeSpan.FromSeconds(5));
        var write = await channels
            .UpdateChannelAsync(new UpdateChannelRequest { StreamTitle = "title" }, cancellationToken: cancellation.Token)
            .WaitAsync(TimeSpan.FromSeconds(5));

        read.Errors.Select(x => x.Message).Should().ContainMatch("*cancelled*");
        write.Errors.Select(x => x.Message).Should().ContainMatch("*cancelled*");
        tokenResponse.SetResult(Respond(HttpStatusCode.ServiceUnavailable, ""));
        var waitForFirst = () => first;
        await waitForFirst.Should().ThrowAsync<KickLibRefreshTokenException>();
    }

    private static ApiSettings CreateSettings(string? accessToken)
    {
        return new ApiSettings { AccessToken = accessToken, RefreshToken = "refresh", ClientId = "id", ClientSecret = "secret" };
    }

    private static Channels CreateChannels(ApiSettings settings, Func<HttpRequestMessage, Task<HttpResponseMessage>> tokenEndpoint)
    {
        var factory = new FakeHttpClientFactory(new Handler(tokenEndpoint));

        return new Channels(settings, new KickOAuthGenerator(factory), factory, NullLogger<Channels>.Instance);
    }

    private static HttpResponseMessage Respond(HttpStatusCode status, string body)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(body) };
    }

    // Refuses every API call, the token endpoint answers as the test says
    private sealed class Handler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _tokenEndpoint;

        public Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> tokenEndpoint)
        {
            _tokenEndpoint = tokenEndpoint;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return request.RequestUri!.Host == "id.kick.com"
                ? _tokenEndpoint(request)
                : Task.FromResult(Respond(HttpStatusCode.Unauthorized, "{}"));
        }
    }
}
