using System.Net;
using System.Text;
using FluentAssertions;
using KickLib.Auth;
using KickLib.Tests.Infrastructure;

namespace KickLib.Tests.Auth;

public class KickOAuthRevokeTests
{
    [Fact]
    public async Task RevokeTokenAsync_SendsClientCredentialsAsBasicAuth()
    {
        var (generator, handler) = CreateSut(HttpStatusCode.OK, "");

        await generator.RevokeAccessTokenAsync("abc", "id", "secret");

        handler.LastRequest!.Headers.Authorization!.Scheme.Should().Be("Basic");
        handler.LastRequest.Headers.Authorization.Parameter.Should().Be(Convert.ToBase64String(Encoding.UTF8.GetBytes("id:secret")));
    }

    [Fact]
    public async Task RevokeTokenAsync_SendsTheTokenAndHintInTheBody()
    {
        var (generator, handler) = CreateSut(HttpStatusCode.OK, "");

        var result = await generator.RevokeRefreshTokenAsync("abc", "id", "secret");

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        handler.LastRequestBody.Should().Be("token=abc&token_type_hint=refresh_token");
        handler.LastRequest!.RequestUri!.Query.Should().BeEmpty();
    }

    [Fact]
    public async Task RevokeTokenAsync_Fails_WhenKickRejects()
    {
        var (generator, _) = CreateSut(HttpStatusCode.BadRequest, """{"error":"invalid_client"}""");

        var result = await generator.RevokeTokenAsync("abc", true, "id", "secret");

        result.IsFailed.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "secret")]
    [InlineData("id", "")]
    public async Task RevokeTokenAsync_Throws_WithoutCredentials(string clientId, string clientSecret)
    {
        var (generator, handler) = CreateSut(HttpStatusCode.OK, "");

        var act = () => generator.RevokeTokenAsync("abc", true, clientId, clientSecret);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.CallCount.Should().Be(0);
    }

    private static (KickOAuthGenerator Generator, FakeHttpMessageHandler Handler) CreateSut(HttpStatusCode status, string body)
    {
        var handler = new FakeHttpMessageHandler(status, body);

        return (new KickOAuthGenerator(new FakeHttpClientFactory(handler)), handler);
    }
}
