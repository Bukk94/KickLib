using System.Net;
using FluentAssertions;
using KickLib.Api;
using KickLib.Core;
using KickLib.Models.Errors;
using KickLib.Models.v1.EventSubscriptions;
using KickLib.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace KickLib.Tests.Api;

public class EventSubscriptionsTests
{
    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task SubscribeToEventsAsync_ReturnsTheFailure_WhenKickRefuses(HttpStatusCode status)
    {
        var handler = new FakeHttpMessageHandler(status, """{"message":"refused"}""");
        var subscriptions = new EventSubscriptions(
            new ApiSettings { AccessToken = "token" },
            new NoOpKickOAuthGenerator(),
            new FakeHttpClientFactory(handler),
            NullLogger<EventSubscriptions>.Instance);

        var result = await subscriptions.SubscribeToEventsAsync([EventType.ChatMessageSent]);

        result.IsFailed.Should().BeTrue();
        result.Errors.OfType<KickLibHttpResponseError>().Should().ContainSingle()
            .Which.HttpResponseMessage.StatusCode.Should().Be(status);
    }
}
