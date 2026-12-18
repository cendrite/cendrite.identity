using FluentAssertions;
using Identity.Application.Contracts.Repository;
using Identity.Application.Features.User.Queries.LookupUser;
using Identity.Domain.Aggregates;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Infrastructure.Persistence.Context;
using Identity.Test.Integration.Setup;
using Identity.Test.Integration.Setup.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Test.Integration.UserTest.QueryTest.LookupUserTest;

public class LookupUserQueryHandlerTest : IntegrationTestBase
{
    private readonly LookupUserQueryHandler _sut;

    public LookupUserQueryHandlerTest(IntegrationTestFactory<Program, IdentityDbContext> factory) : base(factory)
    {
        _sut = new LookupUserQueryHandler(factory.Services.CreateScope().ServiceProvider.GetRequiredService<IUserRepository>());
    }

    [Fact]
    public async Task Handle_Given_Tag_Should_Return_The_Users_Stored_Chain()
    {
        // Arrange
        var oldAccount = new KeyPair();
        var user = new User(Guid.NewGuid(), oldAccount.PublicKey, UserTags.New());
        var signal = KeyPair.NewSignalIdentityKey();
        var phone = new Device(Guid.NewGuid(), new KeyPair().PublicKey, signal, "1.0", DeviceType.Mobile, DevicePlatform.Android, user.Id, "account", "phone-approval");
        var removed = new Device(Guid.NewGuid(), new KeyPair().PublicKey, KeyPair.NewSignalIdentityKey(), "1.0", DeviceType.Desktop, DevicePlatform.Linux, user.Id, phone.Id.ToString(), "old-approval");
        removed.SetDelete();
        user.AddDevice(phone);
        user.AddDevice(removed);
        user.RotateAccountKey(phone.Id, new KeyPair().PublicKey, "proof", "approval");
        Db.User.Add(user);
        await Db.SaveChangesAsync();

        // Act
        var result = await _sut.Handle(new LookupUserQuery { Tag = user.UserTag }, CancellationToken.None);

        // Assert
        result.Value!.UserTag.Should().Be(user.UserTag);
        result.Value.AccountPublicKey.Should().Be(user.AccountPublicKey);
        result.Value.Devices.Should().HaveCount(2);
        result.Value.Devices.Single(d => d.Id == phone.Id).SignalIdentityKey.Should().Be(signal);
        result.Value.Devices.Single(d => d.Id == removed.Id).Removed.Should().BeTrue();
        result.Value.Rotations.Should().ContainSingle(r => r.OldAccountPublicKey == oldAccount.PublicKey && r.DeviceId == phone.Id);
    }

    [Fact]
    public async Task Handle_Given_Deleted_User_Should_Fail()
    {
        // Arrange
        var user = new User(Guid.NewGuid(), new KeyPair().PublicKey, UserTags.New());
        user.SetDelete();
        Db.User.Add(user);
        await Db.SaveChangesAsync();

        // Act
        var result = await _sut.Handle(new LookupUserQuery { Tag = user.UserTag }, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_Given_Unknown_Tag_Should_Fail()
    {
        // Act
        var result = await _sut.Handle(new LookupUserQuery { Tag = UserTags.New() }, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
    }
}
