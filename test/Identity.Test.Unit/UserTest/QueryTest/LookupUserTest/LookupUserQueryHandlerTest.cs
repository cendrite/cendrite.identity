using FakeItEasy;
using FluentAssertions;
using Identity.Application.Contracts.Repository;
using Identity.Application.Features.Device.Queries.GetDeviceChain;
using Identity.Application.Features.User.Queries.LookupUser;
using Identity.Domain.Aggregates;
using Identity.Domain.Common;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Test.Unit.Setup.Helpers;

namespace Identity.Test.Unit.UserTest.QueryTest.LookupUserTest;

public class LookupUserQueryHandlerTest
{
    private readonly IUserRepository _fakeRepo = A.Fake<IUserRepository>();
    private readonly LookupUserQueryHandler _sut;

    public LookupUserQueryHandlerTest()
    {
        _sut = new LookupUserQueryHandler(_fakeRepo);
    }

    [Fact]
    public async Task Handle_Should_Return_Every_Device_Including_Removed_Ones()
    {
        // Arrange
        var user = new User(Guid.NewGuid(), "key-a", UserTags.New());
        var phone = new Device(Guid.NewGuid(), "phone-key", "phone-signal", "1.0", DeviceType.Mobile, DevicePlatform.Android, user.Id, "account", "phone-approval");
        var laptop = new Device(Guid.NewGuid(), "laptop-key", "laptop-signal", "1.0", DeviceType.Desktop, DevicePlatform.Linux, user.Id, phone.Id.ToString(), "laptop-approval");
        phone.SetDelete();
        user.AddDevice(phone);
        user.AddDevice(laptop);
        A.CallTo(() => _fakeRepo.GetSinleAsync(A<UserByTagWithChainSpec>._, A<CancellationToken>._)).Returns(user);

        // Act
        var result = await _sut.Handle(new LookupUserQuery { Tag = user.UserTag }, CancellationToken.None);

        // Assert
        result.Value!.UserTag.Should().Be(user.UserTag);
        result.Value.AccountPublicKey.Should().Be("key-a");
        result.Value.Devices.Should().BeEquivalentTo(new[]
        {
            new ChainDeviceDto(phone.Id, phone.ConnectionId, "phone-key", "phone-signal", "account", "phone-approval", true),
            new ChainDeviceDto(laptop.Id, laptop.ConnectionId, "laptop-key", "laptop-signal", phone.Id.ToString(), "laptop-approval", false),
        });
    }

    [Fact]
    public async Task Handle_Given_Unknown_Tag_Should_Return_NotFound()
    {
        // Arrange
        var tag = UserTags.New();
        A.CallTo(() => _fakeRepo.GetSinleAsync(A<UserByTagWithChainSpec>._, A<CancellationToken>._)).Returns((User?)null);

        // Act
        var result = await _sut.Handle(new LookupUserQuery { Tag = tag }, CancellationToken.None);

        // Assert
        result.Error.Should().BeEquivalentTo(Errors.General.NotFound(tag));
    }
}
