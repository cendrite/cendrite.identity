using System.Net;
using FluentAssertions;
using Identity.Infrastructure.Settings;

namespace Identity.Test.Unit.CachingTest;

public class ValkeySettingsTest
{
    [Fact]
    public void ToConfigurationOptions_Should_Use_Host_Port_And_Password()
    {
        var options = new ValkeySettings { Host = "valkey", Port = 6379, Password = "secret" }.ToConfigurationOptions();

        options.EndPoints.Should().ContainSingle().Which.Should().Be(new DnsEndPoint("valkey", 6379));
        options.Password.Should().Be("secret");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ToConfigurationOptions_Should_Not_Set_Password_When_Missing(string? password)
    {
        var options = new ValkeySettings { Host = "localhost", Port = 6379, Password = password }.ToConfigurationOptions();

        options.Password.Should().BeNull();
    }
}
