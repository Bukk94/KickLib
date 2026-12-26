using System.Net;
using FluentAssertions;
using KickLib.Core;
using KickLib.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace KickLib.Tests;

public class HttpRetryPolicyTests
{
    [Theory]
    [InlineData("GET", 4)]
    [InlineData("PUT", 4)]
    [InlineData("DELETE", 4)]
    [InlineData("POST", 1)]
    [InlineData("PATCH", 1)]
    public async Task TransientFailure_IsRetriedOnlyForIdempotentMethods(string method, int expectedCalls)
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.ServiceUnavailable, "{}");
        var services = new ServiceCollection().AddKickLib();
        services
            .AddHttpClient(HttpConstants.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(HttpConstants.HttpClientName);

        await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "https://api.kick.com/public/v1/test"));

        handler.CallCount.Should().Be(expectedCalls);
    }
}
