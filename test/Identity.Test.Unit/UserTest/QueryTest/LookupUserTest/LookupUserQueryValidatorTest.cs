using FluentAssertions;
using Identity.Application.Features.User.Queries.LookupUser;

namespace Identity.Test.Unit.UserTest.QueryTest.LookupUserTest;

public class LookupUserQueryValidatorTest
{
    private readonly LookupUserQueryValidator _sut = new();

    [Fact]
    public void Validate_Given_Twelve_Digits_Should_Pass()
    {
        _sut.Validate(new LookupUserQuery { Tag = "123456789012" }).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345678901")]
    [InlineData("1234567890123")]
    [InlineData("12345678901a")]
    [InlineData("１２３４５６７８９０１２")]
    public void Validate_Given_Invalid_Tag_Should_Fail(string tag)
    {
        _sut.Validate(new LookupUserQuery { Tag = tag }).IsValid.Should().BeFalse();
    }
}
