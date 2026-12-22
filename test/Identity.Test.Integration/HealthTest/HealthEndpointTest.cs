using System.Net;
using FluentAssertions;
using Identity.Infrastructure.Persistence.Context;
using Identity.Test.Integration.Setup;

namespace Identity.Test.Integration.HealthTest;

public class HealthEndpointTest(IntegrationTestFactory<Program, IdentityDbContext> factory) : IntegrationTestBase(factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_Should_Return_Healthy_Without_Authentication(string path)
    {
        var response = await _client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }
}
