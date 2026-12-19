using FakeItEasy;
using FluentAssertions;
using Identity.Application.Contracts.Repository;
using Identity.Application.Features.User.Commands.Delete;
using Identity.Domain.Aggregates;
using Microsoft.Extensions.Logging;
using Identity.Test.Unit.Setup.Helpers;

namespace Identity.Test.Unit.UserTest.CommandTest.DeleteTest;

public class DeleteUserCommandHandlerTest
{
    private readonly IUserRepository _fakeUserRepository;
    private readonly IUnitOfWork _fakeUnitOfWork;
    private readonly DeleteUserCommandHandler _sut;

    public DeleteUserCommandHandlerTest()
    {
        _fakeUserRepository = A.Fake<IUserRepository>();
        _fakeUnitOfWork = A.Fake<IUnitOfWork>();
        var fakeLogger = A.Fake<ILogger<DeleteUserCommandHandler>>();
        _sut = new DeleteUserCommandHandler(_fakeUserRepository, _fakeUnitOfWork, fakeLogger);
    }

    [Fact]
    public async Task Handle_When_No_User_Found_Should_Return_ResultFail()
    {
        // Arrange
        var command = new DeleteUserCommand { Id = Guid.NewGuid() };

        A.CallTo(() => _fakeUserRepository.GetSinleAsync(A<UserSpec>._, A<CancellationToken>._)).Returns<User?>(null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        A.CallTo(() => _fakeUserRepository.Delete(A<User>._)).MustNotHaveHappened();
        A.CallTo(() => _fakeUnitOfWork.SaveChangesAsync(CancellationToken.None)).MustNotHaveHappened();

    }

    [Fact]
    public async Task Handle_When_User_Deleted_Should_Return_ResultOk()
    {
        //Arrage
        var command = new DeleteUserCommand { Id = Guid.NewGuid() };

        var user = new User(Guid.NewGuid(), Guid.NewGuid().ToString("N"), UserTags.New());

        A.CallTo(() => _fakeUserRepository.GetSinleAsync(A<UserSpec>._, A<CancellationToken>._)).Returns(user);

        //Act
        var result = await _sut.Handle(command, CancellationToken.None);

        //Assert
        result.Success.Should().BeTrue();
        A.CallTo(() => _fakeUserRepository.Delete(user)).MustHaveHappened();
        A.CallTo(() => _fakeUnitOfWork.SaveChangesAsync(CancellationToken.None)).MustHaveHappened();
    }
}
