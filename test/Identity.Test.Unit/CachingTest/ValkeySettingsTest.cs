using System.ComponentModel.DataAnnotations;
using System.Net;
using FluentAssertions;
using Identity.Infrastructure.Settings;

namespace Identity.Test.Unit.CachingTest;

public class ValkeySettingsTest
{
    [Fact]
    public void ToConfigurationOptions_Should_Use_Host_Port_User_And_Password()
    {
        var options = new ValkeySettings { Host = "valkey", Port = 6379, User = "identity", Password = "secret" }.ToConfigurationOptions();

        options.EndPoints.Should().ContainSingle().Which.Should().Be(new DnsEndPoint("valkey", 6379));
        options.User.Should().Be("identity");
        options.Password.Should().Be("secret");
    }

    [Fact]
    public void Validation_Should_Pass_With_All_Settings()
    {
        Validate(new ValkeySettings { Host = "valkey", Port = 6379, User = "identity", Password = "secret" }).Should().BeEmpty();
    }

    [Theory]
    [InlineData("", 6379, "identity", "secret", nameof(ValkeySettings.Host))]
    [InlineData("valkey", 0, "identity", "secret", nameof(ValkeySettings.Port))]
    [InlineData("valkey", 6379, "", "secret", nameof(ValkeySettings.User))]
    [InlineData("valkey", 6379, "identity", "", nameof(ValkeySettings.Password))]
    public void Validation_Should_Fail_When_A_Setting_Is_Missing(string host, int port, string user, string password, string member)
    {
        var errors = Validate(new ValkeySettings { Host = host, Port = port, User = user, Password = password });

        errors.Should().ContainSingle().Which.MemberNames.Should().Contain(member);
    }

    private static List<ValidationResult> Validate(ValkeySettings settings)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(settings, new ValidationContext(settings), results, validateAllProperties: true);
        return results;
    }
}
