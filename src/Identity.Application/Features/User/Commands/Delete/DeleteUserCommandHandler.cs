using Cendrite.Domain.Common;
using Identity.Application.Abstractions;
using Identity.Application.Contracts.Repository;
using Identity.Domain.Common;
using Identity.Domain.Events.User;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.User.Commands.Delete;

public class DeleteUserCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ILogger<DeleteUserCommandHandler> logger)
    : ICommandHandler<DeleteUserCommand>
{
    public async ValueTask<Result> Handle(DeleteUserCommand cmd, CancellationToken ct)
    {
        var user = await userRepository.GetSinleAsync(new UserSpec(cmd.Id), ct);
        if (user is null)
        {
            logger.LogError("User not found with id {Id} during delete process", cmd.Id);
            return Result.Fail(Errors.General.NotFound(cmd.Id));
        }

        user.AddDomainEvent(new UserDeletedEvent(user.Id));
        userRepository.Delete(user);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Ok();
    }
}
