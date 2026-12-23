using System.Net;
using ClientHub.Api.Auth;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace ClientHub.Api.Tests;

public class StartupTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string DevelopmentKey = "development-only-signing-key-never-use-in-production";

    [Theory]
    [InlineData("Production", "", false)]
    [InlineData("Production", "too-short", false)]
    [InlineData("Production", DevelopmentKey, false)]
    [InlineData("Development", DevelopmentKey, true)]
    [InlineData("Production", "a-long-enough-key-that-nobody-else-knows", true)]
    public void The_signing_key_must_be_private_outside_development(string environment, string key, bool accepted)
    {
        var validator = new JwtOptionsValidator(new HostingEnvironment { EnvironmentName = environment });

        Assert.Equal(accepted, validator.Validate(null, new JwtOptions { SigningKey = key }).Succeeded);
    }

    [Fact]
    public async Task Health_is_public_and_the_api_reference_is_not_exposed()
    {
        await (await api.CreateClient().GetAsync("/health")).ShouldBe(HttpStatusCode.OK);
        Assert.NotEqual(HttpStatusCode.OK, (await api.CreateClient().GetAsync("/openapi/v1.json")).StatusCode);
    }

    [Fact]
    public async Task Broken_requests_are_a_client_error() =>
        await (await api.Agent.PostAsync("/clients", new StringContent("{ nope", null, "application/json"))).ShouldBe(HttpStatusCode.BadRequest);
}
